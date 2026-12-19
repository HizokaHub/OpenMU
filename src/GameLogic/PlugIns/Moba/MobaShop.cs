// <copyright file="MobaShop.cs" company="MUnique">
// Licensed under the MIT License. See LICENSE file in the project root for full license information.
// </copyright>

namespace MUnique.OpenMU.GameLogic.PlugIns.Moba;

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using MUnique.OpenMU.AttributeSystem;
using MUnique.OpenMU.DataModel.Configuration.Items;
using MUnique.OpenMU.GameLogic.Attributes;
using MUnique.OpenMU.GameLogic.NPC;
using MUnique.OpenMU.GameLogic.Views.Inventory;
using MUnique.OpenMU.GameLogic.Views.Moba;
using MUnique.OpenMU.GameLogic.Views.NPC;

/// <summary>
/// The MOBA item shop: one vendor NPC (Hanzo) per team base. Talking to it opens a text
/// menu of categories in the NPC dialogue window; picking one opens the standard merchant
/// window with only the items of that category the champion's class can use. Prices are
/// computed by <see cref="PriceOf"/> and sent to the client, which shows them in the
/// tooltips instead of its native price. The currency is the clone's Zen, so everything
/// bought here is discarded with the clone when the match ends.
/// </summary>
public static class MobaShop
{
    /// <summary>The NPC number of the vendor (Hanzo the Blacksmith).</summary>
    public const short VendorNumber = 251;

    /// <summary>The percentage of the price paid back when selling an item to the vendor.</summary>
    public const byte SellPercent = 70;

    /// <summary>
    /// The fixed gold the vendor pays for an item dropped by a creep (instead of
    /// <see cref="SellPercent"/> of its price). Such items are flagged with this value in
    /// <see cref="Item.StorePrice"/> (a field the MOBA mode doesn't use otherwise), which
    /// survives the copy into the persistent inventory item.
    /// </summary>
    public const int CreepDropSellPrice = 5;

    /// <summary>The identifier of the category menu, echoed back by the client.</summary>
    public const byte CategoryMenuId = 1;

    private const string VendorTitle = "Hanzo el herrero";
    private const string VendorText = "¡Bienvenido, campeón! Todo se paga con el Zen de la partida. ¿Qué necesitas?";

    /// <summary>Columns of the merchant grid.</summary>
    public const int GridColumns = 8;

    /// <summary>The item level rings and pendants are sold at.</summary>
    public const byte AccessoryLevel = 9;
    private const int GridRows = 15;

    // Zen per price point: equipment is scored by grade + upgrades, consumables are cheap.
    private const int PricePerPoint = 10;

    /// <summary>The item group of the shields.</summary>
    private const int ShieldItemGroup = 6;

    /// <summary>The price of a teleport scroll (fixed; it is limited by its 5 minute cooldown, not by gold).</summary>
    public const int TeleportScrollPrice = 900;

    /// <summary>Each tier of a slot costs this many times the previous one (a 150 % gap).</summary>
    public const double TierPriceRatio = 2.5;

    /// <summary>The price of the average full T1 loadout (weapon, armor set, wings, ring, pendant).</summary>
    public const int T1LoadoutPrice = 6300;
    private const int ConsumablePricePerPoint = 2;

    /// <summary>Price of a full pack of recovery potions by potion number: small / medium / large (healing, mana, shield, complex).</summary>
    private static readonly Dictionary<short, long> PotionPackPrices = new()
    {
        [1] = 500, [4] = 500, [35] = 500,
        [2] = 900, [5] = 900, [36] = 900, [39] = 900,
        [3] = 1_500, [6] = 1_500, [37] = 1_500, [40] = 1_500,
    };

    private static (byte X, byte Y) BlueVendorPos => (MobaLayout.ShopOf(MobaTeam.Blue).X, MobaLayout.ShopOf(MobaTeam.Blue).Y);
    private static (byte X, byte Y) RedVendorPos => (MobaLayout.ShopOf(MobaTeam.Red).X, MobaLayout.ShopOf(MobaTeam.Red).Y);

    private static readonly ConcurrentDictionary<GameMap, List<NonPlayerCharacter>> VendorsByMap = new();
    private static readonly ConditionalWeakTable<Player, ShopView> Views = new();
    private static readonly object TierPriceLock = new();
    private static Dictionary<(byte, short, byte?), long>? _tierPrices;
    private static double _formulaScale = 1.0;

    /// <summary>
    /// Spawns the vendors on the arena map, if they aren't there yet.
    /// </summary>
    /// <param name="gameContext">The game context.</param>
    public static async ValueTask EnsureVendorsAsync(GameMap map, IGameContext gameContext)
    {
        if (gameContext.Configuration.Monsters.FirstOrDefault(m => m.Number == VendorNumber) is not { } definition)
        {
            return;
        }

        var vendors = new List<NonPlayerCharacter>();
        if (!VendorsByMap.TryAdd(map, vendors))
        {
            return;
        }

        foreach (var position in new[] { BlueVendorPos, RedVendorPos })
        {
            var area = new MonsterSpawnArea
            {
                GameMap = map.Definition,
                MonsterDefinition = definition,
                SpawnTrigger = SpawnTrigger.OnceAtEventStart,
                Quantity = 1,
                X1 = position.X,
                X2 = position.X,
                Y1 = position.Y,
                Y2 = position.Y,
                Direction = Direction.South,
            };

            var npc = new NonPlayerCharacter(area, definition, map);
            npc.Initialize();
            await map.AddAsync(npc).ConfigureAwait(false);
            npc.OnSpawn();
            vendors.Add(npc);
        }
    }

    /// <summary>
    /// Removes the vendors of an arena map (the match is over).
    /// </summary>
    /// <param name="map">The arena map.</param>
    /// <returns>The number of vendors removed.</returns>
    public static async ValueTask<int> RemoveVendorsAsync(GameMap map)
    {
        if (!VendorsByMap.TryRemove(map, out var vendors))
        {
            return 0;
        }

        foreach (var vendor in vendors)
        {
            try
            {
                await map.RemoveAsync(vendor).ConfigureAwait(false);
            }
            catch
            {
                // already gone
            }
        }

        return vendors.Count;
    }

    /// <summary>
    /// Opens the category menu if the player is a MOBA champion talking to a vendor.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="npc">The NPC the player talks to.</param>
    /// <returns><c>true</c>, if the talk was handled by the shop.</returns>
    public static async ValueTask<bool> TryOpenMenuAsync(Player player, NonPlayerCharacter npc)
    {
        if (!player.IsMobaClone || !IsVendor(npc))
        {
            return false;
        }

        // 2026-10-28: no text menu any more; the shop panel opens at once on its first page and its tabs ask the server for the other pages.
        Views.Remove(player);
        await SelectOptionAsync(player, CategoryMenuId, MobaShopCatalog.DefaultPage).ConfigureAwait(false);
        return true;
    }

    /// <summary>
    /// Handles the option the player picked in the category menu: opens the merchant
    /// window with the items of that category for the player's class.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="menuId">The menu identifier.</param>
    /// <param name="optionIndex">The index of the chosen option.</param>
    public static async ValueTask SelectOptionAsync(Player player, byte menuId, byte optionIndex)
    {
        if (menuId != CategoryMenuId
            || !player.IsMobaClone
            || player.OpenedNpc is not { } npc
            || !IsVendor(npc)
            || optionIndex >= MobaShopCatalog.Pages.Count)
        {
            player.Logger.LogInformation("[MOBA-SHOP] page {Option} refused (menu {Menu}, clone {Clone}, npc {Npc}).", optionIndex, menuId, player.IsMobaClone, player.OpenedNpc?.Definition.Designation);
            return;
        }

        player.Logger.LogInformation("[MOBA-SHOP] page {Option} requested.", optionIndex);
        var view = BuildView(player, optionIndex);
        if (view.Items.Count == 0)
        {
            await player.ShowBlueMessageAsync("[Tienda] No hay ítems de esa categoría para tu clase.").ConfigureAwait(false);
            await TryOpenMenuAsync(player, npc).ConfigureAwait(false);
            return;
        }

        // 2026-11-12: a tab change must NOT send "open window" again. The client shows the window again, which hides it first,
        // and hiding it tells the server the NPC dialog was closed: the server forgot the vendor (OpenedNpc = null) and every
        // later tab, purchase, preview and sale was refused ("npc null"). Only the first page (a fresh talk) opens the window.
        var alreadyOpen = Views.TryGetValue(player, out _);
        Views.AddOrUpdate(player, view);
        if (!alreadyOpen)
        {
            await player.InvokeViewPlugInAsync<IOpenNpcWindowPlugIn>(p => p.OpenNpcWindowAsync(NpcWindow.Merchant)).ConfigureAwait(false);
        }

        await player.InvokeViewPlugInAsync<IShowMerchantStoreItemListPlugIn>(p => p.ShowMerchantStoreItemListAsync(view.Items.Values.ToList(), StoreKind.Normal)).ConfigureAwait(false);
        await SendPricesAsync(player, view).ConfigureAwait(false);
    }

    /// <summary>Answers the request of the "if you buy it" block for the item of a slot of the shop.</summary>
    /// <param name="player">The player.</param>
    /// <param name="slot">The slot in the merchant window.</param>
    /// <returns>A task.</returns>
    public static async ValueTask SendPreviewAsync(Player player, byte slot)
    {
        if (!player.IsMobaClone)
        {
            return;
        }

        // Always answers (with no lines when the slot holds nothing) so the panel never waits for ever.
        var lines = TryGetOffer(player, slot, out var item, out _) ? MobaShopPreview.LinesFor(player, item) : Array.Empty<MobaShopPreviewLine>();
        player.Logger.LogInformation("[MOBA-SHOP] preview of slot {Slot}: {Lines} line(s).", slot, lines.Count);
        await player.InvokeViewPlugInAsync<IMobaShopPlugIn>(p => p.ShowPreviewAsync(slot, lines)).ConfigureAwait(false);
    }

    /// <summary>
    /// Gets the item the player wants to buy from the currently shown shop category.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="slot">The slot in the merchant window.</param>
    /// <param name="item">The item template.</param>
    /// <param name="price">The price.</param>
    /// <returns><c>true</c>, if the player buys from the MOBA shop.</returns>
    public static bool TryGetOffer(Player player, byte slot, [NotNullWhen(true)] out Item? item, out long price)
    {
        item = null;
        price = 0;
        if (!player.IsMobaClone
            || player.OpenedNpc is not { } npc
            || !IsVendor(npc)
            || !Views.TryGetValue(player, out var view)
            || !view.Items.TryGetValue(slot, out item))
        {
            return false;
        }

        price = PriceOf(item);
        return true;
    }

    /// <summary>The most units a bought stack holds (the client shows the count in one byte).</summary>
    public const int MaxBoughtStack = 250;

    /// <summary>Whether the player chooses how many units of the offer to buy (potions and the other consumables; not the teleport scroll).</summary>
    /// <param name="item">The offered item.</param>
    /// <returns><see langword="true"/> if it is sold by quantity.</returns>
    public static bool IsSoldByQuantity(Item item) => item.Definition is { Group: 14 } definition && definition.Number != MobaTeleport.ScrollNumber;

    /// <summary>The price of some units of an offer: the price of one unit of the offer times the quantity.</summary>
    /// <param name="offer">The offered item (it may hold a pack of several units).</param>
    /// <param name="quantity">The number of units.</param>
    /// <returns>The price.</returns>
    public static long PriceOfUnits(Item offer, int quantity)
        => Math.Max(1, (long)Math.Round(PriceOf(offer) * (double)quantity / Math.Max(1, (int)offer.Durability)));

    /// <summary>
    /// Buys the number of units the player typed (<c>C1 07 D5 3D slot quantity</c>): they fill the stacks of the same item and then new ones. It is all or nothing for
    /// the gold; if the bag runs out of room, only what fits is bought and charged.
    /// </summary>
    /// <param name="player">The champion.</param>
    /// <param name="slot">The slot of the offer in the shop grid.</param>
    /// <param name="quantity">The number of units.</param>
    /// <returns>A task.</returns>
    public static async ValueTask BuyQuantityAsync(Player player, byte slot, int quantity)
    {
        if (quantity < 1 || player.Inventory is not { } inventory || !TryGetOffer(player, slot, out var offer, out _) || !IsSoldByQuantity(offer))
        {
            return;
        }

        var fullPrice = PriceOfUnits(offer, quantity);
        if (fullPrice > player.Money)
        {
            await player.ShowBlueMessageAsync($"[Tienda] Te faltan {fullPrice - player.Money} de oro para comprar {quantity}.").ConfigureAwait(false);
            await player.InvokeViewPlugInAsync<IBuyNpcItemFailedPlugIn>(p => p.BuyNpcItemFailedAsync()).ConfigureAwait(false);
            return;
        }

        var placed = 0;
        var toppedUp = false;
        foreach (var stack in inventory.Items.Where(i => i.ItemSlot > InventoryConstants.LastEquippableItemSlotIndex && i.IsSameItemAs(offer) && i.Durability < MaxBoughtStack).ToList())
        {
            var add = Math.Min(quantity - placed, MaxBoughtStack - (int)stack.Durability);
            if (add <= 0)
            {
                break;
            }

            stack.Durability += add;
            placed += add;
            toppedUp = true;
            await player.InvokeViewPlugInAsync<IItemDurabilityChangedPlugIn>(p => p.ItemDurabilityChangedAsync(stack, false)).ConfigureAwait(false);
        }

        var created = new List<Item>();
        while (placed < quantity)
        {
            var item = player.PersistenceContext.CreateNew<Item>();
            item.AssignValues(offer);
            item.Durability = Math.Min(quantity - placed, MaxBoughtStack);
            if (inventory.CheckInvSpace(item) is not { } freeSlot)
            {
                await player.PersistenceContext.DeleteAsync(item).ConfigureAwait(false);
                break;
            }

            item.ItemSlot = freeSlot;
            await player.InvokeViewPlugInAsync<INpcItemBoughtPlugIn>(p => p.NpcItemBoughtAsync(item)).ConfigureAwait(false);
            await inventory.AddItemAsync(item).ConfigureAwait(false);
            created.Add(item);
            placed += (int)item.Durability;
        }

        if (placed == 0)
        {
            await player.ShowBlueMessageAsync("[Tienda] No hay espacio en el inventario.").ConfigureAwait(false);
            await player.InvokeViewPlugInAsync<IBuyNpcItemFailedPlugIn>(p => p.BuyNpcItemFailedAsync()).ConfigureAwait(false);
            return;
        }

        var price = placed == quantity ? fullPrice : PriceOfUnits(offer, placed);
        player.TryRemoveMoney((int)price);
        if (!toppedUp && created.Count == 1)
        {
            MobaShopPreview.NoteBought(player, created[0], price);
        }
        else
        {
            MobaShopPreview.Forget(player);   // "undo" only takes back a single new stack
        }

        await player.InvokeViewPlugInAsync<IBuyNpcItemFailedPlugIn>(p => p.BuyNpcItemFailedAsync()).ConfigureAwait(false);
        await player.InvokeViewPlugInAsync<IUpdateMoneyPlugIn>(p => p.UpdateMoneyAsync()).ConfigureAwait(false);
        var note = placed == quantity ? string.Empty : $" (solo cabían {placed} de {quantity})";
        player.Logger.LogInformation("[MOBA-SHOP] \"{Name}\" bought {Placed} x {Item} for {Price}.", player.SelectedCharacter?.Name, placed, offer.Definition?.Name, price);
        await player.ShowBlueMessageAsync($"[Tienda] Compraste {placed} x {offer.Definition?.Name} por {price}{note}.").ConfigureAwait(false);
    }

    /// <summary>
    /// Gets the price the vendor pays back for an item, if the player sells to the MOBA shop.
    /// </summary>
    /// <param name="player">The player.</param>
    /// <param name="item">The item to sell.</param>
    /// <param name="price">The selling price.</param>
    /// <returns><c>true</c>, if the player sells to the MOBA shop.</returns>
    public static bool TryGetSellPrice(Player player, Item item, out int price)
    {
        price = 0;
        if (!player.IsMobaClone || player.OpenedNpc is not { } npc || !IsVendor(npc))
        {
            return false;
        }

        price = item.StorePrice == CreepDropSellPrice
            ? CreepDropSellPrice
            : (int)(PriceOf(item) * SellPercent / 100);
        return true;
    }

    /// <summary>Puts a teleport scroll into the champion's inventory (for tests; a champion normally buys it).</summary>
    /// <param name="player">The champion.</param>
    /// <returns><see langword="true"/> if the scroll was added.</returns>
    internal static async ValueTask<bool> GiveTeleportScrollAsync(Player player)
    {
        var definition = player.GameContext.Configuration.Items.FirstOrDefault(d => d.Group == MobaTeleport.ScrollGroup && d.Number == MobaTeleport.ScrollNumber);
        if (definition is null || player.Inventory is not { } inventory)
        {
            return false;
        }

        var scroll = CreateItem(definition, new MobaShopEntry(MobaShopCategory.Consumables, null, MobaTeleport.ScrollGroup, MobaTeleport.ScrollNumber, MobaShopTier.T2));
        var slot = inventory.CheckInvSpace(scroll);
        return slot is not null && await inventory.AddItemAsync((byte)slot, scroll).ConfigureAwait(false);
    }

    /// <summary>Gets the point next to the team's vendor, where its champions recall to.</summary>
    /// <param name="team">The team.</param>
    /// <returns>The vendor position, or <see langword="null"/> without a team.</returns>
    internal static MUnique.OpenMU.Pathfinding.Point? VendorPositionOf(MobaTeam team)
        => team switch
        {
            MobaTeam.Blue => new MUnique.OpenMU.Pathfinding.Point(BlueVendorPos.X, BlueVendorPos.Y),
            MobaTeam.Red => new MUnique.OpenMU.Pathfinding.Point(RedVendorPos.X, RedVendorPos.Y),
            _ => null,
        };

    /// <summary>Gets what the shop pays for an item (the flat price of creep drops, else the resale share of its price).</summary>
    /// <param name="item">The item.</param>
    /// <param name="price">The selling price.</param>
    /// <returns>Always <see langword="true"/>; kept as a pair with <see cref="TryGetSellPrice"/>.</returns>
    internal static bool TryGetSellPriceFor(Item item, out int price)
    {
        price = item.StorePrice == CreepDropSellPrice ? CreepDropSellPrice : (int)(PriceOf(item) * SellPercent / 100);
        return true;
    }

    /// <summary>
    /// Calculates the shop price of an item: proportional to its grade (drop level, which is
    /// what the base stats of MU items scale with), its level and its options. Stacks are
    /// priced per unit.
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The price in Zen.</returns>
    public static long PriceOf(Item item)
    {
        if (item.Definition is { Group: 14 } potion && PotionPackPrices.TryGetValue((short)potion.Number, out var packPrice))
        {
            // Recovery potions: a fixed price per unit, scaled by how many are left in the pack.
            return Math.Max(1, (long)Math.Round(packPrice * Math.Max(1, item.Durability) / MobaShopCatalog.PotionPackSize));
        }

        if (item.IsStackable())
        {
            return UnitPriceOf(item) * (long)Math.Max(1, item.Durability);
        }

        // Equipment: the price comes from the tier ladder (see BuildTierPrices), not from the item's own stats.
        if (item.Definition is { } definition && _tierPrices is { } prices)
        {
            return MobaShopCatalog.EntryOf(definition.Group, definition.Number, item.Level) is { } listed && prices.TryGetValue((definition.Group, (short)definition.Number, listed.Level), out var tierPrice)
                ? tierPrice
                : RoundPrice(UnitPriceOf(item) * _formulaScale);
        }

        return UnitPriceOf(item);
    }

    /// <summary>
    /// Builds the items a class sees in a shop category, laid out on the merchant grid
    /// (<see cref="Item.ItemSlot"/> set), cheapest tier first.
    /// </summary>
    /// <param name="configuration">The game configuration.</param>
    /// <param name="characterClass">The class of the champion.</param>
    /// <param name="category">The category.</param>
    /// <param name="overflow">The number of catalog items which didn't fit on the grid.</param>
    /// <returns>The items of the category.</returns>
    public static IReadOnlyList<Item> BuildCategoryItems(GameConfiguration configuration, CharacterClass characterClass, MobaShopCategory category, out int overflow)
        => BuildItems(configuration, characterClass, new[] { category }, out overflow);

    /// <summary>
    /// Like <see cref="BuildCategoryItems(GameConfiguration, CharacterClass, MobaShopCategory, out int)"/> for one tier only. Whoever needs the WHOLE catalog of a class
    /// must ask tier by tier: all the sets together don't fit on one merchant grid.
    /// </summary>
    /// <param name="configuration">The game configuration.</param>
    /// <param name="characterClass">The class of the champion.</param>
    /// <param name="category">The category.</param>
    /// <param name="tier">The tier.</param>
    /// <param name="overflow">The number of catalog items which didn't fit on the grid.</param>
    /// <returns>The items of the category and tier.</returns>
    public static IReadOnlyList<Item> BuildCategoryItems(GameConfiguration configuration, CharacterClass characterClass, MobaShopCategory category, MobaShopTier tier, out int overflow)
        => BuildItems(configuration, characterClass, new[] { category }, out overflow, tier);

    /// <summary>
    /// Builds the items a class sees on one menu page (one or more catalog categories sharing
    /// a single merchant grid, categories in the given order, cheapest tier first in each).
    /// </summary>
    /// <param name="configuration">The game configuration.</param>
    /// <param name="characterClass">The class of the champion.</param>
    /// <param name="page">The menu page (index into <see cref="MobaShopCatalog.Pages"/>).</param>
    /// <param name="overflow">The number of catalog items which didn't fit on the grid.</param>
    /// <returns>The items of the page.</returns>
    public static IReadOnlyList<Item> BuildPageItems(GameConfiguration configuration, CharacterClass characterClass, int page, out int overflow)
        => BuildItems(configuration, characterClass, MobaShopCatalog.Pages[page].Categories, out overflow, MobaShopCatalog.Pages[page].Tier, MobaShopCatalog.Pages[page].PackTogether);

    private static IReadOnlyList<Item> BuildItems(GameConfiguration configuration, CharacterClass characterClass, IReadOnlyList<MobaShopCategory> categories, out int overflow, MobaShopTier? tier = null, bool packTogether = false)
    {
        EnsureTierPrices(configuration);
        MobaPets.EnsureConfigured(configuration);
        MobaBuffs.EnsureConfigured(configuration);
        MobaBorrowedSets.EnsureConfigured(configuration);
        MobaItemTraits.EnsureShopShieldOptions(configuration);
        var family = MobaPassives.FamilyOf(characterClass.Number);
        var candidates = MobaShopCatalog.Entries
            .Where(e => categories.Contains(e.Category) && (tier is null || e.Tier == tier) && (e.Families is null || e.Families.Contains(family)))
            .Select(e => (Entry: e, Definition: configuration.Items.FirstOrDefault(d => d.Group == e.Group && d.Number == e.Number)))
            .Where(c => c.Definition is not null && IsUsableBy(c.Definition, characterClass))
            .OrderBy(c => categories.ToList().IndexOf(c.Entry.Category))
            .ThenBy(c => c.Entry.Tier)
            // Weapons and shields read in the same role order in every tier (balanced, offensive, resources / resistance, cooldown).
            .ThenBy(c => c.Entry.Category is MobaShopCategory.Weapons or MobaShopCategory.Offhand ? (int)c.Entry.Variant : 0)
            .ThenBy(c => c.Definition!.Group)
            .ThenBy(c => c.Definition!.Number)
            .ThenBy(c => c.Entry.Variant)
            .ToList();

        var items = new List<Item>();
        var occupied = new bool[GridRows, GridColumns];
        var seen = new HashSet<string>();
        overflow = 0;

        // Every category starts on its own row (the rows below the previous category's last one),
        // so a page reads top to bottom as consumables / accessories / wings, not as a jumble.
        MobaShopCategory? currentCategory = null;
        var startRow = 0;
        var lastRow = -1;
        foreach (var (entry, definition) in candidates)
        {
            if (currentCategory != entry.Category)
            {
                currentCategory = entry.Category;
                startRow = packTogether ? 0 : lastRow + 1;
            }

            // Entries that resolve to the very same item are offered once.
            var item = CreateItem(definition!, entry);
            if (!seen.Add(SignatureOf(item)))
            {
                continue;
            }

            if (TryPlace(occupied, definition!.Width, definition.Height, startRow) is not { } slot)
            {
                overflow++;
                continue;
            }

            item.ItemSlot = slot;
            items.Add(item);
            lastRow = Math.Max(lastRow, (slot / GridColumns) + definition.Height - 1);
        }

        return items;
    }

    /// <summary>Gets the price a catalog entry would have when bought (used by balance reports).</summary>
    /// <param name="configuration">The game configuration.</param>
    /// <param name="entry">The catalog entry.</param>
    /// <returns>The price in Zen, or 0 when the item definition doesn't exist.</returns>
    public static long PriceOfEntry(GameConfiguration configuration, MobaShopEntry entry)
        => EnsureTierPrices(configuration) && configuration.Items.FirstOrDefault(d => d.Group == entry.Group && d.Number == entry.Number) is { } definition
            ? PriceOf(CreateItem(definition, entry))
            : 0;

    private static string SignatureOf(Item item)
        => $"{item.Definition!.Group},{item.Definition.Number},{item.Level},{item.Durability},"
           + string.Join(";", item.ItemOptions.Select(o => $"{o.ItemOption!.OptionType?.Name}:{o.ItemOption.Number}:{o.Level}").OrderBy(x => x, StringComparer.Ordinal));

    private static bool EnsureTierPrices(GameConfiguration configuration)
    {
        if (_tierPrices is null)
        {
            lock (TierPriceLock)
            {
                if (_tierPrices is null)
                {
                    var (prices, scale) = BuildTierPrices(configuration);
                    _formulaScale = scale;
                    _tierPrices = prices;
                }
            }
        }

        return true;
    }

    private static long RoundPrice(double price) => Math.Max(10, (long)Math.Round(price / 10.0) * 10);

    /// <summary>
    /// Builds the equipment price ladder: every tier costs <see cref="TierPriceRatio"/> times the
    /// previous one (a 150 % gap: 100 / 250 / 625). The T1 price of a slot (weapon, each set piece,
    /// wings, ring, pendant) is what the old grade/options formula gives the T1 item, scaled so the
    /// average full T1 loadout costs <see cref="T1LoadoutPrice"/>; T2 and T3 items of the same slot
    /// (and family) are that price times 2.5 and 6.25. All variants of a tier cost the same.
    /// </summary>
    private static (Dictionary<(byte, short, byte?), long> Prices, double Scale) BuildTierPrices(GameConfiguration configuration)
    {
        var entries = MobaShopCatalog.Entries
            .Where(e => e.Category != MobaShopCategory.Consumables && e.Quantity == 1)
            .Select(e => (Entry: e, Definition: configuration.Items.FirstOrDefault(d => d.Group == e.Group && d.Number == e.Number)))
            .Where(c => c.Definition is not null)
            .ToList();

        // Formula price of the T1 item of every slot.
        var t1Formula = new Dictionary<string, long>();
        foreach (var (entry, definition) in entries.Where(c => c.Entry.Tier == MobaShopTier.T1))
        {
            // The first capes are sold at a lower level than the maximum, but their rung is priced like before, so no other price of the ladder moves.
            var priced = entry.Category == MobaShopCategory.Wings ? entry with { Level = null } : entry;
            t1Formula.TryAdd(SlotKeyOf(entry), UnitPriceOf(CreateItem(definition!, priced)));
        }

        // Scale so the average full T1 loadout (per family: weapon + set pieces + wings, plus the
        // shared ring and pendant) costs T1LoadoutPrice.
        var accessories = t1Formula.Where(kv => kv.Key.StartsWith("acc:", StringComparison.Ordinal)).Sum(kv => kv.Value);
        var families = Enum.GetValues<MobaFamily>();
        var loadoutTotal = families.Sum(f => t1Formula.Where(kv => kv.Key.StartsWith(f + ":", StringComparison.Ordinal)).Sum(kv => kv.Value) + accessories);
        var scale = T1LoadoutPrice / ((double)loadoutTotal / families.Length);

        var prices = new Dictionary<(byte, short, byte?), long>();
        foreach (var (entry, definition) in entries.OrderBy(c => c.Entry.Tier))
        {
            if (t1Formula.TryGetValue(SlotKeyOf(entry), out var basePrice))
            {
                prices.TryAdd((definition!.Group, (short)definition.Number, entry.Level), RoundPrice(basePrice * scale * Math.Pow(TierPriceRatio, (int)entry.Tier - 1)));
            }
        }

        return (prices, scale);
    }

    // Which "slot" of the ladder an entry belongs to: T1/T2/T3 items of the same slot are the same rung.
    private static string SlotKeyOf(MobaShopEntry entry) => entry.Category switch
    {
        MobaShopCategory.Weapons => $"{entry.Families![0]}:weapon",
        MobaShopCategory.Sets or MobaShopCategory.SetsSustain => $"{entry.Families![0]}:set{entry.Group}",
        MobaShopCategory.Wings => $"{entry.Families![0]}:wings",
        MobaShopCategory.Offhand => $"{entry.Families![0]}:offhand",
        MobaShopCategory.Pets => "acc:pendant",
        _ => entry.Number is 8 or 23 or 24 ? "acc:ring" : "acc:pendant",
    };

    private static long UnitPriceOf(Item item)
    {
        if (item.Definition is not { } definition)
        {
            return 0;
        }

        if (definition.Group == MobaTeleport.ScrollGroup && definition.Number == MobaTeleport.ScrollNumber)
        {
            return TeleportScrollPrice;
        }

        var score = (definition.DropLevel + 10) * (1 + (item.Level * 0.1));
        score += OptionLevelOf(item) * 8;
        score += HasLuck(item) ? 15 : 0;
        score += ExcellentCountOf(item) * 25;

        var perPoint = item.IsStackable() ? ConsumablePricePerPoint : PricePerPoint;
        var price = (long)Math.Round(score * perPoint);
        return item.IsStackable() ? Math.Max(1, price) : Math.Max(10, (price + 5) / 10 * 10);
    }

    // Consumables (potions etc.) have no qualified classes: everyone may use them.
    private static bool IsUsableBy(ItemDefinition definition, CharacterClass characterClass)
        => definition.QualifiedCharacters.Count == 0 || definition.QualifiedCharacters.Contains(characterClass);

    private static bool IsVendor(NonPlayerCharacter npc)
        => npc.CurrentMap is { } map
           && VendorsByMap.TryGetValue(map, out var vendors)
           && vendors.Contains(npc);

    private static ShopView BuildView(Player player, int page)
    {
        var view = new ShopView();
        if (player.SelectedCharacter?.CharacterClass is not { } characterClass)
        {
            return view;
        }

        var items = BuildPageItems(player.GameContext.Configuration, characterClass, page, out var overflow);
        if (overflow > 0)
        {
            player.Logger.LogWarning("[MOBA-SHOP] {Overflow} item(s) of page {Page} didn't fit on the grid.", overflow, MobaShopCatalog.Pages[page].Name);
        }

        foreach (var item in items)
        {
            view.Items[item.ItemSlot] = item;
        }

        return view;
    }

    private static byte? TryPlace(bool[,] occupied, int width, int height, int startRow)
    {
        for (var y = startRow; y + height <= GridRows; y++)
        {
            for (var x = 0; x + width <= GridColumns; x++)
            {
                if (IsFree(occupied, x, y, width, height))
                {
                    for (var dy = 0; dy < height; dy++)
                    {
                        for (var dx = 0; dx < width; dx++)
                        {
                            occupied[y + dy, x + dx] = true;
                        }
                    }

                    return (byte)((y * GridColumns) + x);
                }
            }
        }

        return null;
    }

    private static bool IsFree(bool[,] occupied, int x, int y, int width, int height)
    {
        for (var dy = 0; dy < height; dy++)
        {
            for (var dx = 0; dx < width; dx++)
            {
                if (occupied[y + dy, x + dx])
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// Pick priority for excellent options per variant, by the attribute they boost (lower =
    /// picked first when a tier doesn't take the whole pool; attributes not listed go last).
    /// Weapon options and armor options never appear on the same item, so both share one
    /// table per variant safely. Standard: raw offense / HP-and-mitigation first, resource
    /// sustain and the Zen bonus last - so a T1/T2 item reads as "damage/tanky" before it
    /// reads as "sustain/utility". Aggressive: crit + attack speed (weapons), reflection +
    /// defense rate (armor). Sustain: life / mana on kill (weapons), health and mana pool
    /// (armor). T3 takes all six, so variants only differ at T1/T2.
    /// </summary>
    private static readonly Dictionary<MobaShopVariant, Dictionary<AttributeDefinition, int>> ExcellentPickPriority = new()
    {
        [MobaShopVariant.Standard] = new()
        {
            [Stats.PhysicalBaseDmgIncrease] = 1,
            [Stats.WizardryBaseDmgIncrease] = 1,
            [Stats.MaximumHealth] = 1,
            [Stats.PhysicalBaseDmg] = 2,
            [Stats.WizardryBaseDmg] = 2,
            [Stats.ArmorDamageDecrease] = 2,
            [Stats.ExcellentDamageChance] = 3,
            [Stats.DefenseRatePvm] = 3,
            [Stats.AttackSpeedAny] = 4,
            [Stats.DamageReflection] = 4,
            [Stats.HealthAfterMonsterKillMultiplier] = 5,
            [Stats.MaximumMana] = 5,
            [Stats.ManaAfterMonsterKillMultiplier] = 6,
            [Stats.MoneyAmountRate] = 6,
        },
        [MobaShopVariant.Aggressive] = new()
        {
            [Stats.ExcellentDamageChance] = 1,
            [Stats.DamageReflection] = 1,
            [Stats.AttackSpeedAny] = 2,
            [Stats.DefenseRatePvm] = 2,
            [Stats.PhysicalBaseDmgIncrease] = 3,
            [Stats.WizardryBaseDmgIncrease] = 3,
            [Stats.MaximumHealth] = 3,
            [Stats.HealthAfterMonsterKillMultiplier] = 4,
            [Stats.MaximumMana] = 4,
            [Stats.PhysicalBaseDmg] = 5,
            [Stats.WizardryBaseDmg] = 5,
            [Stats.ArmorDamageDecrease] = 5,
            [Stats.ManaAfterMonsterKillMultiplier] = 6,
            [Stats.MoneyAmountRate] = 6,
        },
        [MobaShopVariant.Bulwark] = new()
        {
            [Stats.ArmorDamageDecrease] = 1,
            [Stats.MaximumHealth] = 1,
            [Stats.DefenseRatePvm] = 2,
            [Stats.DamageReflection] = 3,
            [Stats.PhysicalBaseDmgIncrease] = 4,
            [Stats.WizardryBaseDmgIncrease] = 4,
            [Stats.MaximumMana] = 5,
            [Stats.PhysicalBaseDmg] = 5,
            [Stats.WizardryBaseDmg] = 5,
            [Stats.ExcellentDamageChance] = 6,
            [Stats.AttackSpeedAny] = 6,
            [Stats.HealthAfterMonsterKillMultiplier] = 7,
            [Stats.ManaAfterMonsterKillMultiplier] = 7,
            [Stats.MoneyAmountRate] = 8,
        },
        [MobaShopVariant.Utility] = new()
        {
            [Stats.AttackSpeedAny] = 1,
            [Stats.ExcellentDamageChance] = 1,
            [Stats.MaximumMana] = 2,
            [Stats.ManaAfterMonsterKillMultiplier] = 2,
            [Stats.MaximumHealth] = 3,
            [Stats.DefenseRatePvm] = 3,
            [Stats.PhysicalBaseDmgIncrease] = 4,
            [Stats.WizardryBaseDmgIncrease] = 4,
            [Stats.PhysicalBaseDmg] = 5,
            [Stats.WizardryBaseDmg] = 5,
            [Stats.HealthAfterMonsterKillMultiplier] = 6,
            [Stats.ArmorDamageDecrease] = 6,
            [Stats.DamageReflection] = 7,
            [Stats.MoneyAmountRate] = 8,
        },
        [MobaShopVariant.Sustain] = new()
        {
            [Stats.HealthAfterMonsterKillMultiplier] = 1,
            [Stats.MaximumHealth] = 1,
            [Stats.PhysicalBaseDmgIncrease] = 2,
            [Stats.WizardryBaseDmgIncrease] = 2,
            [Stats.MaximumMana] = 2,
            [Stats.ManaAfterMonsterKillMultiplier] = 3,
            [Stats.MoneyAmountRate] = 3,
            [Stats.ExcellentDamageChance] = 4,
            [Stats.ArmorDamageDecrease] = 4,
            [Stats.AttackSpeedAny] = 5,
            [Stats.DefenseRatePvm] = 5,
            [Stats.PhysicalBaseDmg] = 6,
            [Stats.WizardryBaseDmg] = 6,
            [Stats.DamageReflection] = 6,
        },
    };

    /// <summary>
    /// The wing option (one per wing) each variant prefers, most wanted first; a wing that
    /// offers none of them falls back to its first option.
    /// </summary>
    private static readonly Dictionary<MobaShopVariant, AttributeDefinition[]> WingOptionPreference = new()
    {
        [MobaShopVariant.Standard] = new[] { Stats.MaximumHealth, Stats.DefenseIgnoreChance },
        [MobaShopVariant.Aggressive] = new[] { Stats.DefenseIgnoreChance, Stats.FullyReflectDamageAfterHitChance },
        [MobaShopVariant.Sustain] = new[] { Stats.MaximumHealth, Stats.FullyRecoverHealthAfterHitChance },
        [MobaShopVariant.Bulwark] = new[] { Stats.MaximumHealth, Stats.FullyRecoverHealthAfterHitChance },
        [MobaShopVariant.Utility] = new[] { Stats.DefenseIgnoreChance, Stats.MaximumHealth },
    };

    /// <summary>The (level, option level, luck, excellent count) tuple a full-price tier guarantees.</summary>
    /// <param name="tier">The tier.</param>
    /// <returns>The guaranteed stats for that tier.</returns>
    internal static (int Level, int OptionLevel, bool Luck, int Excellent) TierStatsOf(MobaShopTier tier) => tier switch
    {
        MobaShopTier.T2 => (14, 3, true, 4),
        MobaShopTier.T3 => (15, 4, true, 6),
        _ => (13, 2, true, 3),
    };

    internal static TemporaryItem CreateItem(ItemDefinition definition, MobaShopEntry entry)
    {
        // Per tier: item level, "Option" (+dmg/+def flat) level 1-4, whether it carries
        // Luck, and how many of the item's 6 possible excellent options it gets - T3 is
        // "full" (all 6), so by then every build converges; T1/T2 pick the top few by
        // ExcellentPickPriority, giving each tier real (if partial) identity. A shop
        // purchase always gets the tier's guaranteed stats in full - the RNG is reserved
        // for creep drops (see MobaCreepDrops), which is exactly why buying costs gold.
        var (level, optionLevel, luck, excellent) = TierStatsOf(entry.Tier);
        var hasSkill = definition.Skill is not null && entry.Tier != MobaShopTier.T1;
        if (entry.Category == MobaShopCategory.Offhand)
        {
            // Every book carries its skill from tier 1 (it raises the Aegis barrier); the shields carry none (see CreateItemCore).
            hasSkill = definition.Skill is not null;
        }

        if (entry.Category == MobaShopCategory.Pets)
        {
            // Pets carry no upgrade options; their level (Dark Horse / Raven) is the catalog level.
            (level, optionLevel, luck, excellent) = (0, 0, false, 0);
            hasSkill = definition.Skill is not null;
        }
        if (entry.Category == MobaShopCategory.Accessories)
        {
            // Rings and pendants are sold at +9 in every tier (2026-11-12, asked by the user); their own maximum is +4, so it is raised in the configuration in memory.
            if (definition.MaximumItemLevel < AccessoryLevel)
            {
                definition.MaximumItemLevel = AccessoryLevel;
            }

            level = AccessoryLevel;
        }

        if (entry.Category == MobaShopCategory.Wings)
        {
            // Wings are always sold full option: max level, luck, +4 option, one wing option.
            (level, optionLevel, luck, excellent) = (definition.MaximumItemLevel, 4, true, 0);
        }

        return CreateItemCore(definition, entry.Level ?? level, entry.Quantity, optionLevel, luck, excellent, hasSkill, entry.Variant);
    }

    /// <summary>
    /// Builds a MOBA item with explicit (rolled) stats instead of a tier's guaranteed ones -
    /// used by <see cref="MobaCreepDrops"/>, whose drops roll the item level and excellent
    /// count independently instead of always giving the tier's guaranteed maximum.
    /// </summary>
    /// <param name="definition">The item definition.</param>
    /// <param name="level">The rolled item level (clamped to the item's own max).</param>
    /// <param name="optionLevel">The "Option" (+dmg/+def) level, 1-4, or 0 for none.</param>
    /// <param name="luck">Whether the item carries Luck.</param>
    /// <param name="excellent">How many excellent options (by <see cref="ExcellentPickPriority"/>) it carries.</param>
    /// <param name="hasSkill">Whether the item carries its innate skill proc.</param>
    /// <param name="variant">Which mix of options the item carries.</param>
    /// <returns>The item.</returns>
    internal static TemporaryItem CreateRolledItem(ItemDefinition definition, int level, int optionLevel, bool luck, int excellent, bool hasSkill, MobaShopVariant variant)
    {
        var item = CreateItemCore(definition, level, 1, optionLevel, luck, excellent, hasSkill, variant);
        item.StorePrice = CreepDropSellPrice;
        return item;
    }

    private static TemporaryItem CreateItemCore(ItemDefinition definition, int level, byte quantity, int optionLevel, bool luck, int excellent, bool hasSkill, MobaShopVariant variant)
    {
        var item = new TemporaryItem { Definition = definition };

        item.Level = (byte)Math.Min(Math.Max(0, level), definition.MaximumItemLevel);
        item.Durability = definition.Group == 14 && quantity > 1 && !item.IsWearable()
            ? Math.Max(1, (int)quantity) // packs are bigger than the S6 stack size
            : definition.Durability > 1 && !item.IsWearable()
                ? Math.Clamp((int)quantity, 1, definition.Durability)
                : definition.Durability;

        var possibleOptions = definition.PossibleItemOptions.SelectMany(o => o.PossibleOptions).ToList();
        if (optionLevel > 0 && possibleOptions.FirstOrDefault(o => o.OptionType == ItemOptionTypes.Option) is { } option)
        {
            item.ItemOptions.Add(new ItemOptionLink { ItemOption = option, Level = Math.Min(optionLevel, option.LevelDependentOptions.Count > 0 ? option.LevelDependentOptions.Max(l => l.Level) : optionLevel) });
        }

        if (luck && possibleOptions.FirstOrDefault(o => o.OptionType == ItemOptionTypes.Luck) is { } luckOption)
        {
            item.ItemOptions.Add(new ItemOptionLink { ItemOption = luckOption });
        }

        // The "full" tier (all six options, T3) leaves the Zen bonus out: gold is for the first two tiers, by then the loadout is nearly complete.
        var excellentOptions = possibleOptions.Where(o => o.OptionType == ItemOptionTypes.Excellent && (excellent < 6 || o.PowerUpDefinition?.TargetAttribute != Stats.MoneyAmountRate))
            .OrderBy(o => o.PowerUpDefinition?.TargetAttribute is { } attribute && ExcellentPickPriority[ExcellentPickPriority.ContainsKey(variant) ? variant : MobaShopVariant.Standard].TryGetValue(attribute, out var priority) ? priority : int.MaxValue)
            .ThenBy(o => o.Number)
            .Take(excellent);
        foreach (var excellentOption in excellentOptions)
        {
            item.ItemOptions.Add(new ItemOptionLink { ItemOption = excellentOption });
        }

        // Wings have no excellent options; each carries exactly one "wing option" instead, and
        // that choice is what tells the wing variants apart.
        var wingOptions = possibleOptions.Where(o => o.OptionType == ItemOptionTypes.Wing).ToList();
        if (wingOptions.Count > 0)
        {
            var preferred = WingOptionPreference[variant]
                .Select(a => wingOptions.FirstOrDefault(o => o.PowerUpDefinition?.TargetAttribute == a))
                .FirstOrDefault(o => o is not null);
            item.ItemOptions.Add(new ItemOptionLink { ItemOption = preferred ?? wingOptions.OrderBy(o => o.Number).First() });
        }

        // Fenrir: the variant picks the colour (black = damage, blue = defense, gold = life / mana / damage).
        if (definition.Group == 13 && definition.Number == 37)
        {
            var colour = variant switch
            {
                MobaShopVariant.Aggressive => ItemOptionTypes.BlackFenrir,
                MobaShopVariant.Sustain => ItemOptionTypes.GoldFenrir,
                _ => ItemOptionTypes.BlueFenrir,
            };
            foreach (var fenrirOption in possibleOptions.Where(o => o.OptionType == colour))
            {
                item.ItemOptions.Add(new ItemOptionLink { ItemOption = fenrirOption });
            }
        }

        // Trainable pets (Dark Horse / Dark Raven) are sold at their maximum pet level.
        if (definition.MaximumItemLevel == MobaPets.MaxPetLevel && item.Level > 0)
        {
            item.PetExperience = MobaPets.PetExperienceOfLevel(item.Level);
        }

        // No shield gives a skill (2026-12-01, user decision): neither the former shield skill nor the native one of the item.
        item.HasSkill = hasSkill && definition.Group != ShieldItemGroup;
        return item;
    }

    // The price of one unit as the client shows it (it multiplies by the units of the stack). The recovery potions have their own MOBA price list: showing the
    // native one made the shop show 77 for what it charged 9 (found 2026-11-25).
    private static long ShownUnitPriceOf(Item item)
        => item.Definition is { Group: 14 } potion && PotionPackPrices.TryGetValue((short)potion.Number, out var packPrice)
            ? packPrice / MobaShopCatalog.PotionPackSize
            : UnitPriceOf(item);

    private static async ValueTask SendPricesAsync(Player player, ShopView view)
    {
        var prices = new Dictionary<(ushort, byte, byte, bool, byte), MobaShopPrice>();
        var inventoryItems = player.Inventory?.Items ?? Enumerable.Empty<Item>();
        foreach (var item in view.Items.Values.Concat(inventoryItems))
        {
            if (item.Definition is not { } definition)
            {
                continue;
            }

            var perUnit = item.IsStackable();
            var price = new MobaShopPrice(
                (ushort)((definition.Group * 512) + definition.Number),
                item.IsTrainablePet() ? (byte)0 : item.Level, // the item serializer sends the level of trainable pets (Dark Horse / Raven) as 0
                (byte)OptionLevelOf(item),
                HasLuck(item),
                (byte)ExcellentCountOf(item),
                perUnit,
                (uint)Math.Clamp(perUnit ? ShownUnitPriceOf(item) : PriceOf(item), 0, uint.MaxValue));
            prices[(price.ItemType, price.Level, price.OptionLevel, price.HasLuck, price.ExcellentCount)] = price;
        }

        await player.InvokeViewPlugInAsync<IMobaShopPlugIn>(p => p.ShowPricesAsync(prices.Values, SellPercent)).ConfigureAwait(false);
        await player.InvokeViewPlugInAsync<IMobaShopPlugIn>(p => p.ShowItemTraitsAsync(MobaItemTraits.TooltipTraits)).ConfigureAwait(false);
        await player.InvokeViewPlugInAsync<IMobaShopPlugIn>(p => p.ShowShieldOptionsAsync(MobaItemTraits.ShieldOptionTable)).ConfigureAwait(false);
        if (player.SelectedCharacter?.CharacterClass is { } characterClass)
        {
            var steps = MobaShopGuide.StepsFor(player.GameContext.Configuration, characterClass);
            var roles = MobaShopGuide.SetRolesFor(characterClass);
            await player.InvokeViewPlugInAsync<IMobaShopPlugIn>(p => p.ShowRecommendedAsync(steps, roles)).ConfigureAwait(false);
        }
    }

    internal static int OptionLevelOf(Item item)
        => item.ItemOptions.FirstOrDefault(o => o.ItemOption?.OptionType == ItemOptionTypes.Option)?.Level ?? 0;

    internal static bool HasLuck(Item item)
        => item.ItemOptions.Any(o => o.ItemOption?.OptionType == ItemOptionTypes.Luck);

    /// <summary>
    /// The number of "excellent" bits the client sees in the serialized item: excellent options,
    /// the wing option (one bit) and the Fenrir colour (one bit, however many options it carries).
    /// </summary>
    /// <param name="item">The item.</param>
    /// <returns>The excellent bit count.</returns>
    internal static int ExcellentCountOf(Item item)
        => item.ItemOptions.Count(o => o.ItemOption?.OptionType == ItemOptionTypes.Excellent || o.ItemOption?.OptionType == ItemOptionTypes.Wing)
           + item.ItemOptions.Select(o => o.ItemOption?.OptionType).Where(t => t == ItemOptionTypes.BlackFenrir || t == ItemOptionTypes.BlueFenrir || t == ItemOptionTypes.GoldFenrir).Distinct().Count();

    private sealed class ShopView
    {
        public Dictionary<byte, Item> Items { get; } = new();
    }
}

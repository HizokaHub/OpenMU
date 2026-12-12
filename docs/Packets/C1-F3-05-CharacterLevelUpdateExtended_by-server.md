# C1 F3 05 - CharacterLevelUpdateExtended (by server)

## Is sent when

After a character leveled up.

## Causes the following actions on the client side

Updates the level (and other related stats) in the game client and shows an effect.

## Structure

| Index | Length | Data Type | Value | Description |
|-------|--------|-----------|-------|-------------|
| 0 | 1 |   Byte   | 0xC1  | [Packet type](PacketTypes.md) |
| 1 | 1 |    Byte   |   34   | Packet header - length of the packet |
| 2 | 1 |    Byte   | 0xF3  | Packet header - packet type identifier |
| 3 | 1 |    Byte   | 0x05  | Packet header - sub packet type identifier |
| 4 | 2 | ShortLittleEndian |  | Level |
| 6 | 4 | IntegerLittleEndian |  | LevelUpPoints |
| 10 | 4 | IntegerLittleEndian |  | MaximumHealth |
| 14 | 4 | IntegerLittleEndian |  | MaximumMana |
| 18 | 4 | IntegerLittleEndian |  | MaximumShield |
| 22 | 4 | IntegerLittleEndian |  | MaximumAbility |
| 26 | 2 | ShortLittleEndian |  | FruitPoints |
| 28 | 2 | ShortLittleEndian |  | MaximumFruitPoints |
| 30 | 2 | ShortLittleEndian |  | NegativeFruitPoints |
| 32 | 2 | ShortLittleEndian |  | MaximumNegativeFruitPoints |
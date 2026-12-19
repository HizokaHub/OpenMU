using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

// The two things the public web needs from Cloudflare: the "are you a person?" check of the registration form (Turnstile)
// and keeping the DNS record of the game server pointed at the address of this house, which the provider may change.
// The keys live in a file outside the repository (tools/guardar-claves-cloudflare.ps1); without them both are just off.

internal sealed record CloudflareKeys(string? DnsToken, string? TurnstileSiteKey, string? TurnstileSecret)
{
    public bool HasCaptcha => !string.IsNullOrWhiteSpace(this.TurnstileSiteKey) && !string.IsNullOrWhiteSpace(this.TurnstileSecret);

    // Read on every use, so that new keys work without restarting the portal.
    public static CloudflareKeys Load(PortalOptions options, ILogger logger)
    {
        var path = Environment.ExpandEnvironmentVariables(options.CloudflareKeysFile);
        try
        {
            if (File.Exists(path))
            {
                return JsonSerializer.Deserialize<CloudflareKeys>(File.ReadAllText(path), JsonSerializerOptions.Web) ?? new(null, null, null);
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            logger.LogWarning("Could not read the Cloudflare keys file: {Message}", ex.Message);
        }

        return new(null, null, null);
    }
}

internal static class Turnstile
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };

    // Returns false when Cloudflare rejects the answer and also when it can't be asked: no account without the check.
    public static async Task<bool> VerifyAsync(PortalOptions options, string secret, string? answer, IPAddress? visitor, ILogger logger)
    {
        if (string.IsNullOrWhiteSpace(answer) || answer.Length > 2048)
        {
            return false;
        }

        var form = new Dictionary<string, string> { ["secret"] = secret, ["response"] = answer };
        if (visitor is not null)
        {
            form["remoteip"] = visitor.ToString();
        }

        try
        {
            using var response = await Http.PostAsync(options.TurnstileVerifyUrl, new FormUrlEncodedContent(form)).ConfigureAwait(false);
            var result = await response.Content.ReadFromJsonAsync<JsonElement>().ConfigureAwait(false);
            return result.TryGetProperty("success", out var success) && success.GetBoolean();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogWarning("Could not verify the captcha: {Message}", ex.Message);
            return false;
        }
    }
}

// Every few minutes: if the public address of this PC is not the one in the DNS record of the game server, it changes the record.
// The game server notices the new address by itself.
internal sealed class GameDnsUpdater(PortalOptions options, ILogger<GameDnsUpdater> logger) : BackgroundService
{
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(15) };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.IsNullOrWhiteSpace(options.GameDnsRecord))
        {
            return;
        }

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(options.GameDnsCheckMinutes));
        do
        {
            try
            {
                if (CloudflareKeys.Load(options, logger).DnsToken is { Length: > 0 } token)
                {
                    await this.UpdateAsync(token, stoppingToken).ConfigureAwait(false);
                }
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("Could not check the DNS record {Record}: {Message}", options.GameDnsRecord, ex.Message);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false));
    }

    private async Task UpdateAsync(string token, CancellationToken cancellationToken)
    {
        var trace = await this._http.GetStringAsync(options.PublicAddressUrl, cancellationToken).ConfigureAwait(false);
        var line = trace.Split('\n').FirstOrDefault(l => l.StartsWith("ip=", StringComparison.Ordinal));
        if (!IPAddress.TryParse(line?[3..].Trim(), out var address) || address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
        {
            throw new FormatException("the public IPv4 address could not be determined");
        }

        var zone = options.GameDnsRecord[(options.GameDnsRecord.IndexOf('.') + 1)..];
        var zones = await this.SendAsync(token, HttpMethod.Get, $"zones?name={zone}", null, cancellationToken).ConfigureAwait(false);
        if (zones.GetArrayLength() == 0)
        {
            throw new InvalidOperationException($"the token has no access to the zone {zone}");
        }

        var zoneId = zones[0].GetProperty("id").GetString();
        var records = await this.SendAsync(token, HttpMethod.Get, $"zones/{zoneId}/dns_records?type=A&name={options.GameDnsRecord}", null, cancellationToken).ConfigureAwait(false);
        if (records.GetArrayLength() == 0)
        {
            throw new InvalidOperationException("the record does not exist");
        }

        var record = records[0];
        var current = record.GetProperty("content").GetString();
        if (current == address.ToString())
        {
            return;
        }

        var recordId = record.GetProperty("id").GetString();
        await this.SendAsync(token, HttpMethod.Patch, $"zones/{zoneId}/dns_records/{recordId}", new { content = address.ToString() }, cancellationToken).ConfigureAwait(false);
        logger.LogInformation("DNS record {Record} changed from {Old} to {New}.", options.GameDnsRecord, current, address);
    }

    private async Task<JsonElement> SendAsync(string token, HttpMethod method, string path, object? body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, options.CloudflareApiUrl + path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim());
        if (body is not null)
        {
            request.Content = new StringContent(JsonSerializer.Serialize(body), System.Text.Encoding.UTF8, "application/json");
        }

        using var response = await this._http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken).ConfigureAwait(false);
        return json.GetProperty("result").Clone();
    }
}

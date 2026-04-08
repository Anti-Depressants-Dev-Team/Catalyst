using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Catalyst.Models;

namespace Catalyst.Services;

public class IgdbService
{
    private readonly HttpClient _httpClient = new();
    private IgdbConfig? _config;
    private string? _accessToken;
    private DateTime _tokenExpiry;

    private static readonly string AppDataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Catalyst");
    private static readonly string ConfigFilePath = Path.Combine(AppDataFolder, "igdb_config.json");

    public IgdbService()
    {
        LoadConfig();
    }

    private void LoadConfig()
    {
        try
        {
            Directory.CreateDirectory(AppDataFolder);
            if (!File.Exists(ConfigFilePath))
            {
                var defaultConfig = new IgdbConfig();
                File.WriteAllText(ConfigFilePath, JsonSerializer.Serialize(defaultConfig, new JsonSerializerOptions { WriteIndented = true }));
                _config = defaultConfig;
                return;
            }

            var json = File.ReadAllText(ConfigFilePath);
            _config = JsonSerializer.Deserialize<IgdbConfig>(json);
        }
        catch
        {
            _config = new IgdbConfig();
        }
    }

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_config?.ClientId) && !string.IsNullOrWhiteSpace(_config?.ClientSecret);

    private async Task<bool> EnsureAuthenticatedAsync()
    {
        if (!IsConfigured) return false;
        
        if (!string.IsNullOrEmpty(_accessToken) && DateTime.UtcNow < _tokenExpiry)
            return true;

        try
        {
            var url = $"https://id.twitch.tv/oauth2/token?client_id={_config!.ClientId}&client_secret={_config.ClientSecret}&grant_type=client_credentials";
            
            var request = new HttpRequestMessage(HttpMethod.Post, url);
            var response = await _httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode) return false;

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            
            if (doc.RootElement.TryGetProperty("access_token", out var tokenProp))
                _accessToken = tokenProp.GetString();
                
            if (doc.RootElement.TryGetProperty("expires_in", out var expiresProp))
                _tokenExpiry = DateTime.UtcNow.AddSeconds(expiresProp.GetInt32() - 60); // 60s buffer

            return !string.IsNullOrEmpty(_accessToken);
        }
        catch
        {
            return false;
        }
    }

    public async Task<IgdbGameResult?> SearchGameAsync(string gameName)
    {
        if (!await EnsureAuthenticatedAsync())
            return null;

        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "https://api.igdb.com/v4/games");
            request.Headers.Add("Client-ID", _config!.ClientId);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);

            // Clean the name slightly more for searching, remove special chars
            var safeName = gameName.Replace("\"", "").Trim();
            
            // Search query with specific fields
            string query = $"search \"{safeName}\";\nfields name, summary, cover.url;\nlimit 1;";
            request.Content = new StringContent(query, Encoding.UTF8, "text/plain");

            var response = await _httpClient.SendAsync(request);
            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadAsStringAsync();
            var results = JsonSerializer.Deserialize<List<IgdbGameResult>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (results != null && results.Count > 0)
            {
                var match = results[0];
                if (match.Cover != null && !string.IsNullOrEmpty(match.Cover.Url))
                {
                    // IGDB returns URLs like "//images.igdb.com/..."
                    if (match.Cover.Url.StartsWith("//"))
                        match.Cover.Url = "https:" + match.Cover.Url;
                        
                    // Upgrade standard thumbnail to big cover
                    match.Cover.Url = match.Cover.Url.Replace("t_thumb", "t_cover_big_2x");
                }
                return match;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"IGDB Search error: {ex.Message}");
        }

        return null;
    }

    public async Task<string?> DownloadCoverImageAsync(string gameId, string url)
    {
        try
        {
            var coversDir = Path.Combine(AppDataFolder, "covers");
            Directory.CreateDirectory(coversDir);
            
            var extension = ".png";
            if (url.Contains(".jpg") || url.Contains(".jpeg")) extension = ".jpg";
            else if (url.Contains(".webp")) extension = ".webp";
            
            var destPath = Path.Combine(coversDir, $"{gameId}_igdb{extension}");
            
            if (File.Exists(destPath))
                return destPath;

            var imageBytes = await _httpClient.GetByteArrayAsync(url);
            await File.WriteAllBytesAsync(destPath, imageBytes);
            return destPath;
        }
        catch
        {
            return null;
        }
    }
}

public class IgdbGameResult
{
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public IgdbCover? Cover { get; set; }
}

public class IgdbCover
{
    public long Id { get; set; }
    public string Url { get; set; } = string.Empty;
}

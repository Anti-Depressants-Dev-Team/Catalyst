using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Catalyst.Models;

namespace Catalyst.Services;

public class DataService
{
    private static readonly string AppDataFolder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Catalyst");

    private static readonly string GamesFilePath =
        Path.Combine(AppDataFolder, "games.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task<List<Game>> LoadGamesAsync()
    {
        if (!File.Exists(GamesFilePath))
            return [];

        try
        {
            await using var stream = File.OpenRead(GamesFilePath);
            return await JsonSerializer.DeserializeAsync<List<Game>>(stream, JsonOptions) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public async Task SaveGamesAsync(IEnumerable<Game> games)
    {
        Directory.CreateDirectory(AppDataFolder);

        await using var stream = new FileStream(GamesFilePath, FileMode.Create);
        await JsonSerializer.SerializeAsync(stream, games, JsonOptions);
    }
}

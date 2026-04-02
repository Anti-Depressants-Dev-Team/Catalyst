using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Catalyst.Models;

namespace Catalyst.Services;

public class GameScannerService
{
    private static readonly HashSet<string> IgnoredKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "uninstall", "unins000", "vcredist", "dxsetup", 
        "crashreporter", "cef", "redist", "setup", "update", "launch"
    };

    public async Task<List<Game>> ScanDirectoryAsync(string rootPath)
    {
        var foundGames = new List<Game>();

        if (string.IsNullOrWhiteSpace(rootPath) || !Directory.Exists(rootPath))
            return foundGames;

        return await Task.Run(() =>
        {
            try
            {
                var exeFiles = Directory.EnumerateFiles(rootPath, "*.exe", SearchOption.AllDirectories);

                // Group by directory to find the "main" executable if multiple exist
                var groupedByDir = exeFiles.GroupBy(Path.GetDirectoryName);

                foreach (var dirGroup in groupedByDir)
                {
                    // Filter out ignored keywords
                    var validExes = dirGroup.Where(p => 
                        !IgnoredKeywords.Any(k => Path.GetFileNameWithoutExtension(p).Contains(k, StringComparison.OrdinalIgnoreCase))
                    ).ToList();

                    if (!validExes.Any())
                        continue;

                    // Naive heuristic: The largest .exe in a folder is usually the main game engine binary
                    string? mainExe = validExes.OrderByDescending(p => new FileInfo(p).Length).FirstOrDefault();

                    if (mainExe != null)
                    {
                        var versionInfo = FileVersionInfo.GetVersionInfo(mainExe);
                        
                        string gameName = !string.IsNullOrWhiteSpace(versionInfo.ProductName) 
                            ? versionInfo.ProductName 
                            : Path.GetFileNameWithoutExtension(mainExe);

                        foundGames.Add(new Game
                        {
                            Name = gameName,
                            Description = versionInfo.FileDescription ?? "No description available.",
                            Command = mainExe,
                            ProcessName = Path.GetFileNameWithoutExtension(mainExe),
                            Type = Catalyst.Models.GameType.Win32
                        });
                    }
                }
            }
            catch (UnauthorizedAccessException)
            {
                // Silently ignore folders we don't have access to
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error scanning directory: {ex.Message}");
            }

            return foundGames;
        });
    }
}

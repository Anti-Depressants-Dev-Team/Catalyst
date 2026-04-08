using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Catalyst.Helpers;
using Catalyst.Models;
using Microsoft.Win32;

namespace Catalyst.Services;

public class GameScannerService
{
    private readonly IgdbService _igdbService = new();
    // ───────────────────────── IGNORE LISTS ─────────────────────────

    /// <summary>
    /// Executable filenames (without extension) that are never games.
    /// </summary>
    private static readonly HashSet<string> IgnoredExeNames = new(StringComparer.OrdinalIgnoreCase)
    {
        // Setup / Installers
        "uninstall", "unins000", "unins001", "unins002", "setup", "install",
        "installer", "autorun", "autoplay",

        // Redistributables
        "vcredist", "vcredist_x86", "vcredist_x64", "vc_redist.x86", "vc_redist.x64",
        "dxsetup", "dxwebsetup", "dotnetfx", "ndp48-web", "oalinst",
        "physxsetup", "physx", "msvcr", "msvcp",

        // Engine helpers / crash handlers
        "crashreporter", "crashhandler", "crashpad_handler", "unityCrashHandler32",
        "unityCrashHandler64", "UnityCrashHandler", "errorreporter", "bugreporter",
        "cef", "cefsimple", "cefprocess", "crashsender", "sendrpt",

        // Anti-cheat
        "easyanticheat", "easyanticheat_setup", "eac_launcher",
        "battleye", "beservice", "beclient", "belauncher",
        "vanguard", "vgtray", "vgc",

        // Updaters / Launchers / Helpers
        "update", "updater", "patcher", "launcher", "bootstrapper",
        "helper", "service", "cleanup", "watchdog", "monitor",
        "reporter", "diagnostics", "benchmark", "config", "configurator",
        "editor", "tool", "tools", "toolbox", "sdk",

        // Common non-game software names
        "chrome", "firefox", "msedge", "opera", "brave", "vivaldi", "safari",
        "code", "devenv", "msbuild", "node", "npm", "python", "python3", "pythonw",
        "java", "javaw", "javaws",
        "winword", "excel", "powerpnt", "outlook", "onenote", "teams", "msteams",
        "discord", "slack", "telegram", "whatsapp", "signal", "zoom", "skype",
        "spotify", "vlc", "wmplayer", "foobar2000", "audacity",
        "obs32", "obs64", "obs-studio", "streamlabs",
        "photoshop", "illustrator", "afterfx", "premiere", "acrobat", "acrord32",
        "gimp", "inkscape", "blender", "krita", "paint",
        "winrar", "7zfm", "7zg", "peazip",
        "notepad", "notepad++", "sublime_text", "atom",
        "putty", "winscp", "filezilla",
        "ccleaner", "ccenhancer", "defraggler", "speccy", "recuva",
        "malwarebytes", "mbam", "avast", "avg", "norton", "kaspersky",
        "everything", "listary", "keypirinha",
        "hwinfo32", "hwinfo64", "gpuz", "cpuz", "afterburner", "msiafterburner",
        "nvidia", "nvcplui", "nvcontainer", "nvsphelper",
        "amd", "radeonSoftware", "cnext",
        "regedit", "taskmgr", "mmc", "dxdiag", "cmd", "powershell", "pwsh",
        "git", "git-bash", "mintty",
        "virtualbox", "vmware", "docker", "wsl",
        "qbittorrent", "utorrent", "bittorrent", "deluge",
        "anydesk", "teamviewer",
        "nircmd", "nircmdc", "curl", "wget",
    };

    /// <summary>
    /// Keywords in the exe filename that disqualify it as a game.
    /// </summary>
    private static readonly string[] IgnoredExeKeywords =
    [
        "uninstall", "unins0", "redist", "setup", "install", "update",
        "crash", "report", "helper", "service", "daemon", "agent",
        "tray", "overlay", "hook", "inject", "proxy", "stub",
        "diag", "repair", "cleanup", "migrate",
        "webview", "cefsharp", "browser", "webengine",
        "dotnet", "netfx", "vcrun", "msvc",
        "launcher", "bootstrap", "bootstrapper", "tool", "config", "benchmark", "settings"
    ];

    /// <summary>
    /// Directory name segments that indicate non-game content.
    /// </summary>
    private static readonly HashSet<string> IgnoredDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        "redistributables", "redist", "_commonredist", "directx", "__support",
        "vcredist", "dotnetfx", "support", "engine", "bin", "binaries",
        "steamworks", "prerequisites", "__installer", "easyanticheat",
        "battleye", "anticheat", ".git", ".vs", "node_modules",
        "$recycle.bin", "system volume information", "windows",
        "syswow64", "system32", "microsoft", "windowsapps",
        "common files", "internet explorer", "windows defender",
        "windows mail", "windows media player", "windows nt",
        "windows photo viewer", "windows sidebar", "windowspowershell",
        "reference assemblies", "msbuild", "dotnet", "nuget",
        "package cache", "installer", "temp", "tmp",
        "steamworks shared", "steam controller configs", "launcher"
    };

    /// <summary>
    /// Top-level folder names inside Program Files that should NOT be scanned.
    /// These are well-known non-game applications.
    /// </summary>
    private static readonly HashSet<string> IgnoredProgramFolders = new(StringComparer.OrdinalIgnoreCase)
    {
        // Browsers
        "Google", "Mozilla Firefox", "Mozilla Maintenance Service", "Internet Explorer",
        "Microsoft", "BraveSoftware", "Opera", "Vivaldi",

        // Development tools
        "Microsoft Visual Studio", "Microsoft VS Code", "JetBrains", "Git",
        "nodejs", "Python", "Python39", "Python310", "Python311", "Python312",
        "Java", "dotnet", "CMake", "LLVM", "Rust", "Go",
        "Docker", "Kubernetes", "PowerShell", "WindowsPowerShell",

        // Office / Productivity
        "Microsoft Office", "Microsoft Office 15", "LibreOffice",
        "Adobe", "GIMP 2", "Inkscape", "Audacity", "Blender Foundation",
        "VideoLAN", "VLC", "foobar2000", "Spotify",

        // System / Utilities
        "Windows Defender", "Windows NT", "Windows Mail",
        "NVIDIA Corporation", "AMD", "Intel", "Realtek",
        "7-Zip", "WinRAR", "PeaZip",
        "CCleaner", "Malwarebytes", "Avast Software",
        "TeamViewer", "AnyDesk", "PuTTY", "WinSCP", "FileZilla FTP Client",
        "Everything", "Notepad++", "Sublime Text",
        "Oracle", "MySQL", "PostgreSQL", "MongoDB",
        "VMware", "VirtualBox", "Hyper-V",
        "qBittorrent", "Windows Defender Advanced Threat Protection",

        // Hardware / Drivers
        "ASUS", "MSI", "Corsair", "Logitech", "Razer",
        "SteelSeries", "HyperX", "NZXT",

        // Communications
        "Discord", "Slack", "Zoom", "Microsoft Teams", "Telegram Desktop",

        // Other non-game
        "OBS Studio", "Streamlabs OBS",
        "Overwolf", "Overwolf Beta",
        "Reference Assemblies", "MSBuild", "NuGet",
        "Package Cache", "WindowsApps", "Common Files",
        "IIS", "IIS Express",
    };

    /// <summary>
    /// Minimum .exe file size in bytes to consider (games are usually > 1 MB).
    /// </summary>
    private const long MinExeSizeBytes = 1_000_000; // 1 MB

    // ───────────────────────── PUBLIC API ─────────────────────────

    /// <summary>
    /// Scan a specific directory for games.
    /// </summary>
    public async Task<List<Game>> ScanDirectoryAsync(string rootPath)
    {
        if (string.IsNullOrWhiteSpace(rootPath) || !Directory.Exists(rootPath))
            return [];

        return await ScanFolderAsync(rootPath, isPlatformFolder: false);
    }

    /// <summary>
    /// Scan the entire system for games: Steam libraries, Epic, GOG, common paths.
    /// </summary>
    public async Task<List<Game>> ScanSystemAsync(IProgress<string>? progress = null)
    {
        var allGames = new List<Game>();
        var scannedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 1. Steam libraries — high confidence, these are always games
        progress?.Report("Scanning Steam libraries...");
        foreach (var steamPath in GetSteamLibraryPaths())
        {
            if (scannedPaths.Add(steamPath) && Directory.Exists(steamPath))
            {
                allGames.AddRange(await ScanFolderAsync(steamPath, isPlatformFolder: true));
            }
        }

        // 2. Epic Games — high confidence
        progress?.Report("Scanning Epic Games...");
        var epicPath = GetEpicGamesPath();
        if (!string.IsNullOrEmpty(epicPath) && scannedPaths.Add(epicPath) && Directory.Exists(epicPath))
        {
            allGames.AddRange(await ScanFolderAsync(epicPath, isPlatformFolder: true));
        }

        // 3. GOG Galaxy — high confidence
        progress?.Report("Scanning GOG Galaxy...");
        foreach (var gogPath in GetGogGamePaths())
        {
            if (scannedPaths.Add(gogPath) && Directory.Exists(gogPath))
            {
                allGames.AddRange(await ScanFolderAsync(gogPath, isPlatformFolder: true));
            }
        }

        // 4. Dedicated game folders on drives (high confidence)
        progress?.Report("Scanning dedicated game folders...");
        foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType == DriveType.Fixed))
        {
            var gameFolders = new[] { "Games", "game", "SteamLibrary\\steamapps\\common" };
            foreach (var folder in gameFolders)
            {
                var path = Path.Combine(drive.RootDirectory.FullName, folder);
                if (scannedPaths.Add(path) && Directory.Exists(path))
                {
                    allGames.AddRange(await ScanFolderAsync(path, isPlatformFolder: true));
                }
            }
        }

        // 5. Program Files — low confidence, only scan known game publisher subfolders
        progress?.Report("Scanning Program Files for games...");
        await ScanProgramFilesSelectiveAsync(allGames, scannedPaths);

        progress?.Report($"Scan complete. Found {allGames.Count} games.");

        return allGames;
    }

    // ───────────────────────── CORE SCAN LOGIC ─────────────────────────

    private async Task<List<Game>> ScanFolderAsync(string rootPath, bool isPlatformFolder)
    {
        var foundGames = new List<Game>();

        try
        {
            var exeFiles = Directory.EnumerateFiles(rootPath, "*.exe", new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true,
                MaxRecursionDepth = 4
            });

            // Group by top-level subdirectory (each subfolder = one game)
            var groupedByDir = exeFiles
                .Where(p => !IsInIgnoredDirectory(p))
                .GroupBy(p => GetGameRootFolder(p, rootPath));

            foreach (var dirGroup in groupedByDir)
            {
                // Filter out obviously non-game executables
                var validExes = dirGroup.Where(IsValidGameExe).ToList();
                if (validExes.Count == 0) continue;

                // Pick the largest valid exe as the main game binary
                string? mainExe = validExes
                    .OrderByDescending(GetFileSize)
                    .FirstOrDefault();

                if (mainExe is null) continue;

                // Size check — skip tiny executables
                long exeSize = GetFileSize(mainExe);

                // Absolutely skip anything under 250 KB (even in platform folders)
                if (exeSize < 250_000)
                    continue;

                // Stop scanning normal folders if under 1 MB
                if (exeSize < MinExeSizeBytes && !isPlatformFolder)
                    continue;

                // For non-platform folders, even with large exe, apply stricter naming checks
                if (!isPlatformFolder && LooksLikeNonGameByName(dirGroup.Key))
                    continue;

                try
                {
                    var game = await CreateGameFromExeAsync(mainExe);
                    if (game is not null)
                        foundGames.Add(game);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error processing {mainExe}: {ex.Message}");
                }
            }
        }
        catch (UnauthorizedAccessException) { }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error scanning directory {rootPath}: {ex.Message}");
        }

        return foundGames;
    }

    /// <summary>
    /// Scan Program Files but ONLY look at subfolders that aren't in the ignore list.
    /// This prevents picking up browsers, office apps, dev tools, etc.
    /// </summary>
    private async Task ScanProgramFilesSelectiveAsync(List<Game> allGames, HashSet<string> scannedPaths)
    {
        var programDirs = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
        };

        foreach (var progDir in programDirs)
        {
            if (!Directory.Exists(progDir)) continue;

            try
            {
                foreach (var subDir in Directory.GetDirectories(progDir))
                {
                    var folderName = Path.GetFileName(subDir);

                    // Skip known non-game folders
                    if (IgnoredProgramFolders.Contains(folderName))
                        continue;

                    // Skip already scanned
                    if (!scannedPaths.Add(subDir))
                        continue;

                    // Only consider this folder if it looks like it could be a game
                    if (LooksLikeGameFolder(subDir))
                    {
                        var games = await ScanFolderAsync(subDir, isPlatformFolder: false);
                        allGames.AddRange(games);
                    }
                }
            }
            catch { }
        }
    }

    // ───────────────────────── VALIDATION / HEURISTICS ─────────────────────────

    /// <summary>
    /// Checks if an exe file is a valid game candidate.
    /// </summary>
    private static bool IsValidGameExe(string exePath)
    {
        var fileName = Path.GetFileNameWithoutExtension(exePath);

        // Exact match against known non-game exes
        if (IgnoredExeNames.Contains(fileName))
            return false;

        // Keyword match
        if (IgnoredExeKeywords.Any(kw => fileName.Contains(kw, StringComparison.OrdinalIgnoreCase)))
            return false;

        return true;
    }

    /// <summary>
    /// Heuristic: does a Program Files subfolder look like it might contain a game?
    /// Checks for common game indicators like game engines, large executables, etc.
    /// </summary>
    private static bool LooksLikeGameFolder(string folderPath)
    {
        try
        {
            // Check if there are any large .exe files (> 5 MB) — games usually have them
            var hasLargeExe = Directory.EnumerateFiles(folderPath, "*.exe", new EnumerationOptions
            {
                RecurseSubdirectories = true,
                IgnoreInaccessible = true,
                MaxRecursionDepth = 3
            }).Any(f =>
            {
                try { return new FileInfo(f).Length > 5_000_000 && IsValidGameExe(f); }
                catch { return false; }
            });

            if (!hasLargeExe) return false;

            // Check for common game engine files/folders
            var gameIndicators = new[]
            {
                "*.pak", "*.wad", "*.bsp", "*.vpk", "*.upk", "*.u",
                "*.unity3d", "*.assets", "*.bank", "*.fsb",
                "steam_api.dll", "steam_api64.dll",
                "UnityPlayer.dll", "UnityCrashHandler64.exe",
                "GameAssembly.dll",
                "UE4-*.dll", "Engine.ini",
                "d3d11.dll", "d3d12.dll", "dxgi.dll",
                "gameinfo.txt", "game.cfg",
            };

            foreach (var indicator in gameIndicators)
            {
                try
                {
                    if (Directory.EnumerateFiles(folderPath, indicator, new EnumerationOptions
                    {
                        RecurseSubdirectories = true,
                        IgnoreInaccessible = true,
                        MaxRecursionDepth = 3
                    }).Any())
                    {
                        return true;
                    }
                }
                catch { }
            }

            // Check for game engine directories
            var engineDirs = new[] { "Engine", "Content", "Data", "Assets", "Managed" };
            foreach (var dir in engineDirs)
            {
                if (Directory.Exists(Path.Combine(folderPath, dir)))
                    return true;
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Checks if the folder name sounds like a non-game application.
    /// </summary>
    private static bool LooksLikeNonGameByName(string folderName)
    {
        var nonGameKeywords = new[]
        {
            "driver", "runtime", "framework", "sdk", "tools", "utility",
            "service", "agent", "daemon", "manager", "monitor",
            "antivirus", "security", "firewall", "vpn",
            "office", "productivity", "backup",
        };

        return nonGameKeywords.Any(kw =>
            folderName.Contains(kw, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Creates a Game object from a valid game executable and enriches with IGDB.
    /// </summary>
    private async Task<Game?> CreateGameFromExeAsync(string exePath)
    {
        var versionInfo = FileVersionInfo.GetVersionInfo(exePath);

        string gameName = !string.IsNullOrWhiteSpace(versionInfo.ProductName)
            ? versionInfo.ProductName
            : Path.GetFileNameWithoutExtension(exePath);

        gameName = CleanGameName(gameName);

        // Final check: reject obviously non-game product names
        if (IsNonGameProductName(gameName))
            return null;

        var game = new Game
        {
            Name = gameName,
            Description = versionInfo.FileDescription ?? "No description available.",
            Command = exePath,
            ProcessName = Path.GetFileNameWithoutExtension(exePath),
            Type = GameType.Win32
        };

        // Attempt IGDB Retrieval first
        var igdbGame = await _igdbService.SearchGameAsync(game.Name);
        if (igdbGame != null)
        {
            game.Name = igdbGame.Name;
            if (!string.IsNullOrWhiteSpace(igdbGame.Summary))
                game.Description = igdbGame.Summary;

            if (igdbGame.Cover != null && !string.IsNullOrWhiteSpace(igdbGame.Cover.Url))
            {
                var downloadedCoverPath = await _igdbService.DownloadCoverImageAsync(game.Id, igdbGame.Cover.Url);
                if (downloadedCoverPath != null)
                {
                    game.CoverFilePath = downloadedCoverPath;
                }
            }
        }

        // Fallback to local icon extraction if no cover was provided by IGDB
        if (string.IsNullOrEmpty(game.CoverFilePath))
        {
            string coverPath = CoverImageHelper.ExtractAndSaveCover(exePath, game.Id);
            if (!string.IsNullOrEmpty(coverPath))
            {
                game.CoverFilePath = coverPath;
            }
        }

        return game;
    }

    /// <summary>
    /// Checks if the resolved product name is obviously not a game.
    /// </summary>
    private static bool IsNonGameProductName(string name)
    {
        var lower = name.ToLowerInvariant();

        var nonGameNames = new[]
        {
            "microsoft", "windows", "visual studio", "visual c++",
            "net framework", ".net", "dotnet",
            "nvidia", "amd", "intel", "realtek",
            "chrome", "firefox", "edge", "opera", "brave",
            "discord", "slack", "teams", "zoom", "skype",
            "adobe", "acrobat", "photoshop", "premiere",
            "office", "word", "excel", "powerpoint", "outlook",
            "antivirus", "security", "defender", "malware",
            "driver", "runtime", "redistributable",
            "uninstall", "setup", "installer",
            "obs studio", "streamlabs",
            "7-zip", "winrar", "peazip",
        };

        return nonGameNames.Any(ng => lower.Contains(ng));
    }

    // ───────────────────────── HELPERS ─────────────────────────

    private static string GetGameRootFolder(string filePath, string rootPath)
    {
        var relativePath = Path.GetRelativePath(rootPath, filePath);
        var parts = relativePath.Split(Path.DirectorySeparatorChar);
        return parts.Length > 1 ? parts[0] : Path.GetDirectoryName(filePath) ?? filePath;
    }

    private static bool IsInIgnoredDirectory(string path)
    {
        var parts = path.Split(Path.DirectorySeparatorChar);
        return parts.Any(p => IgnoredDirectories.Contains(p));
    }

    private static long GetFileSize(string path)
    {
        try { return new FileInfo(path).Length; }
        catch { return 0L; }
    }

    private static string CleanGameName(string name)
    {
        name = name.Replace("™", "").Replace("®", "").Replace("(TM)", "").Replace("(R)", "").Trim();
        name = name.TrimEnd('.', ' ');
        return name;
    }

    #region Platform Detection

    private static List<string> GetSteamLibraryPaths()
    {
        var paths = new List<string>();

        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            var steamPath = key?.GetValue("SteamPath") as string;

            if (!string.IsNullOrEmpty(steamPath))
            {
                var defaultLib = Path.Combine(steamPath, "steamapps", "common");
                if (Directory.Exists(defaultLib))
                    paths.Add(defaultLib);

                var vdfPath = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
                if (File.Exists(vdfPath))
                {
                    paths.AddRange(ParseSteamLibraryFolders(File.ReadAllText(vdfPath)));
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error reading Steam paths: {ex.Message}");
        }

        return paths;
    }

    private static List<string> ParseSteamLibraryFolders(string vdfContent)
    {
        var paths = new List<string>();

        foreach (var line in vdfContent.Split('\n'))
        {
            var trimmed = line.Trim();
            if (trimmed.StartsWith("\"path\"", StringComparison.OrdinalIgnoreCase))
            {
                var parts = trimmed.Split('"');
                if (parts.Length >= 4)
                {
                    var libPath = parts[3].Replace("\\\\", "\\");
                    var commonPath = Path.Combine(libPath, "steamapps", "common");
                    if (Directory.Exists(commonPath))
                        paths.Add(commonPath);
                }
            }
        }

        return paths;
    }

    private static string GetEpicGamesPath()
    {
        try
        {
            var defaultPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Epic Games");
            if (Directory.Exists(defaultPath)) return defaultPath;

            var x86Path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Epic Games");
            if (Directory.Exists(x86Path)) return x86Path;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error finding Epic Games path: {ex.Message}");
        }

        return string.Empty;
    }

    private static List<string> GetGogGamePaths()
    {
        var paths = new List<string>();

        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\GOG.com\Games");
            if (key is not null)
            {
                foreach (var subKeyName in key.GetSubKeyNames())
                {
                    using var gameKey = key.OpenSubKey(subKeyName);
                    var path = gameKey?.GetValue("path") as string;
                    if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
                        paths.Add(path);
                }
            }

            var defaultGog = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                "GOG Galaxy", "Games");
            if (Directory.Exists(defaultGog))
                paths.Add(defaultGog);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error finding GOG paths: {ex.Message}");
        }

        return paths;
    }

    #endregion
}

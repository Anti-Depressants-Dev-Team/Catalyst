Catalyst Software Requirements Specification (SRS)

Version: 3.0 (.NET 10 Edition)

Architecture: MVVM (Model-View-ViewModel)

Framework: C# 14 / .NET 10 (WPF)

1. Introduction

1.1 Purpose

Gavilya is a unified, user-centric PC game launcher designed to consolidate fragmented digital libraries (Steam, Windows Store/UWP, Win32 apps) into a single, cohesive, and aesthetically pleasing hub.

1.2 Tech Stack & .NET 10 Integration

Gavilya leverages the .NET 10 framework for Windows Presentation Foundation (WPF). By utilizing .NET 10, Gavilya benefits from:

Enhanced WPF Rendering: Native improvements to visual tree parsing and reduced memory allocation during layout passes.

C# 14 Language Features: Utilizing primary constructors, collection expressions, and enhanced pattern matching for cleaner, more maintainable ViewModel logic.

Optimized Startup: Taking advantage of .NET 10's AOT (Ahead-of-Time) compilation enhancements and improved JIT caching to reduce "cold start" times.

2. System Architecture

Gavilya strictly adheres to the MVVM (Model-View-ViewModel) architectural pattern, ensuring a clean separation of concerns:

Models: Define the core data structures (Game, Profile, Tag, UwpApp, Settings).

ViewModels: Handle the presentation logic and state management (GameListViewModel, SettingsPageViewModel, GameCardViewModel).

Views: XAML-based UI components (MainWindow.xaml, GameCardComponent.xaml, SettingsPageView.xaml).

Services/Helpers: Singleton classes and static helpers for background tasks (GameScannerService, GameLauncherHelper, UwpHelper).

The solution is divided into three primary projects:

Gavilya: The main WPF application.

Gavilya.Fps: A lightweight, standalone overlay/counter process for frames-per-second tracking.

Xalyus Updater: An integrated auto-updater for seamless deployment of new versions.

3. Functional Requirements

3.1 Game Management & Discovery

FR 3.1.1 - Multi-Format Support: The system must support the addition and management of Steam (steam://rungameid/...), Win32 executables (.exe), and UWP (Universal Windows Platform) applications (explorer.exe shell:appsFolder\...).

FR 3.1.2 - Automated Scanning (GameScannerService): The application must recursively scan user-specified directories for .exe files, extracting the FileVersionInfo.ProductName to automatically populate the game's title.

FR 3.1.3 - Tagging System: Users must be able to create, assign, and filter games via custom tags (e.g., "Multiplayer", "RPG").

FR 3.1.4 - Favorite & Hidden States: Games can be toggled as IsFavorite (pinned to the top) or IsHidden (removed from default views).

3.2 Launch Orchestration (GameLauncherHelper)

FR 3.2.1 - Steam Validation: Before launching a Steam game, Gavilya must query the Windows Registry (SOFTWARE\Valve\Steam\Apps\{ID}) to verify the Installed state, preventing dead launches.

FR 3.2.2 - Elevated Execution: Win32 games must have an option to LaunchAsAdmin(), executing the .exe with elevated system privileges.

FR 3.2.3 - Hardware Automation: If a DefaultMonitor is assigned to a game, Gavilya must use DesktopMonitorHelper to switch the primary Windows display upon launch and revert it upon closure.

3.3 Telemetry & Tracking

FR 3.3.1 - Session Tracking: A background DispatcherTimer (1-second interval) must monitor the active process name.

FR 3.3.2 - Playtime Calculation: Upon process termination, the system must calculate the elapsed time in Unix seconds and update the game's TotalTimePlayed and LastTimePlayed attributes.

FR 3.3.3 - Statistics Generation: The system must aggregate total playtime across the library and highlight "Top Games" via the StatGameComponent.

3.4 Metadata Integration (RAWG.io)

FR 3.4.1 - API Integration: The RawgClient must interface with the RAWG.io REST API.

FR 3.4.2 - Automated Fetching: Gavilya must retrieve game descriptions, release dates, genres, and high-resolution cover art based on the game's title.

3.5 Personalization & Profiles

FR 3.5.1 - Profile Management: Users can create distinct local profiles (e.g., "Work", "Kids"), each maintaining an isolated GameList and customized Settings.

FR 3.5.2 - Theming: The application must support dynamic XAML theme switching (e.g., Themes/Dark.xaml), updating the ResourceDictionary at runtime without requiring a restart.

4. Data Models (Core Entities)

4.1 Game.cs

The central entity representing a playable title.

Id (string/GUID): Unique identifier.

Name, Description, CoverFilePath (string): Metadata.

TotalTimePlayed, LastTimePlayed (int): Telemetry (Unix time).

Command, ProcessName (string): Execution paths and process tracking keys.

GameType (Enum): Win32, Steam, or UWP.

DefaultMonitor (Monitor): Hardware affinity.

4.2 Profile.cs & ProfileData.cs

Handles user segmentation.

ProfileUid (string): Unique profile ID.

Name, PictureFilePath (string): Profile presentation.

SaveOptionsViewModel: Serializes the profile's specific UI preferences and directory paths.

5. Non-Functional Requirements

NFR 5.1 - Performance: With .NET 10 and UI Virtualization enabled on the GameListComponent, the application must load libraries of up to 5,000 games in under 1.5 seconds.

NFR 5.2 - Asynchronous I/O: All image loading (CoverImageHelper) and RAWG API calls must execute on background threads to prevent UI blocking.

NFR 5.3 - Portability: Profile data and settings must be serialized to local JSON files (%AppData%), allowing easy backup and migration (GameMigrationService).
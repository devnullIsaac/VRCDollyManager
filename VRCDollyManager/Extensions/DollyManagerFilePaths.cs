using System.Text.RegularExpressions;

namespace VRCDollyManager.Extensions;

/// <summary>
/// Provides utility methods for managing VRChat and DollyManager file system paths,
/// creating folders, and migrating the DollyManager database.
/// </summary>
public static class DollyManagerFilePaths
{
    /// <summary>VRChat's Steam AppID, used to locate the Proton compatibility prefix on Linux.</summary>
    private const string VrChatSteamAppId = "438100";

    /// <summary>
    /// Gets the path to the VRChat documents folder. On Linux, VRChat runs through Steam
    /// Play (Proton), so its "Documents" folder lives inside the compatibility prefix:
    /// <c>~/.steam/steam/steamapps/compatdata/438100/pfx/drive_c/users/steamuser/Documents/VRChat</c>.
    /// That path is reached through symbolic links on most setups (<c>~/.steam/steam</c> links to
    /// the real Steam root, and a prefix's <c>Documents</c> can link to the host Documents), so
    /// links are resolved and the first candidate that really exists is used.
    /// </summary>
    /// <returns>The full path to the VRChat documents folder.</returns>
    public static string GetVRChatFolder()
    {
        var documentsFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "VRChat");

        if (!OperatingSystem.IsLinux())
            return documentsFolder;

        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var candidates = new List<string>();

        void AddPrefixCandidate(string steamRoot) => candidates.Add(
            Path.Combine(steamRoot, "steamapps", "compatdata", VrChatSteamAppId,
                "pfx", "drive_c", "users", "steamuser", "Documents", "VRChat"));

        // Canonical location first, then every other Steam library (VRChat can be
        // installed on an additional library), then the plain Documents folder.
        AddPrefixCandidate(Path.Combine(profile, ".steam", "steam"));
        foreach (var library in GetSteamLibraryPaths())
            AddPrefixCandidate(library);
        candidates.Add(documentsFolder);

        foreach (var candidate in candidates)
        {
            var resolved = ResolveExistingDirectory(candidate);
            if (resolved is not null)
                return resolved;
        }

        // Nothing exists yet (fresh install): use the canonical path, created on first use.
        return ResolveSymlinks(candidates[0]);
    }

    /// <summary>
    /// Resolves symbolic links in <paramref name="path"/>: the deepest existing ancestor is
    /// fully resolved and the remaining components are re-appended, so paths that do not exist
    /// yet still land in the real location. Returns the literal path when nothing can resolve.
    /// </summary>
    private static string ResolveSymlinks(string path)
    {
        var full = Path.GetFullPath(path);

        var existing = full;
        while (!Directory.Exists(existing) && !File.Exists(existing))
        {
            var parent = Path.GetDirectoryName(existing);
            if (string.IsNullOrEmpty(parent) || parent == existing)
                return full;
            existing = parent;
        }

        var remainder = Path.GetRelativePath(existing, full);
        try
        {
            var target = new DirectoryInfo(existing).ResolveLinkTarget(returnFinalTarget: true);
            if (target is not null)
                return remainder == "." ? target.FullName : Path.Combine(target.FullName, remainder);
        }
        catch
        {
            // Broken or cyclic link chain: keep the literal path.
        }

        return full;
    }

    /// <summary>
    /// Returns <paramref name="path"/> with symbolic links resolved, if it exists as a directory.
    /// </summary>
    private static string? ResolveExistingDirectory(string path)
    {
        if (!Directory.Exists(path))
            return null;

        var resolved = ResolveSymlinks(path);
        return Directory.Exists(resolved) ? resolved : path;
    }

    /// <summary>
    /// Enumerates Steam library folder paths, read from libraryfolders.vdf in every
    /// well-known Steam root, with the roots themselves as fallbacks.
    /// </summary>
    private static IEnumerable<string> GetSteamLibraryPaths()
    {
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var roots = new[]
        {
            Path.Combine(profile, ".steam", "steam"),
            // Literal XDG data home: inside sandboxes (e.g. Flatpak) the LocalApplicationData
            // special folder is redirected to the app dir, and only explicitly-bound
            // subpaths of the real home (like the Steam compatdata) are visible.
            Path.Combine(profile, ".local", "share", "Steam"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Steam"),
            Path.Combine(profile, ".steam", "root"),
            Path.Combine(profile, "Steam"),
            Path.Combine(profile, "Games", "Steam"),
            // Steam packaged as a Flatpak keeps its libraries under its per-app home.
            Path.Combine(profile, ".var", "app", "com.valvesoftware.Steam", "config", ".local", "share", "Steam"),
            Path.Combine(profile, ".var", "app", "com.valvesoftware.Steam", "data", "Steam")
        };

        var seen = new HashSet<string>();

        foreach (var root in roots)
        {
            var vdfPath = Path.Combine(root, "config", "libraryfolders.vdf");
            if (File.Exists(vdfPath))
            {
                foreach (var match in Regex.Matches(File.ReadAllText(vdfPath), "\"path\"\\s*\"([^\"]+)\"").Cast<Match>())
                {
                    var path = match.Groups[1].Value;
                    if (Directory.Exists(path) && seen.Add(ResolveSymlinks(path)))
                        yield return path;
                }
            }

            if (Directory.Exists(root) && seen.Add(ResolveSymlinks(root)))
                yield return root;
        }
    }

    /// <summary>
    /// Gets the path to the DollyManager folder located inside the VRChat documents folder.
    /// </summary>
    /// <returns>The full path to the DollyManager folder.</returns>
    public static string GetDollyManagerFolder() =>
        Path.Combine(GetVRChatFolder(), "DollyManager");

    /// <summary>
    /// Gets the path to the database file in its proper location inside the DollyManager folder.
    /// </summary>
    /// <returns>The full path to the DollyManager database file.</returns>
    public static string GetDatabaseFilePath() =>
        Path.Combine(GetDollyManagerFolder(), "vdm_database.sqlite");

    /// <summary>
    /// Gets the path to the old database file in the legacy VRChat folder location.
    /// </summary>
    /// <returns>The full path to the old database file.</returns>
    public static string GetOldDatabaseFilePath() =>
        Path.Combine(GetVRChatFolder(), "vdm_database.sqlite");

    /// <summary>
    /// Gets the path to the CameraPaths folder inside the VRChat documents folder.
    /// </summary>
    public static string GetCameraPathsFolder() =>
        Path.Combine(GetVRChatFolder(), "CameraPaths");
    
    
    public static string GetVDMConfigPath() =>
        Path.Combine(GetDollyManagerFolder(), "vdm_config.json");

    /// <summary>
    /// Creates a folder at the specified path if it does not already exist.
    /// </summary>
    /// <param name="path">The path of the folder to create.</param>
    /// <returns>The created folder path (or the existing path if already present).</returns>
    public static string CreateFolder(string path)
    {
        if (!Directory.Exists(path))
        {
            Directory.CreateDirectory(path);
        }
        return path;
    }

    /// <summary>
    /// Attempts to create a folder at the specified path if it does not already exist.
    /// </summary>
    /// <param name="path">The path of the folder to create.</param>
    /// <param name="createdPath">The resulting folder path, regardless of success or failure.</param>
    /// <returns>
    /// <c>true</c> if the folder was created successfully or already exists;
    /// <c>false</c> if an exception occurred while attempting to create the folder.
    /// </returns>
    public static bool TryCreateFolder(string path, out string createdPath)
    {
        createdPath = path;
        try
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Attempts to migrate the DollyManager database from the old VRChat root folder
    /// into the DollyManager subfolder.
    /// </summary>
    /// <remarks>
    /// - If no old database exists, the method returns <c>true</c>.  
    /// - If the database is already in the new location, the method returns <c>true</c>.  
    /// - If migration fails (folder creation or file move errors), the method returns <c>false</c>.  
    /// </remarks>
    /// <returns><c>true</c> if the migration succeeded or was not needed; <c>false</c> otherwise.</returns>
    public static bool TryMigrateOldDatabase()
    {
        var oldDbPath = GetOldDatabaseFilePath();
        var newDbPath = GetDatabaseFilePath();

        // If there's no old DB, nothing to migrate → return true
        if (!File.Exists(oldDbPath))
            return true;

        // If the new DB already exists, treat it as "already migrated" → return true
        if (File.Exists(newDbPath))
            return true;

        // Ensure DollyManager folder exists
        if (!TryCreateFolder(GetDollyManagerFolder(), out var createdFolder))
            return false;

        try
        {
            File.Move(oldDbPath, newDbPath);
            return true;
        }
        catch
        {
            return false;
        }
    }
}

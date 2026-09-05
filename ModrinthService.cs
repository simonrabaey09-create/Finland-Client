
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace Finland_Client
{
    internal class ModrinthService
    {
        // ============================================
        // SETTINGS
        // ============================================

        private const string ModrinthApi =
            "https://api.modrinth.com/v2";

        private const string MinecraftVersion =
            "1.21.11";

        private const string Loader =
            "fabric";

        private readonly HttpClient _httpClient;

        // ============================================
        // CONSTRUCTOR
        // ============================================

        public ModrinthService(HttpClient httpClient)
        {
            _httpClient =
                httpClient ??
                throw new ArgumentNullException(
                    nameof(httpClient));

            // Modrinth recommends identifying API clients.
            if (!_httpClient.DefaultRequestHeaders.Contains("User-Agent"))
            {
                _httpClient.DefaultRequestHeaders.TryAddWithoutValidation(
                    "User-Agent",
                    "Finland-Client/1.0");
            }
        }

        // ============================================
        // SEARCH MODS
        // ============================================

        public async Task<List<ModrinthSearchResult>>
            SearchModsAsync(
                string query,
                string minecraftVersion = MinecraftVersion)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return new List<ModrinthSearchResult>();
            }

            string facets =
                "[[\"project_type:mod\"],[\"categories:"
                + Loader
                + "\"],[\"versions:"
                + minecraftVersion
                + "\"]]";

            string url =
                ModrinthApi
                + "/search?query="
                + Uri.EscapeDataString(query)
                + "&facets="
                + Uri.EscapeDataString(facets)
                + "&limit=50";

            string json =
                await _httpClient.GetStringAsync(url);

            using JsonDocument document =
                JsonDocument.Parse(json);

            JsonElement root =
                document.RootElement;

            List<ModrinthSearchResult> results =
                new List<ModrinthSearchResult>();

            if (!root.TryGetProperty(
                    "hits",
                    out JsonElement hits) ||
                hits.ValueKind != JsonValueKind.Array)
            {
                return results;
            }

            foreach (JsonElement hit
                in hits.EnumerateArray())
            {
                ModrinthSearchResult result =
                    new ModrinthSearchResult
                    {
                        ProjectId =
                            GetString(
                                hit,
                                "project_id"),

                        Slug =
                            GetString(
                                hit,
                                "slug"),

                        Title =
                            GetString(
                                hit,
                                "title"),

                        Description =
                            GetString(
                                hit,
                                "description"),

                        Author =
                            GetString(
                                hit,
                                "author"),

                        IconUrl =
                            GetString(
                                hit,
                                "icon_url"),

                        Downloads =
                            GetLong(
                                hit,
                                "downloads"),

                        Follows =
                            GetLong(
                                hit,
                                "follows"),

                        DateModified =
                            GetString(
                                hit,
                                "date_modified"),

                        LatestVersion =
                            GetString(
                                hit,
                                "latest_version")
                    };

                results.Add(result);
            }

            return results;
        }

        // ============================================
        // GET PROJECT
        // ============================================

        public async Task<ModrinthProject?>
            GetProjectAsync(
                string projectIdOrSlug)
        {
            if (string.IsNullOrWhiteSpace(
                    projectIdOrSlug))
            {
                return null;
            }

            string url =
                ModrinthApi
                + "/project/"
                + Uri.EscapeDataString(
                    projectIdOrSlug);

            string json =
                await _httpClient.GetStringAsync(url);

            using JsonDocument document =
                JsonDocument.Parse(json);

            JsonElement root =
                document.RootElement;

            return ParseProject(root);
        }

        // ============================================
        // GET ICON URL
        //
        // This is useful for installed mods.
        // Modrinth's search endpoint already gives
        // icon_url, but installed mods may need the
        // project endpoint to obtain it.
        // ============================================

        public async Task<string>
            GetIconUrlAsync(
                string projectIdOrSlug)
        {
            if (string.IsNullOrWhiteSpace(
                    projectIdOrSlug))
            {
                return "";
            }

            try
            {
                ModrinthProject? project =
                    await GetProjectAsync(
                        projectIdOrSlug);

                return project?.IconUrl ?? "";
            }
            catch
            {
                return "";
            }
        }

        // ============================================
        // GET COMPATIBLE VERSIONS
        // ============================================

        public async Task<List<ModrinthVersion>>
            GetCompatibleVersionsAsync(
                string projectIdOrSlug,
                string minecraftVersion =
                    MinecraftVersion)
        {
            string url =
                ModrinthApi
                + "/project/"
                + Uri.EscapeDataString(
                    projectIdOrSlug)
                + "/version?loaders=[%22"
                + Loader
                + "%22]&game_versions=[%22"
                + Uri.EscapeDataString(
                    minecraftVersion)
                + "%22]&include_changelog=false";

            string json =
                await _httpClient.GetStringAsync(url);

            using JsonDocument document =
                JsonDocument.Parse(json);

            JsonElement root =
                document.RootElement;

            List<ModrinthVersion> versions =
                new List<ModrinthVersion>();

            if (root.ValueKind !=
                JsonValueKind.Array)
            {
                return versions;
            }

            foreach (JsonElement element
                in root.EnumerateArray())
            {
                ModrinthVersion? version =
                    ParseVersion(element);

                if (version != null)
                {
                    versions.Add(version);
                }
            }

            return versions;
        }

        // ============================================
        // GET LATEST COMPATIBLE VERSION
        // ============================================

        public async Task<ModrinthVersion?>
            GetLatestVersionAsync(
                string projectIdOrSlug,
                string minecraftVersion =
                    MinecraftVersion)
        {
            List<ModrinthVersion> versions =
                await GetCompatibleVersionsAsync(
                    projectIdOrSlug,
                    minecraftVersion);

            return versions.FirstOrDefault();
        }

        // ============================================
        // INSTALL MOD
        // ============================================

        public async Task<string>
            InstallModAsync(
                string projectIdOrSlug,
                string modsFolder,
                string minecraftVersion =
                    MinecraftVersion)
        {
            if (string.IsNullOrWhiteSpace(
                    projectIdOrSlug))
            {
                throw new ArgumentException(
                    "A Modrinth project is required.",
                    nameof(projectIdOrSlug));
            }

            if (string.IsNullOrWhiteSpace(
                    modsFolder))
            {
                throw new ArgumentException(
                    "A mods folder is required.",
                    nameof(modsFolder));
            }

            Directory.CreateDirectory(
                modsFolder);

            ModrinthVersion? version =
                await GetLatestVersionAsync(
                    projectIdOrSlug,
                    minecraftVersion);

            if (version == null)
            {
                throw new InvalidOperationException(
                    "No compatible Fabric version was found for "
                    + projectIdOrSlug
                    + " on Minecraft "
                    + minecraftVersion
                    + ".");
            }

            ModrinthFile? file =
                version.GetPrimaryFile();

            if (file == null)
            {
                throw new InvalidOperationException(
                    "No downloadable JAR file was found for "
                    + projectIdOrSlug
                    + ".");
            }

            string outputPath =
                Path.Combine(
                    modsFolder,
                    file.FileName);

            byte[] bytes =
                await _httpClient.GetByteArrayAsync(
                    file.Url);

            await File.WriteAllBytesAsync(
                outputPath,
                bytes);

            return outputPath;
        }

        // ============================================
        // REMOVE MOD
        // ============================================

        public async Task<bool>
            RemoveModAsync(
                string projectIdOrSlug,
                string modsFolder)
        {
            if (!Directory.Exists(
                    modsFolder))
            {
                return false;
            }

            ModrinthProject? project = null;

            try
            {
                project =
                    await GetProjectAsync(
                        projectIdOrSlug);
            }
            catch
            {
                // Continue with local matching.
            }

            string slug =
                project?.Slug
                ?? projectIdOrSlug;

            List<ModrinthVersion> versions =
                new List<ModrinthVersion>();

            try
            {
                versions =
                    await GetCompatibleVersionsAsync(
                        projectIdOrSlug);
            }
            catch
            {
                // Continue using local filename
                // matching below.
            }

            HashSet<string> knownFileNames =
                new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

            foreach (ModrinthVersion version
                in versions)
            {
                foreach (ModrinthFile file
                    in version.Files)
                {
                    knownFileNames.Add(
                        file.FileName);
                }
            }

            bool removed =
                false;

            foreach (string filePath
                in Directory.GetFiles(
                    modsFolder,
                    "*.jar"))
            {
                string fileName =
                    Path.GetFileName(
                        filePath);

                bool matchesKnownFile =
                    knownFileNames.Contains(
                        fileName);

                bool matchesSlug =
                    fileName.Contains(
                        slug,
                        StringComparison.OrdinalIgnoreCase);

                if (!matchesKnownFile &&
                    !matchesSlug)
                {
                    continue;
                }

                try
                {
                    File.Delete(
                        filePath);

                    removed = true;
                }
                catch
                {
                    // Do not stop removing other
                    // matching files.
                }
            }

            return removed;
        }

        // ============================================
        // CHECK INSTALLED MOD FOR UPDATE
        // ============================================

        public async Task<ModUpdateInfo?>
            CheckForUpdateAsync(
                string projectIdOrSlug,
                string installedVersion,
                string minecraftVersion =
                    MinecraftVersion)
        {
            ModrinthVersion? latest =
                await GetLatestVersionAsync(
                    projectIdOrSlug,
                    minecraftVersion);

            if (latest == null)
            {
                return null;
            }

            bool updateAvailable =
                !string.Equals(
                    installedVersion,
                    latest.VersionNumber,
                    StringComparison.OrdinalIgnoreCase);

            return new ModUpdateInfo
            {
                ProjectId =
                    projectIdOrSlug,

                InstalledVersion =
                    installedVersion,

                LatestVersion =
                    latest.VersionNumber,

                LatestVersionId =
                    latest.Id,

                UpdateAvailable =
                    updateAvailable
            };
        }

        // ============================================
        // DOWNLOAD SPECIFIC VERSION
        // ============================================

        public async Task<string>
            InstallVersionAsync(
                string versionId,
                string modsFolder)
        {
            if (string.IsNullOrWhiteSpace(
                    versionId))
            {
                throw new ArgumentException(
                    "A Modrinth version ID is required.",
                    nameof(versionId));
            }

            Directory.CreateDirectory(
                modsFolder);

            string url =
                ModrinthApi
                + "/version/"
                + Uri.EscapeDataString(
                    versionId);

            string json =
                await _httpClient.GetStringAsync(
                    url);

            using JsonDocument document =
                JsonDocument.Parse(json);

            ModrinthVersion? version =
                ParseVersion(
                    document.RootElement);

            if (version == null)
            {
                throw new InvalidOperationException(
                    "The Modrinth version could not be read.");
            }

            ModrinthFile? file =
                version.GetPrimaryFile();

            if (file == null)
            {
                throw new InvalidOperationException(
                    "The Modrinth version has no downloadable file.");
            }

            string outputPath =
                Path.Combine(
                    modsFolder,
                    file.FileName);

            byte[] bytes =
                await _httpClient.GetByteArrayAsync(
                    file.Url);

            await File.WriteAllBytesAsync(
                outputPath,
                bytes);

            return outputPath;
        }

        // ============================================
        // PARSE PROJECT
        // ============================================

        private ModrinthProject
            ParseProject(
                JsonElement root)
        {
            return new ModrinthProject
            {
                Id =
                    GetString(
                        root,
                        "id"),

                Slug =
                    GetString(
                        root,
                        "slug"),

                Title =
                    GetString(
                        root,
                        "title"),

                Description =
                    GetString(
                        root,
                        "description"),

                Body =
                    GetString(
                        root,
                        "body"),

                IconUrl =
                    GetString(
                        root,
                        "icon_url"),

                TeamId =
                    GetString(
                        root,
                        "team"),

                Downloads =
                    GetLong(
                        root,
                        "downloads"),

                Followers =
                    GetLong(
                        root,
                        "followers"),

                DateCreated =
                    GetString(
                        root,
                        "published"),

                DateModified =
                    GetString(
                        root,
                        "updated"),

                ProjectType =
                    GetString(
                        root,
                        "project_type")
            };
        }

        // ============================================
        // PARSE VERSION
        // ============================================

        private ModrinthVersion?
            ParseVersion(
                JsonElement root)
        {
            if (root.ValueKind !=
                JsonValueKind.Object)
            {
                return null;
            }

            ModrinthVersion version =
                new ModrinthVersion
                {
                    Id =
                        GetString(
                            root,
                            "id"),

                    ProjectId =
                        GetString(
                            root,
                            "project_id"),

                    Name =
                        GetString(
                            root,
                            "name"),

                    VersionNumber =
                        GetString(
                            root,
                            "version_number"),

                    Changelog =
                        GetString(
                            root,
                            "changelog"),

                    DatePublished =
                        GetString(
                            root,
                            "date_published"),

                    DateModified =
                        GetString(
                            root,
                            "date_modified"),

                    VersionType =
                        GetString(
                            root,
                            "version_type"),

                    Featured =
                        GetBool(
                            root,
                            "featured")
                };

            // ========================================
            // FILES
            // ========================================

            if (root.TryGetProperty(
                    "files",
                    out JsonElement files) &&
                files.ValueKind ==
                    JsonValueKind.Array)
            {
                foreach (JsonElement fileElement
                    in files.EnumerateArray())
                {
                    ModrinthFile? file =
                        ParseFile(
                            fileElement);

                    if (file != null)
                    {
                        version.Files.Add(
                            file);
                    }
                }
            }

            // ========================================
            // DEPENDENCIES
            // ========================================

            if (root.TryGetProperty(
                    "dependencies",
                    out JsonElement dependencies) &&
                dependencies.ValueKind ==
                    JsonValueKind.Array)
            {
                foreach (JsonElement dependencyElement
                    in dependencies.EnumerateArray())
                {
                    ModrinthDependency? dependency =
                        ParseDependency(
                            dependencyElement);

                    if (dependency != null)
                    {
                        version.Dependencies.Add(
                            dependency);
                    }
                }
            }

            return version;
        }

        // ============================================
        // PARSE FILE
        // ============================================

        private ModrinthFile?
            ParseFile(
                JsonElement root)
        {
            if (root.ValueKind !=
                JsonValueKind.Object)
            {
                return null;
            }

            return new ModrinthFile
            {
                Hash =
                    GetString(
                        root,
                        "hashes",
                        "sha512"),

                FileName =
                    GetString(
                        root,
                        "filename"),

                Url =
                    GetString(
                        root,
                        "url"),

                Size =
                    GetLong(
                        root,
                        "size"),

                Primary =
                    GetBool(
                        root,
                        "primary")
            };
        }

        // ============================================
        // PARSE DEPENDENCY
        // ============================================

        private ModrinthDependency?
            ParseDependency(
                JsonElement root)
        {
            if (root.ValueKind !=
                JsonValueKind.Object)
            {
                return null;
            }

            return new ModrinthDependency
            {
                VersionId =
                    GetString(
                        root,
                        "version_id"),

                ProjectId =
                    GetString(
                        root,
                        "project_id"),

                DependencyType =
                    GetString(
                        root,
                        "dependency_type")
            };
        }

        // ============================================
        // JSON HELPERS
        // ============================================

        private static string
            GetString(
                JsonElement element,
                string property,
                params string[] nestedProperties)
        {
            if (nestedProperties.Length == 0)
            {
                if (element.TryGetProperty(
                        property,
                        out JsonElement value))
                {
                    return value.ValueKind ==
                           JsonValueKind.String
                        ? value.GetString() ?? ""
                        : value.ToString();
                }

                return "";
            }

            if (!element.TryGetProperty(
                    property,
                    out JsonElement nested))
            {
                return "";
            }

            foreach (string nestedProperty
                in nestedProperties)
            {
                if (nested.TryGetProperty(
                        nestedProperty,
                        out JsonElement value))
                {
                    return value.ValueKind ==
                           JsonValueKind.String
                        ? value.GetString() ?? ""
                        : value.ToString();
                }
            }

            return "";
        }

        private static long
            GetLong(
                JsonElement element,
                string property)
        {
            if (!element.TryGetProperty(
                    property,
                    out JsonElement value))
            {
                return 0;
            }

            if (value.ValueKind ==
                JsonValueKind.Number &&
                value.TryGetInt64(
                    out long number))
            {
                return number;
            }

            return 0;
        }

        private static bool
            GetBool(
                JsonElement element,
                string property)
        {
            if (!element.TryGetProperty(
                    property,
                    out JsonElement value))
            {
                return false;
            }

            return value.ValueKind ==
                   JsonValueKind.True;
        }
    }

    // ================================================
    // MODRINTH SEARCH RESULT
    // ================================================

    internal class ModrinthSearchResult
    {
        public string ProjectId { get; set; } = "";

        public string Slug { get; set; } = "";

        public string Title { get; set; } = "";

        public string Description { get; set; } = "";

        public string Author { get; set; } = "";

        public string IconUrl { get; set; } = "";

        public long Downloads { get; set; }

        public long Follows { get; set; }

        public string DateModified { get; set; } = "";

        public string LatestVersion { get; set; } = "";
    }

    // ================================================
    // MODRINTH PROJECT
    // ================================================

    internal class ModrinthProject
    {
        public string Id { get; set; } = "";

        public string Slug { get; set; } = "";

        public string Title { get; set; } = "";

        public string Description { get; set; } = "";

        public string Body { get; set; } = "";

        public string IconUrl { get; set; } = "";

        public string TeamId { get; set; } = "";

        public long Downloads { get; set; }

        public long Followers { get; set; }

        public string DateCreated { get; set; } = "";

        public string DateModified { get; set; } = "";

        public string ProjectType { get; set; } = "";
    }

    // ================================================
    // MODRINTH VERSION
    // ================================================

    internal class ModrinthVersion
    {
        public string Id { get; set; } = "";

        public string ProjectId { get; set; } = "";

        public string Name { get; set; } = "";

        public string VersionNumber { get; set; } = "";

        public string Changelog { get; set; } = "";

        public string DatePublished { get; set; } = "";

        public string DateModified { get; set; } = "";

        public string VersionType { get; set; } = "";

        public bool Featured { get; set; }

        public List<ModrinthFile> Files { get; set; } =
            new List<ModrinthFile>();

        public List<ModrinthDependency> Dependencies { get; set; } =
            new List<ModrinthDependency>();

        public ModrinthFile? GetPrimaryFile()
        {
            ModrinthFile? primary =
                Files.FirstOrDefault(
                    file => file.Primary);

            return primary ??
                   Files.FirstOrDefault();
        }
    }

    // ================================================
    // MODRINTH FILE
    // ================================================

    internal class ModrinthFile
    {
        public string Hash { get; set; } = "";

        public string FileName { get; set; } = "";

        public string Url { get; set; } = "";

        public long Size { get; set; }

        public bool Primary { get; set; }
    }

    // ================================================
    // MODRINTH DEPENDENCY
    // ================================================

    internal class ModrinthDependency
    {
        public string VersionId { get; set; } = "";

        public string ProjectId { get; set; } = "";

        public string DependencyType { get; set; } = "";
    }

    // ================================================
    // MOD UPDATE INFO
    // ================================================

    internal class ModUpdateInfo
    {
        public string ProjectId { get; set; } = "";

        public string InstalledVersion { get; set; } = "";

        public string LatestVersion { get; set; } = "";

        public string LatestVersionId { get; set; } = "";

        public bool UpdateAvailable { get; set; }
    }
}

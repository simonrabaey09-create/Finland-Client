using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows;

namespace Finland_Client
{
    public sealed class UpdateService
    {
        private const string GitHubApiUrl =
        "https://api.github.com/repos/simonrabaey09-create/Finland-Client-Releases/releases/latest";


    // This MUST exactly match the uploaded GitHub release asset.
    private const string ReleaseAssetName =
        "Finland.Client.exe";

        private readonly HttpClient _httpClient;

        public UpdateService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        // ============================================
        // CHECK FOR UPDATE
        // ============================================

        public async Task<UpdateInfo?> CheckForUpdateAsync()
        {
            try
            {
                Version currentVersion =
                    GetCurrentVersion();

                Debug.WriteLine(
                    "============================================");

                Debug.WriteLine(
                    "FINLAND CLIENT UPDATER");

                Debug.WriteLine(
                    "CURRENT VERSION: "
                    + currentVersion);

                Debug.WriteLine(
                    "GITHUB API:");

                Debug.WriteLine(
                    GitHubApiUrl);

                using HttpRequestMessage request =
                    new HttpRequestMessage(
                        HttpMethod.Get,
                        GitHubApiUrl);

                request.Headers.Accept.ParseAdd(
                    "application/vnd.github+json");

                request.Headers.UserAgent.ParseAdd(
                    "FinlandClient/1.0");

                using HttpResponseMessage response =
                    await _httpClient.SendAsync(request);

                Debug.WriteLine(
                    "GITHUB HTTP STATUS: "
                    + (int)response.StatusCode
                    + " "
                    + response.StatusCode);

                response.EnsureSuccessStatusCode();

                string json =
                    await response.Content.ReadAsStringAsync();

                if (string.IsNullOrWhiteSpace(json))
                {
                    Debug.WriteLine(
                        "GITHUB RESPONSE WAS EMPTY.");

                    return null;
                }

                GitHubRelease? release =
                    JsonSerializer.Deserialize<GitHubRelease>(
                        json,
                        new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                if (release == null)
                {
                    Debug.WriteLine(
                        "GITHUB RELEASE DESERIALIZATION FAILED.");

                    return null;
                }

                Debug.WriteLine(
                    "GITHUB RELEASE TAG: "
                    + (release.TagName ?? "(null)"));

                

                Debug.WriteLine(
                    "GITHUB RELEASE NAME: "
                    + (release.Name ?? "(null)"));

                Debug.WriteLine(
                    "GITHUB RELEASE DRAFT: "
                    + release.Draft);

                Debug.WriteLine(
                    "GITHUB RELEASE PRERELEASE: "
                    + release.Prerelease);

                Debug.WriteLine(
                    "GITHUB ASSET COUNT: "
                    + (release.Assets?.Count ?? 0));

                if (release.Draft)
                {
                    Debug.WriteLine(
                        "RELEASE IS A DRAFT.");

                    return null;
                }

                if (release.Prerelease)
                {
                    Debug.WriteLine(
                        "RELEASE IS A PRERELEASE.");

                    return null;
                }

                if (string.IsNullOrWhiteSpace(
                    release.TagName))
                {
                    Debug.WriteLine(
                        "RELEASE TAG IS EMPTY.");

                    return null;
                }

                Version? latestVersion =
                    ParseVersion(
                        release.TagName);

                if (latestVersion == null)
                {
                    Debug.WriteLine(
                        "COULD NOT PARSE GITHUB VERSION: "
                        + release.TagName);

                    return null;
                }

                Debug.WriteLine(
                    "PARSED GITHUB VERSION: "
                    + latestVersion);

                Debug.WriteLine(
                    "VERSION COMPARISON: "
                    + currentVersion
                    + " -> "
                    + latestVersion);

                if (latestVersion <= currentVersion)
                {
                    Debug.WriteLine(
                        "NO NEWER VERSION FOUND.");

                    return null;
                }

                Debug.WriteLine(
                    "NEWER VERSION FOUND!");

                if (release.Assets == null ||
                    release.Assets.Count == 0)
                {
                    Debug.WriteLine(
                        "RELEASE HAS NO ASSETS.");

                    return null;
                }

                foreach (GitHubAsset asset
                    in release.Assets)
                {
                    Debug.WriteLine(
                        "GITHUB ASSET: "
                        + (asset.Name ?? "(null)"));
                }

                GitHubAsset? matchingAsset =
                    release.Assets.FirstOrDefault(
                        asset =>
                            string.Equals(
                                asset.Name,
                                ReleaseAssetName,
                                StringComparison.OrdinalIgnoreCase));

                if (matchingAsset == null)
                {
                    Debug.WriteLine(
                        "REQUIRED RELEASE ASSET NOT FOUND.");

                    Debug.WriteLine(
                        "EXPECTED ASSET: "
                        + ReleaseAssetName);

                    return null;
                }

                if (string.IsNullOrWhiteSpace(
                    matchingAsset.BrowserDownloadUrl))
                {
                    Debug.WriteLine(
                        "RELEASE ASSET HAS NO DOWNLOAD URL.");

                    return null;
                }

                Debug.WriteLine(
                    "UPDATE DOWNLOAD URL:");

                Debug.WriteLine(
                    matchingAsset.BrowserDownloadUrl);

                return new UpdateInfo
                {
                    CurrentVersion =
                        currentVersion,

                    LatestVersion =
                        latestVersion,

                    DownloadUrl =
                        matchingAsset.BrowserDownloadUrl,

                    ReleasePageUrl =
                        release.HtmlUrl ?? "",

                    ReleaseName =
                        release.Name
                        ?? release.TagName
                };
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "============================================");

                Debug.WriteLine(
                    "FINLAND CLIENT UPDATE CHECK FAILED");

                Debug.WriteLine(
                    ex.ToString());

                return null;
            }
        }

        // ============================================
        // DOWNLOAD + INSTALL UPDATE
        // ============================================

        public async Task<bool> DownloadAndInstallAsync(
            UpdateInfo update)
        {
            try
            {
                string currentExecutable =
                    Environment.ProcessPath
                    ?? Process.GetCurrentProcess()
                        .MainModule?
                        .FileName
                    ?? "";

                if (string.IsNullOrWhiteSpace(currentExecutable))
                {
                    throw new InvalidOperationException(
                        "Could not determine the current executable path.");
                }

                string currentDirectory =
                    Path.GetDirectoryName(currentExecutable)
                    ?? AppContext.BaseDirectory;

                string tempDirectory =
                    Path.Combine(
                        Path.GetTempPath(),
                        "FinlandClientUpdater");

                Directory.CreateDirectory(tempDirectory);

                string newExecutable =
                    Path.Combine(
                        tempDirectory,
                        "Finland.Client.new.exe");

                string updaterScript =
                    Path.Combine(
                        tempDirectory,
                        "update.cmd");

                Debug.WriteLine(
                    "============================================");

                Debug.WriteLine(
                    "FINLAND CLIENT UPDATE INSTALLER");

                Debug.WriteLine(
                    "CURRENT EXE:");

                Debug.WriteLine(
                    currentExecutable);

                Debug.WriteLine(
                    "NEW EXE:");

                Debug.WriteLine(
                    newExecutable);

                Debug.WriteLine(
                    "DOWNLOAD URL:");

                Debug.WriteLine(
                    update.DownloadUrl);

                // ========================================
                // DOWNLOAD NEW EXE
                // ========================================

                using HttpRequestMessage request =
                    new HttpRequestMessage(
                        HttpMethod.Get,
                        update.DownloadUrl);

                request.Headers.UserAgent.ParseAdd(
                    "FinlandClient/1.0");

                using HttpResponseMessage response =
                    await _httpClient.SendAsync(
                        request,
                        HttpCompletionOption.ResponseHeadersRead);

                response.EnsureSuccessStatusCode();

                await using Stream source =
                    await response.Content.ReadAsStreamAsync();

                await using FileStream destination =
                    new FileStream(
                        newExecutable,
                        FileMode.Create,
                        FileAccess.Write,
                        FileShare.None);

                await source.CopyToAsync(
                    destination);

                await destination.FlushAsync();

                destination.Close();

                // ========================================
                // VERIFY DOWNLOAD
                // ========================================

                if (!File.Exists(newExecutable))
                {
                    Debug.WriteLine(
                        "DOWNLOADED EXE DOES NOT EXIST.");

                    return false;
                }

                FileInfo downloadedFile =
                    new FileInfo(newExecutable);

                if (downloadedFile.Length < 1000000)
                {
                    Debug.WriteLine(
                        "DOWNLOADED EXE IS SUSPICIOUSLY SMALL: "
                        + downloadedFile.Length);

                    return false;
                }

                Debug.WriteLine(
                    "DOWNLOAD SUCCESSFUL.");

                Debug.WriteLine(
                    "DOWNLOADED SIZE: "
                    + downloadedFile.Length);

                // ========================================
                // CREATE UPDATE SCRIPT
                // ========================================

                string currentExecutableQuoted =
                    QuoteForCmd(currentExecutable);

                string newExecutableQuoted =
                    QuoteForCmd(newExecutable);

                string script =
                    "@echo off\r\n"
                    + "setlocal EnableExtensions EnableDelayedExpansion\r\n"
                    + "\r\n"
                    + "echo ========================================\r\n"
                    + "echo FINLAND CLIENT UPDATER\r\n"
                    + "echo ========================================\r\n"
                    + "\r\n"

                    // Give the launcher time to shut down.
                    + "timeout /t 2 /nobreak >NUL\r\n"
                    + "\r\n"

                    // ====================================
                    // WAIT FOR OLD PROCESS TO CLOSE
                    // ====================================

                    + "echo Waiting for Finland Client to close...\r\n"
                    + "\r\n"
                    + ":WAIT_PROCESS\r\n"
                    + "tasklist /FI \"IMAGENAME eq "
                    + Path.GetFileName(currentExecutable)
                    + "\" 2>NUL | find /I \""
                    + Path.GetFileName(currentExecutable)
                    + "\" >NUL\r\n"
                    + "if not errorlevel 1 (\r\n"
                    + "    timeout /t 1 /nobreak >NUL\r\n"
                    + "    goto WAIT_PROCESS\r\n"
                    + ")\r\n"
                    + "\r\n"

                    // ====================================
                    // WAIT A LITTLE LONGER FOR FILE LOCK
                    // ====================================

                    + "echo Finland Client closed.\r\n"
                    + "echo Waiting for file lock to release...\r\n"
                    + "\r\n"
                    + "timeout /t 2 /nobreak >NUL\r\n"
                    + "\r\n"

                    // ====================================
                    // REPLACE EXE
                    // ====================================

                    + "echo Installing update...\r\n"
                    + "\r\n"
                    + "set ATTEMPTS=0\r\n"
                    + "\r\n"

                    + ":COPY_RETRY\r\n"
                    + "set /A ATTEMPTS+=1\r\n"
                    + "\r\n"

                    + "echo Update attempt !ATTEMPTS! of 15...\r\n"
                    + "\r\n"

                    + "copy /Y "
                    + newExecutableQuoted
                    + " "
                    + currentExecutableQuoted
                    + " >NUL 2>NUL\r\n"
                    + "\r\n"

                    + "if not errorlevel 1 goto COPY_SUCCESS\r\n"
                    + "\r\n"

                    + "if !ATTEMPTS! GEQ 15 goto COPY_FAILED\r\n"
                    + "\r\n"

                    + "timeout /t 1 /nobreak >NUL\r\n"
                    + "goto COPY_RETRY\r\n"
                    + "\r\n"

                    // ====================================
                    // COPY SUCCESS
                    // ====================================

                    + ":COPY_SUCCESS\r\n"
                    + "echo ========================================\r\n"
                    + "echo UPDATE INSTALLED SUCCESSFULLY\r\n"
                    + "echo ========================================\r\n"
                    + "\r\n"

                    + "timeout /t 2 /nobreak >NUL\r\n"
                    + "\r\n"

                    // ====================================
                    // START UPDATED CLIENT
                    // ====================================

                    + "echo Starting updated Finland Client...\r\n"
                    + "\r\n"
                    + "start \"\" "
                    + currentExecutableQuoted
                    + "\r\n"
                    + "\r\n"

                    // ====================================
                    // CLEANUP
                    // ====================================

                    + "timeout /t 2 /nobreak >NUL\r\n"
                    + "\r\n"

                    + "del /Q "
                    + newExecutableQuoted
                    + " >NUL 2>NUL\r\n"

                    + "del /Q \"%~f0\" >NUL 2>NUL\r\n"
                    + "exit /b 0\r\n"
                    + "\r\n"

                    // ====================================
                    // COPY FAILED
                    // ====================================

                    + ":COPY_FAILED\r\n"
                    + "echo ========================================\r\n"
                    + "echo UPDATE FAILED\r\n"
                    + "echo ========================================\r\n"
                    + "echo Could not replace the Finland Client executable.\r\n"
                    + "echo.\r\n"
                    + "pause\r\n"
                    + "exit /b 1\r\n";

                await File.WriteAllTextAsync(
                    updaterScript,
                    script);

                Debug.WriteLine(
                    "UPDATE SCRIPT CREATED:");

                Debug.WriteLine(
                    updaterScript);

                // ========================================
                // START UPDATER
                // ========================================

                ProcessStartInfo startInfo =
                    new ProcessStartInfo
                    {
                        FileName = updaterScript,

                        UseShellExecute = true,

                        WorkingDirectory =
                            currentDirectory,

                        WindowStyle =
                            ProcessWindowStyle.Hidden
                    };

                Process? updaterProcess =
                    Process.Start(startInfo);

                if (updaterProcess == null)
                {
                    Debug.WriteLine(
                        "COULD NOT START UPDATE SCRIPT.");

                    return false;
                }

                Debug.WriteLine(
                    "UPDATE SCRIPT STARTED.");

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    "============================================");

                Debug.WriteLine(
                    "FINLAND CLIENT UPDATE INSTALLATION FAILED");

                Debug.WriteLine(
                    ex.ToString());

                return false;
            }
        }

        // ============================================
        // CURRENT VERSION
        // ============================================

        private static Version GetCurrentVersion()
        {
            Assembly? assembly =
                Assembly.GetEntryAssembly();

            if (assembly != null)
            {
                Debug.WriteLine(
                    "UPDATER ASSEMBLY: "
                    + assembly.FullName);

                AssemblyName assemblyName =
                    assembly.GetName();

                Debug.WriteLine(
                    "UPDATER ASSEMBLY VERSION: "
                    + assemblyName.Version);

                if (assemblyName.Version != null)
                {
                    return assemblyName.Version;
                }

                Version? informationalVersion =
                    GetInformationalVersion(
                        assembly);

                if (informationalVersion != null)
                {
                    return informationalVersion;
                }
            }

            return new Version(
                0,
                0,
                0);
        }

        private static Version? GetInformationalVersion(
            Assembly assembly)
        {
            try
            {
                object[] attributes =
                    assembly.GetCustomAttributes(
                        typeof(
                            AssemblyInformationalVersionAttribute),
                        false);

                AssemblyInformationalVersionAttribute?
                    attribute =
                        attributes
                            .OfType<
                                AssemblyInformationalVersionAttribute>()
                            .FirstOrDefault();

                if (attribute == null)
                {
                    return null;
                }

                return ParseVersion(
                    attribute.InformationalVersion);
            }
            catch
            {
                return null;
            }
        }

        // ============================================
        // PARSE VERSION
        // ============================================

        private static Version? ParseVersion(
            string value)
        {
            if (string.IsNullOrWhiteSpace(
                value))
            {
                return null;
            }

            string cleaned =
                value.Trim();

            if (cleaned.StartsWith(
                "v",
                StringComparison.OrdinalIgnoreCase))
            {
                cleaned =
                    cleaned.Substring(1);
            }

            int plusIndex =
                cleaned.IndexOf('+');

            if (plusIndex >= 0)
            {
                cleaned =
                    cleaned.Substring(
                        0,
                        plusIndex);
            }

            int dashIndex =
                cleaned.IndexOf('-');

            if (dashIndex >= 0)
            {
                cleaned =
                    cleaned.Substring(
                        0,
                        dashIndex);
            }

            if (Version.TryParse(
                cleaned,
                out Version? version))
            {
                return version;
            }

            return null;
        }

        // ============================================
        // CMD QUOTING
        // ============================================

        private static string QuoteForCmd(
            string value)
        {
            return "\""
                + value.Replace(
                    "\"",
                    "\"\"")
                + "\"";
        }
    }

    // ============================================
    // UPDATE INFORMATION
    // ============================================

    public sealed class UpdateInfo
    {
        public Version CurrentVersion { get; set; }
            = new Version(0, 0, 0);

        public Version LatestVersion { get; set; }
            = new Version(0, 0, 0);

        public string DownloadUrl { get; set; }
            = "";

        public string ReleasePageUrl { get; set; }
            = "";

        public string ReleaseName { get; set; }
            = "";
    }

    // ============================================
    // GITHUB RELEASE
    // ============================================

    internal sealed class GitHubRelease
    {
        [JsonPropertyName("tag_name")]
        public string? TagName { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("html_url")]
        public string? HtmlUrl { get; set; }

        [JsonPropertyName("draft")]
        public bool Draft { get; set; }

        [JsonPropertyName("prerelease")]
        public bool Prerelease { get; set; }

        [JsonPropertyName("assets")]
        public List<GitHubAsset>? Assets { get; set; }
    }

    // ============================================
    // GITHUB ASSET
    // ============================================

    internal sealed class GitHubAsset
    {
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("browser_download_url")]
        public string? BrowserDownloadUrl { get; set; 
        }
    }
}
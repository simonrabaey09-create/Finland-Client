using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Finland_Client
{
    public class ProfileManager
    {
        private readonly string _profilesFolder;

        public ProfileManager()
        {
            string appFolder =
                AppDomain.CurrentDomain.BaseDirectory;

            _profilesFolder =
                Path.Combine(appFolder, "Profiles");

            Directory.CreateDirectory(_profilesFolder);
        }

        // ============================================
        // GET ALL PROFILES
        // ============================================

        public List<string> GetProfiles()
        {
            return Directory
                .GetDirectories(_profilesFolder)
                .Select(Path.GetFileName)
                .Where(name =>
                    !string.IsNullOrWhiteSpace(name))
                .Cast<string>()
                .OrderBy(name => name)
                .ToList();
        }

        // ============================================
        // CREATE PROFILE
        // ============================================

        public void CreateProfile(string profileName)
        {
            ValidateProfileName(profileName);

            string profileFolder =
                GetProfileFolder(profileName);

            if (Directory.Exists(profileFolder))
            {
                throw new InvalidOperationException(
                    "A profile with this name already exists.");
            }

            Directory.CreateDirectory(profileFolder);

            CreateGameFolders(profileName);
        }

        // ============================================
        // CREATE PROFILE IF MISSING
        // ============================================

        public void CreateProfileIfMissing(string profileName)
        {
            ValidateProfileName(profileName);

            string profileFolder =
                GetProfileFolder(profileName);

            Directory.CreateDirectory(profileFolder);

            CreateGameFolders(profileName);
        }

        // ============================================
        // CREATE GAME FOLDERS
        // ============================================

        private void CreateGameFolders(string profileName)
        {
            string gameFolder =
                GetGameFolder(profileName);

            Directory.CreateDirectory(gameFolder);

            Directory.CreateDirectory(
                Path.Combine(gameFolder, "mods"));

            Directory.CreateDirectory(
                Path.Combine(gameFolder, "config"));

            Directory.CreateDirectory(
                Path.Combine(gameFolder, "resourcepacks"));

            Directory.CreateDirectory(
                Path.Combine(gameFolder, "saves"));

            Directory.CreateDirectory(
                Path.Combine(gameFolder, "shaderpacks"));

            Directory.CreateDirectory(
                Path.Combine(gameFolder, "screenshots"));

            Directory.CreateDirectory(
                Path.Combine(gameFolder, "logs"));
        }

        // ============================================
        // RENAME PROFILE
        // ============================================

        public void RenameProfile(
            string oldName,
            string newName)
        {
            ValidateProfileName(oldName);
            ValidateProfileName(newName);

            string oldFolder =
                GetProfileFolder(oldName);

            string newFolder =
                GetProfileFolder(newName);

            if (!Directory.Exists(oldFolder))
            {
                throw new DirectoryNotFoundException(
                    "The profile does not exist.");
            }

            if (Directory.Exists(newFolder))
            {
                throw new InvalidOperationException(
                    "A profile with this name already exists.");
            }

            Directory.Move(
                oldFolder,
                newFolder);
        }

        // ============================================
        // DELETE PROFILE
        // ============================================

        public void DeleteProfile(string profileName)
        {
            ValidateProfileName(profileName);

            string profileFolder =
                GetProfileFolder(profileName);

            if (!Directory.Exists(profileFolder))
            {
                return;
            }

            Directory.Delete(
                profileFolder,
                true);
        }

        // ============================================
        // GET PROFILE FOLDER
        // ============================================

        public string GetProfileFolder(string profileName)
        {
            ValidateProfileName(profileName);

            return Path.Combine(
                _profilesFolder,
                profileName);
        }

        // ============================================
        // GET GAME FOLDER
        // ============================================

        public string GetGameFolder(string profileName)
        {
            string gameFolder =
                Path.Combine(
                    GetProfileFolder(profileName),
                    "game");

            Directory.CreateDirectory(gameFolder);

            return gameFolder;
        }

        // ============================================
        // GET MODS FOLDER
        // ============================================

        public string GetModsFolder(string profileName)
        {
            string modsFolder =
                Path.Combine(
                    GetGameFolder(profileName),
                    "mods");

            Directory.CreateDirectory(modsFolder);

            return modsFolder;
        }

        // ============================================
        // GET CONFIG FOLDER
        // ============================================

        public string GetConfigFolder(string profileName)
        {
            string configFolder =
                Path.Combine(
                    GetGameFolder(profileName),
                    "config");

            Directory.CreateDirectory(configFolder);

            return configFolder;
        }

        // ============================================
        // GET RESOURCEPACKS FOLDER
        // ============================================

        public string GetResourcePacksFolder(string profileName)
        {
            string resourcePacksFolder =
                Path.Combine(
                    GetGameFolder(profileName),
                    "resourcepacks");

            Directory.CreateDirectory(resourcePacksFolder);

            return resourcePacksFolder;
        }

        // ============================================
        // GET SAVES FOLDER
        // ============================================

        public string GetSavesFolder(string profileName)
        {
            string savesFolder =
                Path.Combine(
                    GetGameFolder(profileName),
                    "saves");

            Directory.CreateDirectory(savesFolder);

            return savesFolder;
        }

        // ============================================
        // GET SHADERPACKS FOLDER
        // ============================================

        public string GetShaderpacksFolder(string profileName)
        {
            string shaderpacksFolder =
                Path.Combine(
                    GetGameFolder(profileName),
                    "shaderpacks");

            Directory.CreateDirectory(shaderpacksFolder);

            return shaderpacksFolder;
        }

        // ============================================
        // GET SCREENSHOTS FOLDER
        // ============================================

        public string GetScreenshotsFolder(string profileName)
        {
            string screenshotsFolder =
                Path.Combine(
                    GetGameFolder(profileName),
                    "screenshots");

            Directory.CreateDirectory(screenshotsFolder);

            return screenshotsFolder;
        }

        // ============================================
        // GET LOGS FOLDER
        // ============================================

        public string GetLogsFolder(string profileName)
        {
            string logsFolder =
                Path.Combine(
                    GetGameFolder(profileName),
                    "logs");

            Directory.CreateDirectory(logsFolder);

            return logsFolder;
        }

        // ============================================
        // VALIDATE PROFILE NAME
        // ============================================

        private void ValidateProfileName(string profileName)
        {
            if (string.IsNullOrWhiteSpace(profileName))
            {
                throw new ArgumentException(
                    "Profile name cannot be empty.");
            }

            profileName =
                profileName.Trim();

            if (profileName == "." ||
                profileName == "..")
            {
                throw new ArgumentException(
                    "Invalid profile name.");
            }

            if (profileName.IndexOfAny(
                    Path.GetInvalidFileNameChars()) >= 0)
            {
                throw new ArgumentException(
                    "Profile name contains invalid characters.");
            }
        }
    }
}
// NeoBleeper - AI-enabled tune creation software using the system speaker (aka PC Speaker) on the motherboard
// Copyright (C) 2023 GeniusPilot2016
//
// This program is free software: you can redistribute it and/or modify
// it under the terms of the GNU General Public License as published by
// the Free Software Foundation, either version 3 of the License, or
// (at your option) any later version.
//
// This program is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with this program. If not, see <https://www.gnu.org/licenses/>.

using Microsoft.Win32;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace BeepBridge
{
    public partial class MainWindow : Form
    {
        public MainWindow()
        {
            InitializeComponent();

            UpdateButtonStates();
            if (IsRunAsAdmin())
            {
                buttonEnableBeepSlider.Enabled = !IsBeepSliderAlreadyEnabled(); // Disable the button if the beep slider is already enabled as default.
            }
            CheckIsProgramRanAsAdmin();
        }
        private static readonly string BackupDirectory =
    Path.Combine(
        Environment.GetFolderPath(
            Environment.SpecialFolder.CommonApplicationData),
        "BeepBridge",
        "Backups");

        private static readonly string BackupFilePath =
            Path.Combine(BackupDirectory, "AudioSettings.reg");
        private const string AudioRegistryPath =
    @"SYSTEM\CurrentControlSet\Control\Class\" +
    @"{4d36e96c-e325-11ce-bfc1-08002be10318}";

        private enum AudioDriverVendor
        {
            Unknown,
            Realtek,
            Conexant,
            Senary
        }

        private AudioDriverVendor DetectAudioDriverVendor(
            RegistryKey key)
        {
            string information = string.Join(" ", new[]
            {
        key.GetValue("CompanyName")?.ToString(),
        key.GetValue("ProductName")?.ToString(),
        key.GetValue("DriverDesc")?.ToString(),
        key.GetValue("ProviderName")?.ToString(),
        key.GetValue("MatchingDeviceId")?.ToString(),
        key.GetValue("Driver")?.ToString()
    }).ToLowerInvariant();

            if (information.Contains("senary"))
                return AudioDriverVendor.Senary;

            if (information.Contains("realtek") ||
                information.Contains("ven_10ec") ||
                information.Contains("rtkvhd"))
                return AudioDriverVendor.Realtek;

            if (information.Contains("conexant") ||
                information.Contains("ven_14f1") ||
                information.Contains("chdrt"))
                return AudioDriverVendor.Conexant;

            return AudioDriverVendor.Unknown;
        }
        private void buttonEnableBeepSlider_Click(
    object sender, EventArgs e)
        {
            if (!IsRunAsAdmin())
                return;

            try
            {
                buttonEnableBeepSlider.Enabled = false;
                progressBar1.Visible = true;
                progressBar1.Style = ProgressBarStyle.Marquee;

                TakeRestorationPoint();
                TakeBackupOfCurrentSettings();

                if (!IsBackupPresent())
                    throw new InvalidOperationException(
                        "A backup must be created first.");

                ShowBeepSlider();

                labelStatus.Enabled = true;
                labelStatus.ForeColor = Color.DarkOrange;

                labelStatus.Text =
                    "Configuration applied. Restart required " +
                    "to verify whether the beep slider is available.";

                AskAndReboot();
            }
            catch (OperationCanceledException)
            {
                labelStatus.Text = "Operation cancelled.";
            }
            catch (Exception ex)
            {
                labelStatus.ForeColor = Color.Red;
                labelStatus.Text =
                    $"An error occurred: {ex.Message}";
            }
            finally
            {
                progressBar1.Visible = false;
                UpdateButtonStates();
            }
        }

        private void buttonRevertChanges_Click(object sender, EventArgs e)
        {
            if (!IsRunAsAdmin())
                return;

            if (!IsBackupPresent())
            {
                MessageBox.Show(
                    "No valid audio settings backup was found.",
                    "Backup Not Found",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);

                return;
            }

            if (MessageBox.Show(
                "Do you want to restore the original audio settings?\n\n" +
                "A restart will be required for the changes to take effect.",
                "Revert Changes",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            try
            {
                buttonEnableBeepSlider.Enabled = false;
                buttonRevertChanges.Enabled = false;

                progressBar1.Visible = true;
                progressBar1.Style = ProgressBarStyle.Marquee;

                labelStatus.Enabled = true;
                labelStatus.ForeColor = SystemColors.ControlText;
                labelStatus.Text = "Restoring original audio settings...";
                labelStatus.Refresh();

                RestoreOriginalAudioSettings();

                File.Delete(BackupFilePath);

                labelStatus.ForeColor = Color.DarkGreen;
                labelStatus.Text =
                    "Original audio settings restored. Restart required.";
                buttonRevertChanges.Enabled = false;
                AskAndReboot();
            }
            catch (Exception ex)
            {
                labelStatus.ForeColor = Color.Red;
                labelStatus.Text = $"Restoration failed: {ex.Message}";

                Debug.WriteLine(ex);
            }
            finally
            {
                progressBar1.Visible = false;
                UpdateButtonStates();
            }
        }

        private void RestoreOriginalAudioSettings()
        {
            if (!IsBackupPresent())
            {
                throw new InvalidOperationException(
                    "A valid registry backup is required.");
            }

            string registryPath = GetSpeakerConfigDirectoryInRegistry();

            string backupRoot =
                @"HKEY_LOCAL_MACHINE\" + registryPath;

            string[] backupLines = File.ReadAllLines(BackupFilePath);

            // Ensure that the backup belongs to the selected registry path.
            bool rootFound = false;

            foreach (string line in backupLines)
            {
                string trimmed = line.Trim();

                if (!trimmed.StartsWith("[") ||
                    !trimmed.EndsWith("]"))
                {
                    continue;
                }

                string section = trimmed.Substring(
                    1, trimmed.Length - 2);

                if (section.Equals(
                    backupRoot,
                    StringComparison.OrdinalIgnoreCase))
                {
                    rootFound = true;
                }
                else if (!section.StartsWith(
                    backupRoot + "\\",
                    StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        "The backup contains unexpected registry paths.");
                }
            }

            if (!rootFound)
            {
                throw new InvalidOperationException(
                    "The backup does not belong to the selected audio device.");
            }

            using var key = Registry.LocalMachine.OpenSubKey(
                registryPath, true);

            if (key == null)
            {
                throw new InvalidOperationException(
                    "Cannot access the audio driver settings.");
            }

            AudioDriverVendor vendor = DetectAudioDriverVendor(key);

            bool removeCreatedBeepValue =
                (vendor == AudioDriverVendor.Conexant ||
                 vendor == AudioDriverVendor.Senary) &&
                !RegistryBackupContainsValue(
                    backupLines,
                    backupRoot + @"\Settings\OEM",
                    "EnableChangePCBeep");

            labelStatus.Text = "Importing original registry settings...";
            labelStatus.Refresh();

            var startInfo = new ProcessStartInfo
            {
                FileName = Path.Combine(
                    Environment.SystemDirectory, "reg.exe"),

                Arguments = $"import \"{BackupFilePath}\"",

                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(startInfo)
                ?? throw new InvalidOperationException(
                    "Could not start registry restoration.");

            process.WaitForExit();

            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException(
                    $"Registry restoration failed. Exit code: {process.ExitCode}");
            }

            // Importing a REG file does not remove values that
            // did not exist when the backup was created.
            if (removeCreatedBeepValue)
            {
                using var oem = key.OpenSubKey(
                    @"Settings\OEM", true);

                if (oem != null)
                {
                    oem.DeleteValue(
                        "EnableChangePCBeep",
                        throwOnMissingValue: false);
                }
            }

            key.Flush();
        }
        private bool RegistryBackupContainsValue(
    string[] backupLines,
    string registryPath,
    string valueName)
        {
            string currentSection = string.Empty;

            foreach (string line in backupLines)
            {
                string trimmed = line.Trim();

                if (trimmed.StartsWith("[") &&
                    trimmed.EndsWith("]"))
                {
                    currentSection = trimmed.Substring(
                        1, trimmed.Length - 2);

                    continue;
                }

                if (!currentSection.Equals(
                    registryPath,
                    StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (trimmed.StartsWith(
                    $"\"{valueName}\"=",
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
        private void UpdateButtonStates()
        {
            bool isAdmin = IsRunAsAdmin();

            if (!isAdmin)
            {
                buttonEnableBeepSlider.Enabled = false;
                buttonRevertChanges.Enabled = false;
                return;
            }

            bool backupPresent = IsBackupPresent();
            bool beepSliderEnabled = IsBeepSliderAlreadyEnabled();

            buttonEnableBeepSlider.Enabled = !beepSliderEnabled;
            buttonRevertChanges.Enabled = backupPresent;
        }

        private void TakeRestorationPoint()
        {
            labelStatus.Enabled = true;
            labelStatus.Text = "Taking restoration point...";
            labelStatus.Refresh();

            var startInfo = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments =
                    "-NoProfile -NonInteractive -Command " +
                    "\"$ErrorActionPreference = 'Stop'; " +
                    "Checkpoint-Computer " +
                    "-Description 'Before BeepBridge Changes' " +
                    "-RestorePointType MODIFY_SETTINGS\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };

            try
            {
                using var process = Process.Start(startInfo)
                    ?? throw new InvalidOperationException(
                        "Could not start PowerShell.");

                process.WaitForExit();

                if (process.ExitCode != 0)
                {
                    throw new InvalidOperationException(
                        "System Restore point creation failed.");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.Message);

                if (MessageBox.Show(
                    "A restoration point could not be created.\n\n" +
                    "Continue with a registry backup only?",
                    "Restoration Point Warning",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning) != DialogResult.Yes)
                {
                    throw new OperationCanceledException();
                }
            }
        }

        private void TakeBackupOfCurrentSettings()
        {
            labelStatus.Enabled = true;
            labelStatus.Text = "Taking backup of current settings...";
            labelStatus.Refresh();

            // Preserve the original settings if a backup already exists.
            if (IsBackupPresent())
                return;

            Directory.CreateDirectory(BackupDirectory);

            string registryPath =
                GetSpeakerConfigDirectoryInRegistry();

            string temporaryFile = BackupFilePath + ".tmp";

            var startInfo = new ProcessStartInfo
            {
                FileName = "reg.exe",
                Arguments =
                    $"export \"HKLM\\{registryPath}\" \"{temporaryFile}\" /y",
                UseShellExecute = false,
                CreateNoWindow = true
            };

            try
            {
                using var process = Process.Start(startInfo)
                    ?? throw new InvalidOperationException(
                        "Could not start registry backup process.");

                process.WaitForExit();

                if (process.ExitCode != 0 ||
                    !File.Exists(temporaryFile) ||
                    new FileInfo(temporaryFile).Length == 0)
                {
                    throw new InvalidOperationException(
                        "Failed to create audio settings backup.");
                }

                File.Move(temporaryFile, BackupFilePath, true);

                labelStatus.Text = "Audio settings backed up successfully.";
            }
            finally
            {
                if (File.Exists(temporaryFile))
                    File.Delete(temporaryFile);
            }
        }

        private void ShowBeepSlider()
        {
            labelStatus.Enabled = true;
            labelStatus.Text = "Detecting audio driver...";

            string registryPath =
                GetSpeakerConfigDirectoryInRegistry();

            using var key = Registry.LocalMachine.OpenSubKey(
                registryPath, true);

            if (key == null)
                throw new InvalidOperationException(
                    "Cannot access audio driver settings.");

            AudioDriverVendor vendor =
                DetectAudioDriverVendor(key);

            switch (vendor)
            {
                case AudioDriverVendor.Senary:
                case AudioDriverVendor.Conexant:
                    EnableConexantBeepSlider(key);
                    break;

                case AudioDriverVendor.Realtek:
                    EnableRealtekBeepSlider(key);
                    break;

                default:
                    throw new NotSupportedException(
                        "Unsupported audio driver.");
            }
        }

        private void EnableConexantBeepSlider(RegistryKey key)
        {
            labelStatus.Text =
                "Configuring Senary/Conexant audio...";

            using var oem = key.OpenSubKey(
                @"Settings\OEM", true);

            if (oem == null)
                throw new InvalidOperationException(
                    "OEM settings not found.");

            if (MessageBox.Show(
                "This driver uses an experimental PC Beep tweak. " +
                "It may not work on every codec. Continue?",
                "Experimental driver configuration",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                throw new OperationCanceledException();
            }

            oem.SetValue(
                "EnableChangePCBeep",
                1,
                RegistryValueKind.DWord);
        }

        private void EnableRealtekBeepSlider(
    RegistryKey key)
        {
            labelStatus.Text = "Configuring Realtek audio...";

            string[] candidateNames =
            {
        "EnablePCBeep",
        "EnableBeep",
        "ShowPCBeep",
        "ShowBeepSlider",
        "DisablePCBeep",
        "DisableBeep",
        "HidePCBeep",
        "HideBeepSlider"
    };

            var candidates = new HashSet<string>(
                candidateNames,
                StringComparer.OrdinalIgnoreCase);

            int changes = EnableExistingBeepValues(
                key, candidates);

            if (changes == 0)
            {
                throw new NotSupportedException(
                    "No recognized PC Beep configuration " +
                    "was found in this Realtek driver.");
            }
        }
        private int EnableExistingBeepValues(
    RegistryKey key,
    HashSet<string> candidates)
        {
            int changes = 0;

            foreach (string name in key.GetValueNames())
            {
                if (!candidates.Contains(name))
                    continue;

                if (MessageBox.Show(
                    $"Modify {key.Name}\\{name}?\n\n" +
                    "This setting has not been verified.",
                    "Experimental configuration",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning) != DialogResult.Yes)
                {
                    continue;
                }

                int enabledValue = (int)GetEnableValue(name);

                switch (key.GetValueKind(name))
                {
                    case RegistryValueKind.DWord:
                        key.SetValue(name, enabledValue,
                            RegistryValueKind.DWord);
                        changes++;
                        break;

                    case RegistryValueKind.QWord:
                        key.SetValue(name, (long)enabledValue,
                            RegistryValueKind.QWord);
                        changes++;
                        break;

                    case RegistryValueKind.Binary:
                        if (key.GetValue(name) is byte[] bytes &&
                            (bytes.Length == 1 || bytes.Length == 4) &&
                            bytes.Skip(1).All(b => b == 0) &&
                            bytes[0] <= 1)
                        {
                            bytes[0] = (byte)enabledValue;

                            key.SetValue(name, bytes,
                                RegistryValueKind.Binary);

                            changes++;
                        }
                        break;
                }
            }

            foreach (string name in key.GetSubKeyNames())
            {
                using var subkey = key.OpenSubKey(name, true);

                if (subkey != null)
                {
                    changes += EnableExistingBeepValues(
                        subkey, candidates);
                }
            }

            return changes;
        }

        private bool IsBeepSliderAlreadyEnabled()
        {
            try
            {
                try
                {
                    return TopologyHelper.TopologyContainsBeep();
                }
                catch (Exception exTopo)
                {
                    Debug.WriteLine($"TopologyHelper failed: {exTopo.Message}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"IsBeepSliderAlreadyEnabled unexpected error: {ex.Message}");
                return false;
            }
        }

        private bool IsBeepRelatedName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return false;
            string lower = name.ToLowerInvariant();
            // Names for system speaker-related lines are often named as "Beep", "PC Beep", "PC Speaker", "System Beep"
            return lower.Contains("beep") ||
                   lower.Contains("pc speaker") ||
                   lower.Contains("system beep") ||
                   lower.Contains("pc beep");
        }
        private bool IsBackupPresent()
        {
            try
            {
                return File.Exists(BackupFilePath) &&
                       new FileInfo(BackupFilePath).Length > 0 &&
                       File.ReadLines(BackupFilePath).FirstOrDefault() ==
                           "Windows Registry Editor Version 5.00";
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Backup check failed: {ex.Message}");
                return false;
            }
        }

        private void AskAndReboot()
        {
            DialogResult result = MessageBox.Show(
                "The computer needs to be rebooted for the " +
                "changes to take effect.\n\n" +
                "Save your work before continuing.\n\n" +
                "Do you want to reboot now?",
                "Reboot Required",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "shutdown.exe",
                    Arguments = "/r /t 0",
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
            }
        }

        private bool IsBeepSliderEnabledAsDefault()
        {
            return IsBeepSliderAlreadyEnabled() &&
                   !IsBackupPresent();
        }
        private bool IsRunAsAdmin()
        {
            // This method checks if the program is run as administrator. This is important because some operations performed by the Beep Bridge may require administrative privileges to execute properly.
            try
            {
                var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
                var principal = new System.Security.Principal.WindowsPrincipal(identity);
                return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"IsRunAsAdmin error: {ex.Message}");
                return false; // Assume not running as admin if there's an error checking.
            }
        }
        private void CheckIsProgramRanAsAdmin()
        {
            // This method checks if the program is run as administrator. If it is not, then the user should be prompted to run the program as administrator for it to work properly.
            if (!IsRunAsAdmin())
            {
                buttonEnableBeepSlider.Enabled = false; // Disable the button to prevent users from trying to enable the beep slider without administrative privileges.
                buttonRevertChanges.Enabled = false; // Disable the revert changes button as well since it also requires administrative privileges to function properly.
                labelStatus.Enabled = true;
                labelStatus.ForeColor = Color.DarkRed; // Set the status label color to red to indicate an error.
                labelStatus.Font = new Font(labelStatus.Font, FontStyle.Bold); // Make the status label text bold to emphasize the importance of the message.
                labelStatus.Text = "Please run the program as administrator for it to work properly."; // Display an error message in the status label.
            }
        }

        private string GetSpeakerConfigDirectoryInRegistry()
        {
            using var root = Registry.LocalMachine.OpenSubKey(
                AudioRegistryPath);

            if (root == null)
                throw new InvalidOperationException(
                    "Audio registry directory not found.");

            var matches = new List<string>();

            foreach (string name in root.GetSubKeyNames())
            {
                if (!Regex.IsMatch(name, @"^\d{4}$"))
                    continue;

                using var key = root.OpenSubKey(name);

                if (key == null)
                    continue;

                if (DetectAudioDriverVendor(key) !=
                    AudioDriverVendor.Unknown)
                {
                    matches.Add(AudioRegistryPath + "\\" + name);
                }
            }

            if (matches.Count == 0)
                throw new NotSupportedException(
                    "No supported audio codec was found.");

            if (matches.Count > 1)
                throw new InvalidOperationException(
                    "Multiple audio codecs were found. " +
                    "An explicit device selection is required.");

            return matches[0];
        }
        private string FindAudioDriverBinary(RegistryKey key)
        {
            string infName = key.GetValue("InfPath")?.ToString()
                ?? throw new InvalidOperationException(
                    "Driver INF not found.");

            var startInfo = new ProcessStartInfo
            {
                FileName = "pnputil.exe",
                Arguments = "/export-driver " + infName +
                    " \"" + Path.GetTempPath().TrimEnd('\\') +
                    "\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };

            // Prefer locating the installed service binary
            // instead of exporting or modifying the driver.

            string driverName =
                key.GetValue("Driver")?.ToString() ?? "";

            if (string.IsNullOrWhiteSpace(driverName))
            {
                driverName = DetectAudioDriverVendor(key) ==
                    AudioDriverVendor.Realtek
                    ? "RTKVHD64.sys"
                    : "CHDRT64ISST.sys";
            }

            string path = Path.Combine(
                Environment.SystemDirectory,
                "drivers", driverName);

            if (File.Exists(path))
                return path;

            throw new FileNotFoundException(
                "The active driver binary could not be resolved.",
                driverName);
        }

        string[] negativeKeys = new string[]
        {
                "Disable",
                "Hide",
                "NoLoad",
        };

        string[] positiveKeys = new string[]
        {
                "Enable",
                "Show",
                "Load",
        };

        private string GetFourDigitNumberOfSpeakers()
        {
            return "0001"; // Placeholder return value. The actual implementation would involve reading the registry to determine the number of speakers configured in the system and returning it as a four-digit string (e.g., "0001" for 1 speaker, "0002" for 2 speakers, etc.).
        }

        private uint GetEnableValue(string keyName)
        {
            if (negativeKeys.Any(key =>
                keyName.IndexOf(
                    key,
                    StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return 0;
            }

            if (positiveKeys.Any(key =>
                keyName.IndexOf(
                    key,
                    StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return 1;
            }

            throw new ArgumentException(
                $"Unknown configuration polarity: {keyName}");
        }

        private uint GetDisableValue(string keyName)
        {
            foreach (string key in negativeKeys)
            {
                if (keyName.Contains(key))
                {
                    return 1;
                }
            }
            foreach (string key in positiveKeys)
            {
                if (keyName.Contains(key))
                {
                    return 0;
                }
            }
            return 0;
        }
    }
}
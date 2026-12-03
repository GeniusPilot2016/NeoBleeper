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

using BeepStopper.Properties;
using NeoBleeper;
using System.Diagnostics;
using System.Management;
using Windows.ApplicationModel.Activation;
using static UIHelper;

namespace BeepStopper
{
    internal static class Program
    {
        public static int themeIndex = 0;
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Debug.WriteLine("Beep stopper is starting...");

            LoadSettings();
            ThemeManager.Initialize();

            if (System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture != System.Runtime.InteropServices.Architecture.X64 ||
                System.Runtime.InteropServices.RuntimeInformation.OSArchitecture != System.Runtime.InteropServices.Architecture.X64)
            {
                MessageForm.Show(themeIndex, Resources.BeepStopperOnlySupports64BitMessage,
                    Resources.UnsupportedArchitectureTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                ThemeManager.Cleanup();
                return;
            }



            if (!ProgramPrecheck.IsRanAsAdmin())
            {
                try
                {
                    MessageForm.Show(themeIndex, Resources.AdminPrivilegesRequiredMessage, string.Empty, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                finally
                {
                    ThemeManager.Cleanup();
                }
                return;
            }

            if (!ProgramPrecheck.IsPawnIOInstalled())
            {
                try
                {
                    PawnIOWrapper.InstallPawnIO();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Failed to install PawnIO: {ex.Message}");
                }
            }
            if (!ProgramPrecheck.IsPawnIOInstalled())
            {
                MessageForm.Show(themeIndex, Resources.PawnIOIsNotInstalled, string.Empty, MessageBoxButtons.OK, MessageBoxIcon.Error);
                ThemeManager.Cleanup();
                return;
            }

            if (ProgramPrecheck.IsPawnIOInstalled() && ProgramPrecheck.IsRanAsAdmin())
            {
                try
                {
                    SoundRenderingEngine.SystemSpeakerBeepEngine.StartPawnIO();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Failed to start PawnIO: {ex.Message}");
                }
            }
        
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            string query = "SELECT * FROM Win32_PNPEntity Where DeviceID like '%PNP0800%'";
            Debug.WriteLine("Checking for system speaker presence...");
            bool isSystemSpeakerPresent;
            try
            {
                using var searcher = new ManagementObjectSearcher(query);
                using ManagementObjectCollection devices = searcher.Get();
                isSystemSpeakerPresent = devices.Count >= 1;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to check system speaker presence: {ex.Message}");
                isSystemSpeakerPresent = false;
            }
            if (isSystemSpeakerPresent)
            {
                Debug.WriteLine("System speaker is present. Starting the beep stopper application.");
                try
                {
                    Application.Run(new MainWindow());
                }
                finally
                {
                    ThemeManager.Cleanup();
                }
            }
            else
            {
                Debug.WriteLine("System speaker output is not present or non-standard system speaker output is present. Beep stopper may cause instability or undesirable behaviors.");
                DialogResult dialogResult = MessageForm.Show(themeIndex, Resources.SystemSpeakerNotPresentMessage, string.Empty, MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                switch (dialogResult)
                {
                    case DialogResult.Yes:
                        Debug.WriteLine("User chose to continue despite the warning. Starting the beep stopper application.");
                        try
                        {
                            Application.Run(new MainWindow());
                        }
                        finally
                        {
                            ThemeManager.Cleanup();
                        }
                        break;
                    case DialogResult.No:
                        Debug.WriteLine("User chose not to continue. Exiting the application.");
                        break;
                    default:
                        Debug.WriteLine("Unexpected dialog result. Exiting the application.");
                        break;
                }
            }
            ThemeManager.Cleanup();
            Debug.WriteLine("Beep stopper application has exited.");
        }

        /// <summary>
        /// Loads application settings from the synchronized settings source and applies the theme and language
        /// preferences.
        /// </summary>
        /// <remarks>This method updates the application's theme and language based on the current
        /// synchronized settings. It should be called during application startup or when settings need to be
        /// refreshed.</remarks>
        private static void LoadSettings()
        {
            var SynchronizedSettings = NeoBleeper.SynchronizedSettings.Load(false);
            themeIndex = SynchronizedSettings.Theme;
            UIHelper.SetLanguageByName(SynchronizedSettings.Language);
            Debug.WriteLine($"Beep stopper is starting with language: {SynchronizedSettings.Language}");
        }

    }
}
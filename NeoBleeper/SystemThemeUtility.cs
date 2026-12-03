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

using System.Diagnostics;

namespace NeoBleeper
{
    public static class SystemThemeUtility
    {
        /// <summary>
        /// Determines whether the current Windows system theme is set to dark mode for applications.
        /// </summary>
        /// <remarks>This method checks the Windows registry setting for the current user's application
        /// theme preference. If the theme cannot be determined, the method returns false. This method is specific to
        /// Windows and may not work on other operating systems.</remarks>
        /// <returns>true if the system is configured to use dark mode for applications; otherwise, false.</returns>
        public static bool IsDarkTheme()
        {
            try
            {
                using var personalizeKey = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");

                if (personalizeKey?.GetValue("AppsUseLightTheme") is int appsUseLightTheme)
                {
                    return appsUseLightTheme == 0;
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"Error checking system theme: {ex.Message}", Logger.LogTypes.Error);
            }

            return false;
        }
    }
}

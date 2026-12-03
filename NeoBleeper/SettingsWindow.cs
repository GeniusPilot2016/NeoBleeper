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

using NAudio.Midi;
using NeoBleeper.Properties;
using System.Diagnostics;
using System.Media;
using static UIHelper;

namespace NeoBleeper
{
    public partial class SettingsWindow : Form
    {
        bool APIKeyInitializing = true;
        bool darkTheme = false;
        private MainWindow mainWindow;
        public delegate void ColorsAndThemeChangedEventHandler(object sender, EventArgs e);
        public event ColorsAndThemeChangedEventHandler ColorsAndThemeChanged;
        LyricsOverlay lyricsOverlay = new LyricsOverlay();
        private string decryptedGeminiAPIKey = String.Empty;
        private string decryptedOpenAIAPIKey = String.Empty;
        private string decryptedAnthropicAPIKey = String.Empty;
        private string decryptedOpenRouterAPIKey = String.Empty;
        private EncryptionHelper encryptionHelper = new EncryptionHelper();

        private List<AIModelProviders> aiModelProviders = new List<AIModelProviders>();
        private record AIModelProviders(string displayName, bool isAvailableInCountry);
        public SettingsWindow(MainWindow mainWindow)
        {
            InitializeComponent();
            aiModelProviders = new List<AIModelProviders>
            {
                new AIModelProviders(comboBoxProvider.Items[0]?.ToString(), CreateMusicWithAI.IsGeminiAPIAvailableInCountry()),
                new AIModelProviders(comboBoxProvider.Items[1]?.ToString(), CreateMusicWithAI.IsOpenAIAPIAvailableInCountry()),
                new AIModelProviders(comboBoxProvider.Items[2]?.ToString(), CreateMusicWithAI.IsAnthropicAPIAvailableInCountry()),
                new AIModelProviders(comboBoxProvider.Items[3]?.ToString(), CreateMusicWithAI.IsOpenRouterAvailableInCountry())
            };
            this.mainWindow = mainWindow;
            this.Owner = mainWindow;
            ThemeManager.ThemeChanged += ThemeManager_ThemeChanged;
            checkBox_use_microcontroller.Enabled = SerialPortHelper.IsAnyPortThatIsMicrocontrollerAvailable(); // Enable or disable the microcontroller checkbox based on availability
            if (!checkBox_use_microcontroller.Enabled)
            {
                checkBox_use_microcontroller.Checked = false;
                TemporarySettings.MicrocontrollerSettings.useMicrocontroller = checkBox_use_microcontroller.Checked;
            }
            switch (TemporarySettings.CreatingSounds.soundDeviceBeepWaveform)
            {
                case TemporarySettings.CreatingSounds.SoundDeviceBeepWaveform.Square:
                    radioButton_square.Checked = true;
                    break;
                case TemporarySettings.CreatingSounds.SoundDeviceBeepWaveform.Sine:
                    radioButton_sine.Checked = true;
                    break;
                case TemporarySettings.CreatingSounds.SoundDeviceBeepWaveform.Triangle:
                    radioButton_triangle.Checked = true;
                    break;
                case TemporarySettings.CreatingSounds.SoundDeviceBeepWaveform.Noise:
                    radioButton_noise.Checked = true;
                    break;
                default:
                    radioButton_square.Checked = true;
                    break;
            }

            if (!ProgramPrecheck.IsARM64() && ProgramPrecheck.IsRanAsAdmin() && ProgramPrecheck.IsPawnIOInstalled())
            {
                checkBox_enable_create_beep_from_soundcard.Checked = TemporarySettings.CreatingSounds.createBeepWithSoundDevice;
                if (TemporarySettings.EligibilityOfCreateBeepFromSystemSpeaker.isSystemSpeakerPresent == false)
                {
                    if (!TemporarySettings.EligibilityOfCreateBeepFromSystemSpeaker.isChipsetAffectedFromSystemSpeakerIssues)
                    {
                        label14.Visible = true;
                        label_create_beep_from_soundcard_automatically_activated_message_1.Visible = true;
                        button_show_reason.Visible = true;
                    }
                    else
                    {
                        label_test_system_speaker_message_4.Visible = true;
                        label_create_beep_from_soundcard_automatically_activated_message_3.Visible = true;
                        button_show_reason.Visible = true;
                    }
                }
                else
                {
                    if (TemporarySettings.EligibilityOfCreateBeepFromSystemSpeaker.deviceType == TemporarySettings.EligibilityOfCreateBeepFromSystemSpeaker.DeviceType.Unknown ||
                        TemporarySettings.EligibilityOfCreateBeepFromSystemSpeaker.deviceType == TemporarySettings.EligibilityOfCreateBeepFromSystemSpeaker.DeviceType.CompactComputers)
                    {
                        if (TemporarySettings.EligibilityOfCreateBeepFromSystemSpeaker.deviceType == TemporarySettings.EligibilityOfCreateBeepFromSystemSpeaker.DeviceType.CompactComputers &&
                            TemporarySettings.EligibilityOfCreateBeepFromSystemSpeaker.havePCBeepSlider)
                        {
                            label_open_sound_settings.Visible = true;
                            openSoundSettingsButton.Visible = true;
                        }
                        else
                        {
                            label_test_system_speaker_message_3.Visible = true;
                            label_create_beep_from_soundcard_automatically_activated_message_2.Visible = true;
                            button_show_reason.Visible = true;
                        }
                    }
                    else
                    {
                        if (!TemporarySettings.EligibilityOfCreateBeepFromSystemSpeaker.isChipsetAffectedFromSystemSpeakerIssues)
                        {
                            flowLayoutPanelGeneralSettings.Controls.RemoveAt(flowLayoutPanelGeneralSettings.Controls.IndexOf(panelSystemSpeakerWarnings));
                            group_beep_creation_from_sound_card_settings.Controls.Remove(flowLayoutPanelSoundDeviceBeepEnabledInfo);
                            group_beep_creation_from_sound_card_settings.Size = new Size(group_beep_creation_from_sound_card_settings.Size.Width, group_beep_creation_from_sound_card_settings.Size.Height - flowLayoutPanelSoundDeviceBeepEnabledInfo.Height);
                        }
                        else
                        {
                            label_test_system_speaker_message_4.Visible = true;
                            label_create_beep_from_soundcard_automatically_activated_message_3.Visible = true;
                            button_show_reason.Visible = true;
                        }
                    }
                }
            }
            else
            {
                // Hide system speaker related settings on ARM64 systems such as most of Copilot+ devices due to lack of support for system speaker
                groupBox_system_speaker_test.Visible = false;
                checkBox_enable_create_beep_from_soundcard.Visible = false;
                if (!ProgramPrecheck.IsARM64())
                {
                    if (!ProgramPrecheck.IsRanAsAdmin())
                    {
                        label_neobleeper_must_run_as_admin.Visible = true;
                    }
                    else if (!ProgramPrecheck.IsPawnIOInstalled())
                    {
                        label_pawnio_not_installed.Visible = true;
                    }
                }
            }
            if (TemporarySettings.MicrocontrollerSettings.useMicrocontroller)
            {
                checkBox_use_microcontroller.Checked = true;
            }
            else
            {
                checkBox_use_microcontroller.Checked = false;
            }
            switch (TemporarySettings.MicrocontrollerSettings.deviceType)
            {
                case TemporarySettings.MicrocontrollerSettings.DeviceType.StepperMotor:
                    radioButtonStepperMotor.Checked = true;
                    break;
                case TemporarySettings.MicrocontrollerSettings.DeviceType.DCMotorOrBuzzer:
                    radioButtonDCMotorOrBuzzer.Checked = true;
                    break;
            }
            trackBar_stepper_motor_octave.Value = TemporarySettings.MicrocontrollerSettings.stepperMotorOctave;
            first_octave_color.BackColor = Settings1.Default.first_octave_color;
            second_octave_color.BackColor = Settings1.Default.second_octave_color;
            third_octave_color.BackColor = Settings1.Default.third_octave_color;
            blank_line_color.BackColor = Settings1.Default.blank_line_color;
            clear_notes_color.BackColor = Settings1.Default.clear_notes_color;
            unselect_line_color.BackColor = Settings1.Default.unselect_line_color;
            erase_whole_line_color.BackColor = Settings1.Default.erase_whole_line_color;
            playback_buttons_color.BackColor = Settings1.Default.playback_buttons_color;
            metronome_color.BackColor = Settings1.Default.metronome_color;
            beep_indicator_color.BackColor = Settings1.Default.beep_indicator_color;
            note_indicator_color.BackColor = Settings1.Default.note_indicator_color;
            comboBox_theme.SelectedIndex = Settings1.Default.theme;
            checkBox_use_midi_input.Checked = TemporarySettings.MIDIDevices.useMIDIinput;
            checkBox_use_midi_output.Checked = TemporarySettings.MIDIDevices.useMIDIoutput;
            checkBoxClassicBleeperMode.Checked = Settings1.Default.ClassicBleeperMode;
            comboBoxLanguage.SelectedItem = Settings1.Default.preferredLanguage;
            comboBox1.SelectedIndex = Settings1.Default.SysExEmulatorColor;
            window_border_color.BackColor = Settings1.Default.window_border_color;
            if (!OperatingSystem.IsWindows() || Environment.OSVersion.Version.Major < 10 || (Environment.OSVersion.Version.Major == 10 && Environment.OSVersion.Version.Build < 22000))
            {
                groupBoxWindow.Visible = false;
                this.Height -= groupBoxWindow.Height; // Adjust the form height to account for the hidden group box
            }
            UIFonts.SetFonts(this);
            SetTheme();
            PrepareSysExDisplayPreview();
            RefreshMidiInputDevices();
            RefreshMidiOutputDevices();
            comboBoxProvider.Items.Clear();
            foreach (var provider in aiModelProviders)
            {
                if(provider.isAvailableInCountry)
                {
                    comboBoxProvider.Items.Add(provider.displayName);
                }
            }
            if(comboBoxProvider.Items.Count > 0)
            {
                comboBoxProvider.SelectedIndex = 0; // Select the first available provider by default
            }
            else
            {
                groupBoxCreateMusicWithAI.Visible = false; // Hide the group box if no providers are available
                Logger.Log("No AI model providers are available in the current country.", Logger.LogTypes.Warning);
            }
            APIKeyInitializing = false;
            if (CreateMusicWithAI.IsGeminiAPIAvailableInCountry() && IsPotentiallyPaidApiCountry() && comboBoxProvider.SelectedItem?.ToString() == aiModelProviders[0].displayName)
            {
                labelGoogleGeminiAPIWarning.Visible = true;
            }
            try
            {
                if (!string.IsNullOrEmpty(Settings1.Default.EncryptedGeminiAPIKeyBase64))
                {
                    decryptedGeminiAPIKey = encryptionHelper.DecryptBase64EncryptedData(Settings1.Default.EncryptedGeminiAPIKeyBase64);
                }
                if (!string.IsNullOrEmpty(Settings1.Default.EncryptedOpenAIAPIKeyBase64))
                {
                    decryptedOpenAIAPIKey = encryptionHelper.DecryptBase64EncryptedData(Settings1.Default.EncryptedOpenAIAPIKeyBase64);
                }
                if (!string.IsNullOrEmpty(Settings1.Default.EncryptedAnthropicAPIKeyBase64))
                {
                    decryptedAnthropicAPIKey = encryptionHelper.DecryptBase64EncryptedData(Settings1.Default.EncryptedAnthropicAPIKeyBase64);
                }
                if(!string.IsNullOrEmpty(Settings1.Default.EncryptedOpenRouterAPIKeyBase64))
                {
                    decryptedOpenRouterAPIKey = encryptionHelper.DecryptBase64EncryptedData(Settings1.Default.EncryptedOpenRouterAPIKeyBase64);
                }
            }
            catch
            {
                decryptedGeminiAPIKey = string.Empty;
                decryptedOpenAIAPIKey = string.Empty;
                decryptedAnthropicAPIKey = string.Empty;
                decryptedOpenRouterAPIKey = string.Empty;
            }
            textBoxAPIKey.Text = decryptedGeminiAPIKey;
            if (Settings1.Default.EncryptedGeminiAPIKeyBase64 != String.Empty)
            {
                buttonResetAPIKey.Enabled = true;
            }
        }

        private void ThemeManager_ThemeChanged(object? sender, EventArgs e)
        {
            if (this.IsHandleCreated && !this.IsDisposed)
            {
                if (Settings1.Default.theme == 0 && (darkTheme != SystemThemeUtility.IsDarkTheme()))
                {
                    SetTheme();
                }
            }
        }

        /// <summary>
        /// Contains the set of ISO 3166-1 alpha-2 country codes where the API may be subject to paid access
        /// requirements.
        /// </summary>
        /// <remarks>This set includes all countries in the European Economic Area (EEA), as well as
        /// Switzerland and the United Kingdom. Use this collection to determine if a given country code is associated
        /// with regions where API usage may incur charges or require special handling.</remarks>
        private static readonly HashSet<string> PotentiallyPaidApiCountries = new()
        {
            // European Economic Area (EEA) countries (ISO 3166-1 alpha-2 codes)
            "AT", "BE", "BG", "HR", "CY", "CZ", "DK", "EE", "FI", "FR", "DE", "GR", "HU",
            "IS", "IE", "IT", "LV", "LI", "LT", "LU", "MT", "NL", "NO", "PL", "PT", "RO",
            "SK", "SI", "ES", "SE", "AX", "GF", "RE",
            // Additionally Switzerland and the United Kingdom
            "CH", "GB"
        };

        /// <summary>
        /// Determines whether the current user's country is considered a potentially paid API country.
        /// </summary>
        /// <remarks>This method uses the current system region settings to identify the user's country.
        /// If the country cannot be determined due to an error, the method returns false.</remarks>
        /// <returns>true if the user's country is in the list of potentially paid API countries; otherwise, false.</returns>
        public static bool IsPotentiallyPaidApiCountry()
        {
            try
            {
                string countryCode = System.Globalization.RegionInfo.CurrentRegion.TwoLetterISORegionName;
                return PotentiallyPaidApiCountries.Contains(countryCode);
            }
            catch (Exception ex)
            {
                Logger.Log("Error determining user's country for API pricing: " + ex.Message, Logger.LogTypes.Error);
                return false; // Default to false if there's an error
            }
        }
        private void DarkTheme()
        {
            darkTheme = true;
            this.BackColor = Color.Black;
            this.ForeColor = Color.White;
            foreach (TabPage tabPage in tabControl_settings.TabPages)
            {
                tabPage.BackColor = Color.FromArgb(32, 32, 32);
                tabPage.ForeColor = Color.White;
            }
            groupBoxLanguageSettings.ForeColor = Color.White;
            comboBoxLanguage.BackColor = Color.Black;
            comboBoxLanguage.ForeColor = Color.White;
            groupBox_appearance.ForeColor = Color.White;
            btn_test_system_speaker.BackColor = Color.FromArgb(32, 32, 32);
            btn_test_system_speaker.ForeColor = Color.White;
            groupBox_system_speaker_test.ForeColor = Color.White;
            comboBox_theme.BackColor = Color.Black;
            comboBox_theme.ForeColor = Color.White;
            group_tone_waveform.ForeColor = Color.White;
            group_beep_creation_from_sound_card_settings.ForeColor = Color.White;
            button_show_reason.BackColor = Color.FromArgb(32, 32, 32);
            button_show_reason.ForeColor = Color.White;
            button_show_reason.BackColor = Color.FromArgb(32, 32, 32);
            button_show_reason.ForeColor = Color.White;
            group_midi_input_devices.ForeColor = Color.White;
            comboBox_midi_input_devices.BackColor = Color.Black;
            comboBox_midi_input_devices.ForeColor = Color.White;
            refresh_midi_input_button.BackColor = Color.FromArgb(32, 32, 32);
            group_midi_output_devices.ForeColor = Color.White;
            comboBox_midi_output_devices.BackColor = Color.Black;
            comboBox_midi_output_devices.ForeColor = Color.White;
            refresh_midi_input_button.BackColor = Color.FromArgb(32, 32, 32);
            comboBox_midi_output_channel.BackColor = Color.Black;
            comboBox_midi_output_channel.ForeColor = Color.White;
            comboBox_midi_output_instrument.BackColor = Color.Black;
            comboBox_midi_output_instrument.ForeColor = Color.White;
            refresh_midi_output_button.BackColor = Color.FromArgb(32, 32, 32);
            groupBox_other_devices.ForeColor = Color.White;
            groupBox_type_of_device.ForeColor = Color.White;
            trackBar_stepper_motor_octave.BackColor = Color.FromArgb(32, 32, 32);
            group_keyboard_colors.ForeColor = Color.White;
            group_buttons_and_controls_colors.ForeColor = Color.White;
            group_indicator_colors.ForeColor = Color.White;
            first_octave_color_change.BackColor = Color.FromArgb(32, 32, 32);
            second_octave_color_change.BackColor = Color.FromArgb(32, 32, 32);
            third_octave_color_change.BackColor = Color.FromArgb(32, 32, 32);
            blank_line_color_change.BackColor = Color.FromArgb(32, 32, 32);
            clear_notes_color_change.BackColor = Color.FromArgb(32, 32, 32);
            unselect_line_color_change.BackColor = Color.FromArgb(32, 32, 32);
            erase_whole_line_color_change.BackColor = Color.FromArgb(32, 32, 32);
            playback_buttons_color_change.BackColor = Color.FromArgb(32, 32, 32);
            metronome_color_change.BackColor = Color.FromArgb(32, 32, 32);
            beep_indicator_color_change.BackColor = Color.FromArgb(32, 32, 32);
            note_indicator_color_change.BackColor = Color.FromArgb(32, 32, 32);
            reset_appearance_settings.BackColor = Color.FromArgb(32, 32, 32);
            buttonUpdateAPIKey.BackColor = Color.FromArgb(32, 32, 32);
            buttonUpdateAPIKey.ForeColor = Color.White;
            textBoxAPIKey.BackColor = Color.Black;
            textBoxAPIKey.ForeColor = Color.White;
            buttonShowHide.BackColor = Color.FromArgb(32, 32, 32);
            buttonShowHide.ForeColor = Color.White;
            buttonResetAPIKey.BackColor = Color.FromArgb(32, 32, 32);
            buttonResetAPIKey.ForeColor = Color.White;
            groupBoxCreateMusicWithAI.ForeColor = Color.White;
            markup_color_change.BackColor = Color.FromArgb(32, 32, 32);
            group_lyrics_size_settings.ForeColor = Color.White;
            numericUpDownLyricsSize.BackColor = Color.Black;
            numericUpDownLyricsSize.ForeColor = Color.White;
            buttonPreviewLyrics.BackColor = Color.FromArgb(32, 32, 32);
            buttonPreviewLyrics.ForeColor = Color.White;
            button_get_firmware.BackColor = Color.FromArgb(32, 32, 32);
            contextMenuStripSystemSpeakerTests.BackColor = Color.Black;
            contextMenuStripSystemSpeakerTests.ForeColor = Color.White;
            comboBox1.BackColor = Color.Black;
            comboBox1.ForeColor = Color.White;
            groupBox1.ForeColor = Color.White;
            openSoundSettingsButton.BackColor = Color.Black;
            openSoundSettingsButton.ForeColor = Color.White;
            window_border_color_change.BackColor = Color.FromArgb(32, 32, 32);
            window_border_color_change.ForeColor = Color.White;
            groupBoxWindow.ForeColor = Color.White;
            comboBoxProvider.BackColor = Color.Black;
            comboBoxProvider.ForeColor = Color.White;
            UIHelper.ApplyCustomTitleBarAndBorder(this, Color.Black, darkTheme);
        }
        private void LightTheme()
        {
            darkTheme = false;
            this.BackColor = SystemColors.Control;
            this.ForeColor = SystemColors.ControlText;
            foreach (TabPage tabPage in tabControl_settings.TabPages)
            {
                tabPage.BackColor = SystemColors.Window;
                tabPage.ForeColor = SystemColors.ControlText;
            }
            groupBoxLanguageSettings.ForeColor = SystemColors.ControlText;
            comboBoxLanguage.BackColor = SystemColors.Window;
            comboBoxLanguage.ForeColor = SystemColors.WindowText;
            groupBox_appearance.ForeColor = SystemColors.ControlText;
            btn_test_system_speaker.BackColor = Color.Transparent;
            btn_test_system_speaker.ForeColor = SystemColors.ControlText;
            comboBox_theme.BackColor = SystemColors.Window;
            comboBox_theme.ForeColor = SystemColors.WindowText;
            groupBox_system_speaker_test.ForeColor = SystemColors.ControlText;
            group_beep_creation_from_sound_card_settings.ForeColor = SystemColors.ControlText;
            group_tone_waveform.ForeColor = SystemColors.ControlText;
            button_show_reason.BackColor = Color.Transparent;
            button_show_reason.ForeColor = SystemColors.ControlText;
            group_midi_input_devices.ForeColor = SystemColors.ControlText;
            comboBox_midi_input_devices.BackColor = SystemColors.Window;
            comboBox_midi_input_devices.ForeColor = SystemColors.WindowText;
            refresh_midi_input_button.BackColor = Color.Transparent;
            group_midi_output_devices.ForeColor = SystemColors.ControlText;
            comboBox_midi_output_devices.BackColor = SystemColors.Window;
            comboBox_midi_output_devices.ForeColor = SystemColors.WindowText;
            refresh_midi_input_button.BackColor = Color.Transparent;
            comboBox_midi_output_channel.BackColor = SystemColors.Window;
            comboBox_midi_output_channel.ForeColor = SystemColors.WindowText;
            comboBox_midi_output_instrument.BackColor = SystemColors.Window;
            comboBox_midi_output_instrument.ForeColor = SystemColors.WindowText;
            refresh_midi_output_button.BackColor = Color.Transparent;
            groupBox_other_devices.ForeColor = SystemColors.ControlText;
            groupBox_type_of_device.ForeColor = SystemColors.ControlText;
            trackBar_stepper_motor_octave.BackColor = SystemColors.Window;
            group_keyboard_colors.ForeColor = SystemColors.ControlText;
            group_buttons_and_controls_colors.ForeColor = SystemColors.ControlText;
            group_indicator_colors.ForeColor = SystemColors.ControlText;
            first_octave_color_change.BackColor = Color.Transparent;
            second_octave_color_change.BackColor = Color.Transparent;
            third_octave_color_change.BackColor = Color.Transparent;
            blank_line_color_change.BackColor = Color.Transparent;
            clear_notes_color_change.BackColor = Color.Transparent;
            unselect_line_color_change.BackColor = Color.Transparent;
            erase_whole_line_color_change.BackColor = Color.Transparent;
            playback_buttons_color_change.BackColor = Color.Transparent;
            metronome_color_change.BackColor = Color.Transparent;
            beep_indicator_color_change.BackColor = Color.Transparent;
            note_indicator_color_change.BackColor = Color.Transparent;
            reset_appearance_settings.BackColor = Color.Transparent;
            buttonUpdateAPIKey.BackColor = Color.Transparent;
            buttonUpdateAPIKey.ForeColor = SystemColors.ControlText;
            textBoxAPIKey.BackColor = SystemColors.Window;
            textBoxAPIKey.ForeColor = SystemColors.WindowText;
            buttonShowHide.BackColor = Color.Transparent;
            buttonShowHide.ForeColor = SystemColors.ControlText;
            buttonResetAPIKey.BackColor = Color.Transparent;
            buttonResetAPIKey.ForeColor = SystemColors.ControlText;
            groupBoxCreateMusicWithAI.ForeColor = SystemColors.ControlText;
            markup_color_change.BackColor = Color.Transparent;
            group_lyrics_size_settings.ForeColor = SystemColors.ControlText;
            numericUpDownLyricsSize.BackColor = SystemColors.Window;
            numericUpDownLyricsSize.ForeColor = SystemColors.WindowText;
            buttonPreviewLyrics.BackColor = Color.Transparent;
            buttonPreviewLyrics.ForeColor = SystemColors.ControlText;
            button_get_firmware.BackColor = Color.Transparent;
            contextMenuStripSystemSpeakerTests.BackColor = SystemColors.Window;
            contextMenuStripSystemSpeakerTests.ForeColor = SystemColors.WindowText;
            comboBox1.BackColor = SystemColors.Window;
            comboBox1.ForeColor = SystemColors.WindowText;
            groupBox1.ForeColor = SystemColors.ControlText;
            openSoundSettingsButton.BackColor = Color.Transparent;
            openSoundSettingsButton.ForeColor = SystemColors.ControlText;
            groupBoxWindow.ForeColor = SystemColors.ControlText;
            window_border_color_change.BackColor = Color.Transparent;
            window_border_color_change.ForeColor = SystemColors.ControlText;
            comboBoxProvider.BackColor = SystemColors.Window;
            comboBoxProvider.ForeColor = SystemColors.WindowText;
            UIHelper.ApplyCustomTitleBarAndBorder(this, Color.White, darkTheme);
        }

        /// <summary>
        /// Applies the current application theme to the control based on user or system settings.
        /// </summary>
        /// <remarks>This method updates the control's appearance to match the selected theme, which may
        /// be determined by user preferences or the operating system's theme. It should be called when the theme
        /// setting changes to ensure the UI reflects the correct style.</remarks>
        private void SetTheme()
        {
            this.SuspendLayout(); // Suspend layout to batch updates
            this.DoubleBuffered = true; // Enable double buffering for smoother rendering

            try
            {
                switch (Settings1.Default.theme)
                {
                    case 0:
                        if (SystemThemeUtility.IsDarkTheme())
                        {
                            DarkTheme();
                        }
                        else
                        {
                            LightTheme();
                        }
                        break;

                    case 1:
                        LightTheme();
                        break;

                    case 2:
                        DarkTheme();
                        break;
                }
            }
            finally
            {
                UIHelper.ForceUpdateUI(this); // Force update to apply changes
                this.ResumeLayout();
            }
            UIHelper.SetFormBackgroundFluent(this, darkTheme);
        }

        /// <summary>
        /// Asynchronously tests the system speaker by playing a randomly selected tune or beep sequence.
        /// </summary>
        /// <remarks>If a test is already in progress, the method plays a simple beep instead of starting
        /// a new test. This method is intended to prevent multiple simultaneous speaker tests and provides audible
        /// feedback to indicate the current state.</remarks>
        /// <returns>A task that represents the asynchronous operation.</returns>
        private async Task TestSystemSpeakerAsync() // Asynchronous method to test the system speaker
        {
            if (!isTestingSystemSpeaker)
            // Debounce check to prevent multiple clicks to test the system speaker
            {
                isTestingSystemSpeaker = true; // Set the flag to true to indicate that the system speaker is being tested
                Random rnd = new Random();
                int tuneNumber = rnd.Next(1, 24); // Random number between 1 and 23
                await Task.Run(() =>
                {
                    switch (tuneNumber)
                    {
                        case 1:
                            PlaySimpleBeepSequence();
                            break;
                        case 2:
                            PlayScale();
                            break;
                        case 3:
                            PlayTwinkleTwinkle();
                            break;
                        case 4:
                            PlayBeethovenFifth();
                            break;
                        case 5:
                            PlayHappyBirthday();
                            break;
                        case 6:
                            PlayRandomBeeps();
                            break;
                        case 7:
                            PlayAscendingBeeps();
                            break;
                        case 8:
                            PlayDescendingBeeps();
                            break;
                        case 9:
                            PlayMajorChord();
                            break;
                        case 10:
                            PlayMinorChord();
                            break;
                        case 11:
                            PlayFrereJacques();
                            break;
                        case 12:
                            PlayYankeeDoodle();
                            break;
                        case 13:
                            PlayOdeToJoy();
                            break;
                        case 14:
                            PlayMaryHadALittleLamb();
                            break;
                        case 15:
                            PlayJingleBells();
                            break;
                        case 16:
                            PlayFurElise();
                            break;
                        case 17:
                            PlayTetrisTheme();
                            break;
                        case 18:
                            PlayCanonInD();
                            break;
                        case 19:
                            PlaySuperMarioTheme();
                            break;
                        case 20:
                            PlayTheEntertainer();
                            break;
                        case 21:
                            PlayGreensleeves();
                            break;
                        case 22:
                            PlayRowRowRowYourBoat();
                            break;
                        case 23:
                            PlayMinuetInG();
                            break;
                    }
                });
                isTestingSystemSpeaker = false; // Reset the flag after the tune is played
            }
            else
            {
                SystemSounds.Beep.Play(); // Play a simple beep sound to indicate that a test is already in progress
                Logger.Log("System speaker test is already in progress. Ignoring additional test request.", Logger.LogTypes.Warning);
            }
        }
        private void tabControl_settings_SelectedIndexChanged(object sender, EventArgs e)
        {
            // When the Settings tab is changed, ensure the API key textbox and show/hide button are updated accordingly
            buttonShowHide.Text = Properties.Resources.TextShow;
            toolTip1.SetToolTip(buttonShowHide, Properties.Resources.ShowAPIKeyToolTip);
            buttonShowHide.ImageIndex = 12;
            textBoxAPIKey.UseSystemPasswordChar = true;
            textBoxAPIKey.Text = decryptedGeminiAPIKey; // Refresh the API key textbox when the tab index changes if text is changed, but not saved yet
        }
        bool isTestingSystemSpeaker = false;
        private void btn_test_system_speaker_Click(object sender, EventArgs e)
        {
            contextMenuStripSystemSpeakerTests.Show(btn_test_system_speaker, new Point(0, btn_test_system_speaker.Height));
        }

        private void comboBox_theme_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBox_theme.SelectedIndex != Settings1.Default.theme)
            {
                var synchronizedSettings = SynchronizedSettings.Load();
                string[] theme_names = { "System Theme", "Light Theme", "Dark Theme" };
                Settings1.Default.theme = comboBox_theme.SelectedIndex;
                Settings1.Default.Save();
                if (!ProgramPrecheck.IsARM64())
                {
                    // Update synchronized settings for Beep Stopper if not running on ARM64 architecture
                    synchronizedSettings.Theme = Settings1.Default.theme;
                }
                SetTheme();
                Logger.Log("Theme changed to: " + theme_names[comboBox_theme.SelectedIndex], Logger.LogTypes.Info);
                ColorsAndThemeChanged?.Invoke(this, new EventArgs());
            }
        }

        private void checkBox_enable_create_beep_from_soundcard_CheckedChanged(object sender, EventArgs e)
        {
            if ((TemporarySettings.EligibilityOfCreateBeepFromSystemSpeaker.deviceType == TemporarySettings.EligibilityOfCreateBeepFromSystemSpeaker.DeviceType.Unknown ||
                (TemporarySettings.EligibilityOfCreateBeepFromSystemSpeaker.deviceType == TemporarySettings.EligibilityOfCreateBeepFromSystemSpeaker.DeviceType.CompactComputers &&
                TemporarySettings.EligibilityOfCreateBeepFromSystemSpeaker.havePCBeepSlider)) &&
                TemporarySettings.EligibilityOfCreateBeepFromSystemSpeaker.isSystemSpeakerPresent == true)
            {
                if (checkBox_enable_create_beep_from_soundcard.Checked == false)
                {
                    DisableCreateBeepFromSoundDeviceWarningOnCertainTypes warningForm = new DisableCreateBeepFromSoundDeviceWarningOnCertainTypes();
                    DisableSoundDeviceBeepWithWarning(warningForm);
                }
                else if (checkBox_enable_create_beep_from_soundcard.Checked == true)
                {
                    TemporarySettings.CreatingSounds.createBeepWithSoundDevice = true;
                    Logger.Log("Beep creation from sound card enabled.", Logger.LogTypes.Info);
                }
            }
            else if (TemporarySettings.EligibilityOfCreateBeepFromSystemSpeaker.isChipsetAffectedFromSystemSpeakerIssues)
            {
                if (checkBox_enable_create_beep_from_soundcard.Checked == false)
                {
                    DisableCreateBeepFromSoundDeviceWarningOnAffectedMotherboards warningForm = new DisableCreateBeepFromSoundDeviceWarningOnAffectedMotherboards();
                    DisableSoundDeviceBeepWithWarning(warningForm);
                }
                else if (checkBox_enable_create_beep_from_soundcard.Checked == true)
                {
                    TemporarySettings.CreatingSounds.createBeepWithSoundDevice = true;
                    Logger.Log("Beep creation from sound card enabled.", Logger.LogTypes.Info);
                }
            }
            else if (TemporarySettings.EligibilityOfCreateBeepFromSystemSpeaker.isSystemSpeakerPresent == false)
            {
                if (checkBox_enable_create_beep_from_soundcard.Checked == false)
                {
                    DisableCreateBeepFromSoundDeviceWarningOnComputersWithoutSystemSpeakerOutput warningForm = new DisableCreateBeepFromSoundDeviceWarningOnComputersWithoutSystemSpeakerOutput();
                    DisableSoundDeviceBeepWithWarning(warningForm);
                }
                else if (checkBox_enable_create_beep_from_soundcard.Checked == true)
                {
                    TemporarySettings.CreatingSounds.createBeepWithSoundDevice = true;
                    Logger.Log("Beep creation from sound card enabled.", Logger.LogTypes.Info);
                }
            }
            else
            {
                switch (checkBox_enable_create_beep_from_soundcard.Checked)
                {
                    case true:
                        TemporarySettings.CreatingSounds.createBeepWithSoundDevice = true;
                        Logger.Log("Beep creation from sound card enabled.", Logger.LogTypes.Info);
                        break;
                    case false:
                        TemporarySettings.CreatingSounds.createBeepWithSoundDevice = false;
                        Logger.Log("Beep creation from sound card disabled.", Logger.LogTypes.Info);
                        break;
                }
            }
        }

        /// <summary>
        /// Displays a warning dialog before disabling the 'Use Sound Device to Create Beep' feature, allowing the user
        /// to confirm or cancel the action.
        /// </summary>
        /// <remarks>If the user has previously chosen not to show the warning again, the feature remains
        /// enabled without prompting. The method updates the application settings based on the user's choice in the
        /// dialog.</remarks>
        /// <param name="form">The parent form used to display the warning dialog to the user. Cannot be null.</param>
        private void DisableSoundDeviceBeepWithWarning(Form form)
        {
            if (!Settings1.Default.dont_show_disable_create_beep_from_soundcard_warnings_again)
            {
                Logger.Log("User is trying to disable \"Use Sound Device to Create Beep\" feature in system that's a compact computer or unknown type of computer.", Logger.LogTypes.Warning);
                DialogResult result = form.ShowDialog();
                switch (result)
                {
                    case DialogResult.Yes:
                        TemporarySettings.CreatingSounds.createBeepWithSoundDevice = false;
                        Logger.Log("User chose to disable beep creation from sound card.", Logger.LogTypes.Info);
                        Logger.Log("Beep creation from sound card disabled.", Logger.LogTypes.Info);
                        break;
                    case DialogResult.No:
                        checkBox_enable_create_beep_from_soundcard.Checked = true;
                        TemporarySettings.CreatingSounds.createBeepWithSoundDevice = true;
                        Logger.Log("User chose to keep beep creation from sound card enabled.", Logger.LogTypes.Info);
                        Logger.Log("Beep creation from sound card enabled.", Logger.LogTypes.Info);
                        break;
                }
            }
            else
            {
                TemporarySettings.CreatingSounds.createBeepWithSoundDevice = false;
                Logger.Log("Beep creation from sound card enabled.", Logger.LogTypes.Info);
            }
        }

        /// <summary>
        /// Plays the opening notes of Beethoven's "Für Elise" using the system speaker.
        /// </summary>
        /// <remarks>This method produces audible tones through the system speaker and may not be
        /// supported on all platforms. The method is intended for demonstration or entertainment purposes and does not
        /// provide playback controls or error handling.</remarks>
        private void PlayFurElise()
        {
            int[][] melody = new int[][]
            {
                new int[] { 659, 300 }, // E5
                new int[] { 622, 300 }, // D#5
                new int[] { 659, 300 }, // E5
                new int[] { 622, 300 }, // D#5
                new int[] { 659, 300 }, // E5
                new int[] { 494, 300 }, // B4
                new int[] { 587, 300 }, // D5
                new int[] { 523, 300 }, // C5
                new int[] { 440, 600 }, // A4
            };

            foreach (int[] note in melody)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(note[0], note[1]);
            }
        }

        /// <summary>
        /// Plays the main theme melody from the game Tetris using system speaker beeps.
        /// </summary>
        /// <remarks>This method produces audible tones through the system speaker. It is intended for use
        /// in environments where system beeps are supported. No sound will be produced if the system speaker is
        /// unavailable or disabled.</remarks>
        private void PlayTetrisTheme()
        {
            int[][] melody = new int[][]
            {
                new int[] { 659, 300 }, // E5
                new int[] { 494, 300 }, // B4
                new int[] { 523, 300 }, // C5
                new int[] { 587, 300 }, // D5
                new int[] { 523, 300 }, // C5
                new int[] { 494, 300 }, // B4
                new int[] { 440, 300 }, // A4
                new int[] { 440, 300 }, // A4
            };

            foreach (int[] note in melody)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(note[0], note[1]);
            }
        }

        /// <summary>
        /// Plays the main theme melody from the Super Mario Bros. video game using system speaker beeps.
        /// </summary>
        /// <remarks>This method produces audible tones through the system speaker. The melody is played
        /// synchronously and may block the calling thread until playback is complete.</remarks>
        private void PlaySuperMarioTheme()
        {
            int[][] melody = new int[][]
            {
                new int[] { 660, 100 }, // E5
                new int[] { 660, 100 }, // E5
                new int[] { 660, 100 }, // E5
                new int[] { 510, 100 }, // B4
                new int[] { 660, 100 }, // E5
                new int[] { 770, 100 }, // G5
                new int[] { 380, 100 }, // G4
            };

            foreach (int[] note in melody)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(note[0], note[1]);
            }
        }

        /// <summary>
        /// Plays the main melody of Pachelbel's Canon in D using system speaker beeps.
        /// </summary>
        /// <remarks>This method produces audible tones through the system speaker. It is intended for
        /// demonstration or entertainment purposes and does not provide playback control or error handling.</remarks>
        private void PlayCanonInD()
        {
            int[][] melody = new int[][]
            {
                new int[] { 293, 500 }, // D4
                new int[] { 329, 500 }, // E4
                new int[] { 349, 500 }, // F4
                new int[] { 392, 500 }, // G4
                new int[] { 440, 500 }, // A4
                new int[] { 392, 500 }, // G4
                new int[] { 349, 500 }, // F4
                new int[] { 329, 500 }  // E4
            };

            foreach (int[] note in melody)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(note[0], note[1]);
            }
        }

        /// <summary>
        /// Plays the opening phrase of "The Entertainer" using system speaker beeps.
        /// </summary>
        /// <remarks>This method produces audible tones through the system speaker. The melody is played
        /// synchronously; the method blocks until all notes have finished playing. Ensure that the system speaker is
        /// available and enabled for the beeps to be audible.</remarks>
        private void PlayTheEntertainer()
        {
            int[][] melody = new int[][]
            {
                new int[] { 392, 300 }, // G4
                new int[] { 440, 300 }, // A4
                new int[] { 392, 300 }, // G4
                new int[] { 349, 300 }, // F4
                new int[] { 329, 300 }, // E4
                new int[] { 349, 300 }, // F4
                new int[] { 392, 600 }  // G4
            };

            foreach (int[] note in melody)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(note[0], note[1]);
            }
        }

        /// <summary>
        /// Plays the melody of "Minuet in G" using the system speaker.
        /// </summary>
        /// <remarks>This method plays a short sequence of notes corresponding to the opening phrase of
        /// "Minuet in G" by Johann Sebastian Bach. The melody is rendered using the system speaker and may not be
        /// audible on all hardware configurations.</remarks>
        private void PlayMinuetInG()
        {
            int[][] melody = new int[][]
            {
                new int[] { 392, 500 }, // G4
                new int[] { 440, 500 }, // A4
                new int[] { 392, 500 }, // G4
                new int[] { 349, 500 }, // F4
                new int[] { 329, 500 }, // E4
                new int[] { 349, 500 }, // F4
                new int[] { 392, 1000 }  // G4
            };

            foreach (int[] note in melody)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(note[0], note[1]);
            }
        }

        /// <summary>
        /// Plays the melody of "Greensleeves" using system speaker beeps.
        /// </summary>
        /// <remarks>This method plays a fixed sequence of notes corresponding to the melody. The playback
        /// uses the system speaker and may not be supported on all platforms or hardware configurations.</remarks>
        private void PlayGreensleeves()
        {
            int[][] melody = new int[][]
            {
                new int[] { 440, 500 }, // A4
                new int[] { 392, 500 }, // G4
                new int[] { 349, 500 }, // F4
                new int[] { 392, 500 }, // G4
                new int[] { 440, 500 }, // A4
                new int[] { 349, 500 }, // F4
                new int[] { 392, 1000 }  // G4
            };

            foreach (int[] note in melody)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(note[0], note[1]);
            }
        }

        /// <summary>
        /// Plays the melody of "Row, Row, Row Your Boat" using system speaker beeps.
        /// </summary>
        /// <remarks>This method plays a fixed sequence of notes corresponding to the melody. The playback
        /// uses the system speaker and may not be supported on all platforms or hardware configurations.</remarks>
        private void PlayRowRowRowYourBoat()
        {
            int[][] melody = new int[][]
            {
                new int[] { 392, 500 }, // G4
                new int[] { 440, 500 }, // A4
                new int[] { 392, 500 }, // G4
                new int[] { 349, 500 }, // F4
                new int[] { 329, 500 }, // E4
                new int[] { 349, 500 }, // F4
                new int[] { 392, 1000 }  // G4
            };

            foreach (int[] note in melody)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(note[0], note[1]);
            }
        }

        /// <summary>
        /// Plays the melody of the song "Jingle Bells" using system speaker beeps.
        /// </summary>
        /// <remarks>This method plays a sequence of tones corresponding to the main theme of "Jingle
        /// Bells" through the system speaker. The method is intended for simple audio feedback and does not support
        /// advanced playback features or audio output devices beyond the system speaker.</remarks>
        private void PlayJingleBells()
        {
            int[][] melody = new int[][]
            {
                new int[] { 392, 500 }, // G4
                new int[] { 392, 500 }, // G4
                new int[] { 392, 1000 }, // G4
                new int[] { 392, 500 }, // G4
                new int[] { 392, 500 }, // G4
                new int[] { 392, 1000 }, // G4
                new int[] { 392, 500 }, // G4
                new int[] { 494, 500 }, // B4
                new int[] { 261, 500 }, // C5
                new int[] { 329, 500 }, // E5
                new int[] { 392, 1000 }  // G4
            };

            foreach (int[] note in melody)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(note[0], note[1]);
            }
        }

        /// <summary>
        /// Plays the melody of "Mary Had a Little Lamb" using system speaker beeps.
        /// </summary>
        /// <remarks>This method plays a sequence of tones corresponding to the notes of the song "Mary
        /// Had a Little Lamb". Each note is played using the system speaker and may not be audible on all hardware or
        /// operating systems. The method does not block or return any value.</remarks>
        private void PlayMaryHadALittleLamb()
        {
            int[][] melody = new int[][]
            {
                new int[] { 392, 500 }, // G4
                new int[] { 329, 500 }, // E4
                new int[] { 293, 500 }, // D4
                new int[] { 329, 500 }, // E4
                new int[] { 392, 500 }, // G4
                new int[] { 392, 500 }, // G4
                new int[] { 392, 1000 }, // G4
                new int[] { 329, 500 }, // E4
                new int[] { 329, 500 }, // E4
                new int[] { 329, 1000 }, // E4
                new int[] { 392, 500 }, // G4
                new int[] { 440, 500 }, // A4
                new int[] { 440, 1000 }  // A4
            };

            foreach (int[] note in melody)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(note[0], note[1]);
            }
        }

        /// <summary>
        /// Plays the melody of "Ode to Joy" using the system speaker.
        /// </summary>
        /// <remarks>This method plays a sequence of notes corresponding to the main theme of Beethoven's
        /// "Ode to Joy". The playback uses the system speaker and may not be available or audible on all
        /// systems.</remarks>
        private void PlayOdeToJoy()
        {
            int[][] melody = new int[][]
            {
                new int[] { 392, 500 }, // G4
                new int[] { 392, 500 }, // G4
                new int[] { 440, 500 }, // A4
                new int[] { 392, 500 }, // G4
                new int[] { 349, 500 }, // F4
                new int[] { 329, 500 }, // E4
                new int[] { 293, 500 }, // D4
                new int[] { 261, 500 }, // C4
                new int[] { 293, 500 }, // D4
                new int[] { 329, 500 }, // E4
                new int[] { 349, 500 }, // F4
                new int[] { 392, 500 }, // G4
                new int[] { 392, 500 }, // G4
                new int[] { 392, 500 }, // G4
                new int[] { 392, 500 }  // G4
            };

            foreach (int[] note in melody)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(note[0], note[1]);
            }
        }

        /// <summary>
        /// Plays the melody of "Yankee Doodle" using the system speaker.
        /// </summary>
        /// <remarks>This method plays a sequence of notes corresponding to the main theme of "Yankee
        /// Doodle" by invoking the system speaker for each note. The method is intended for use in environments where
        /// system speaker output is supported.</remarks>
        private void PlayYankeeDoodle()
        {
            int[][] melody = new int[][]
            {
                new int[] { 392, 500 }, // G4
                new int[] { 440, 500 }, // A4
                new int[] { 392, 500 }, // G4
                new int[] { 349, 500 }, // F4
                new int[] { 329, 500 }, // E4
                new int[] { 293, 500 }, // D4
                new int[] { 261, 500 }, // C4
                new int[] { 293, 500 }, // D4
                new int[] { 329, 500 }, // E4
                new int[] { 349, 500 }, // F4
                new int[] { 392, 500 }, // G4
                new int[] { 392, 500 }, // G4
                new int[] { 392, 500 }, // G4
                new int[] { 392, 500 }  // G4
            };

            foreach (int[] note in melody)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(note[0], note[1]);
            }
        }

        /// <summary>
        /// Plays the melody of "Frère Jacques" using system speaker beeps.
        /// </summary>
        /// <remarks>Each note of the melody is played sequentially through the system speaker. This
        /// method does not provide audio output on systems where the system beep is unavailable or disabled.</remarks>
        private void PlayFrereJacques()
        {
            int[][] melody = new int[][]
            {
                new int[] { 261, 500 }, // C4
                new int[] { 293, 500 }, // D4
                new int[] { 329, 500 }, // E4
                new int[] { 261, 500 }, // C4
                new int[] { 261, 500 }, // C4
                new int[] { 293, 500 }, // D4
                new int[] { 329, 500 }, // E4
                new int[] { 261, 500 }, // C4
                new int[] { 329, 500 }, // E4
                new int[] { 349, 500 }, // F4
                new int[] { 392, 500 }, // G4
                new int[] { 329, 500 }, // E4
                new int[] { 349, 500 }, // F4
                new int[] { 392, 500 }, // G4
                new int[] { 392, 500 }, // G4
                new int[] { 440, 500 }, // A4
                new int[] { 392, 500 }, // G4
                new int[] { 349, 500 }, // F4
                new int[] { 329, 500 }, // E4
                new int[] { 261, 500 }, // C4
                new int[] { 392, 500 }, // G4
                new int[] { 440, 500 }, // A4
                new int[] { 392, 500 }, // G4
                new int[] { 349, 500 }, // F4
                new int[] { 329, 500 }, // E4
                new int[] { 261, 500 }  // C4
            };

            foreach (int[] note in melody)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(note[0], note[1]);
            }
        }

        /// <summary>
        /// Plays a C minor chord using the system speaker.
        /// </summary>
        /// <remarks>This method plays the notes C4, D#4, and G4 sequentially, each for 500 milliseconds,
        /// through the system speaker. The method is intended for simple audio feedback and does not support polyphonic
        /// playback.</remarks>
        private void PlayMinorChord()
        {
            int[] frequencies = { 261, 311, 392 }; // C4, D#4, G4
            foreach (int freq in frequencies)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(freq, 500); // 500 ms for each note
            }
        }

        /// <summary>
        /// Plays the notes of a C major chord sequentially using the system speaker.
        /// </summary>
        /// <remarks>Each note of the chord (C4, E4, G4) is played for 500 milliseconds in sequence. This
        /// method uses the system speaker and may not produce sound on all hardware configurations.</remarks>
        private void PlayMajorChord()
        {
            int[] frequencies = { 261, 329, 392 }; // C4, E4, G4
            foreach (int freq in frequencies)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(freq, 500); // 500 ms for each note
            }
        }

        /// <summary>
        /// Plays a sequence of beeps with descending frequencies using the system speaker.
        /// </summary>
        /// <remarks>Each beep decreases in pitch, starting from a higher frequency and ending at a lower
        /// frequency. This method is typically used to provide audible feedback or alerts to the user.</remarks>
        private void PlayDescendingBeeps()
        {
            for (int freq = 2000; freq >= 200; freq -= 200)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(freq, 500); // 500 ms for each frequency
            }
        }

        /// <summary>
        /// Plays a sequence of beeps with ascending frequencies using the system speaker.
        /// </summary>
        /// <remarks>Each beep increases in frequency from 200 Hz to 2000 Hz in 200 Hz increments, with
        /// each tone lasting 500 milliseconds. This method can be used to provide audible feedback or notifications
        /// that indicate progression or escalation.</remarks>
        private void PlayAscendingBeeps()
        {
            for (int freq = 200; freq <= 2000; freq += 200)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(freq, 500); // 500 ms for each frequency
            }
        }

        /// <summary>
        /// Plays a sequence of beeps with random frequencies and durations using the system speaker.
        /// </summary>
        /// <remarks>This method plays ten beeps, each with a randomly selected frequency between 200 Hz
        /// and 2000 Hz and a duration between 100 ms and 1000 ms. The beeps are played in succession and may block the
        /// calling thread until all beeps have finished playing.</remarks>
        private void PlayRandomBeeps()
        {
            Random rnd = new Random();
            for (int i = 0; i < 10; i++)
            {
                int frequency = rnd.Next(200, 2000); // Random frequency between 200 Hz and 2000 Hz
                int duration = rnd.Next(100, 1000); // Random duration between 100 ms and 1000 ms
                NotePlayer.PlayOnlySystemSpeakerBeep(frequency, duration);
            }
        }

        /// <summary>
        /// Plays the "Happy Birthday" melody using the system speaker.
        /// </summary>
        /// <remarks>This method plays a simple version of the "Happy Birthday" tune by emitting a
        /// sequence of beeps through the system speaker. The method is intended for environments where audio output is
        /// available via the system beep functionality. No sound will be produced if the system speaker is unavailable
        /// or disabled.</remarks>
        private void PlayHappyBirthday()
        {
            int[][] melody = new int[][]
            {
                new int[] { 264, 125 }, // C4
                new int[] { 264, 125 }, // C4
                new int[] { 297, 250 }, // D4
                new int[] { 264, 250 }, // C4
                new int[] { 352, 250 }, // F4
                new int[] { 330, 500 }, // E4
                new int[] { 264, 125 }, // C4
                new int[] { 264, 125 }, // C4
                new int[] { 297, 250 }, // D4
                new int[] { 264, 250 }, // C4
                new int[] { 396, 250 }, // G4
                new int[] { 352, 500 }  // F4
            };

            foreach (int[] note in melody)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(note[0], note[1]);
            }
        }

        /// <summary>
        /// Plays the opening motif of Beethoven's Fifth Symphony using system speaker beeps.
        /// </summary>
        /// <remarks>This method plays a fixed sequence of notes corresponding to the recognizable
        /// "short-short-short-long" motif. The method uses the system speaker and may not produce sound on all hardware
        /// or operating systems.</remarks>
        private void PlayBeethovenFifth()
        {
            int[][] melody = new int[][]
            {
                new int[] { 523, 250 }, // C5
                new int[] { 523, 250 }, // C5
                new int[] { 523, 250 }, // C5
                new int[] { 415, 1000 }, // G#4
                new int[] { 466, 250 }, // A#4
                new int[] { 466, 250 }, // A#4
                new int[] { 466, 250 }, // A#4
                new int[] { 349, 1000 }  // F4
            };

            foreach (int[] note in melody)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(note[0], note[1]);
            }
        }

        /// <summary>
        /// Plays the melody of "Twinkle, Twinkle, Little Star" using system speaker beeps.
        /// </summary>
        /// <remarks>This method plays a fixed sequence of notes corresponding to the main theme of the
        /// song. The method does not return until the entire melody has finished playing. The output is limited to the
        /// capabilities of the system speaker and may not be available on all platforms.</remarks>
        private void PlayTwinkleTwinkle()
        {
            int[][] melody = new int[][]
            {
                new int[] { 261, 500 }, // C4
                new int[] { 261, 500 }, // C4
                new int[] { 392, 500 }, // G4
                new int[] { 392, 500 }, // G4
                new int[] { 440, 500 }, // A4
                new int[] { 440, 500 }, // A4
                new int[] { 392, 1000 }, // G4
                new int[] { 349, 500 }, // F4
                new int[] { 349, 500 }, // F4
                new int[] { 329, 500 }, // E4
                new int[] { 329, 500 }, // E4
                new int[] { 293, 500 }, // D4
                new int[] { 293, 500 }, // D4
                new int[] { 261, 1000 }  // C4
            };

            foreach (int[] note in melody)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(note[0], note[1]);
            }
        }

        /// <summary>
        /// Plays a simple sequence of three beeps with increasing frequencies using the system speaker.
        /// </summary>
        /// <remarks>This method plays three distinct beeps at frequencies of 1000 Hz, 1500 Hz, and 2000 Hz,
        /// each lasting for 500 milliseconds. The beeps are played sequentially through the system speaker and may not
        /// be audible on all hardware configurations.</remarks>
        private void PlaySimpleBeepSequence()
        {
            NotePlayer.PlayOnlySystemSpeakerBeep(1000, 500); // Frequency: 1000 Hz, Duration: 500 ms
            NotePlayer.PlayOnlySystemSpeakerBeep(1500, 500); // Frequency: 1500 Hz, Duration: 500 ms
            NotePlayer.PlayOnlySystemSpeakerBeep(2000, 500); // Frequency: 2000 Hz, Duration: 500 ms
        }

        /// <summary>
        /// Plays a C major scale using the system speaker.
        /// </summary>
        /// <remarks>This method plays the notes of the C major scale (C4 to C5) sequentially,
        /// each for 500 milliseconds. The playback is done through the system speaker and may not be
        /// supported on all platforms or hardware configurations.</remarks>
        private void PlayScale()
        {
            int[] frequencies = { 261, 293, 329, 349, 392, 440, 493, 523 }; // C4 to C5
            foreach (int freq in frequencies)
            {
                NotePlayer.PlayOnlySystemSpeakerBeep(freq, 500); // 500ms for each note
            }
        }

        private void first_octave_color_change_Click(object sender, EventArgs e)
        {
            colorDialog1.Color = Settings1.Default.first_octave_color;
            DialogResult result = colorDialog1.ShowDialog();
            if (colorDialog1.Color != null && result == DialogResult.OK)
            {
                first_octave_color.BackColor = colorDialog1.Color;
                Settings1.Default.first_octave_color = colorDialog1.Color;
                Settings1.Default.Save();
                ColorsAndThemeChanged?.Invoke(this, new EventArgs());
                Logger.Log("First octave color changed to: " + colorDialog1.Color.ToString(), Logger.LogTypes.Info);
            }
        }

        private void second_octave_color_change_Click(object sender, EventArgs e)
        {
            colorDialog1.Color = Settings1.Default.second_octave_color;
            DialogResult result = colorDialog1.ShowDialog();
            if (colorDialog1.Color != null && result == DialogResult.OK)
            {
                second_octave_color.BackColor = colorDialog1.Color;
                Settings1.Default.second_octave_color = colorDialog1.Color;
                Settings1.Default.Save();
                ColorsAndThemeChanged?.Invoke(this, new EventArgs());
                Logger.Log("Second octave color changed to: " + colorDialog1.Color.ToString(), Logger.LogTypes.Info);
            }
        }

        private void third_octave_color_change_Click(object sender, EventArgs e)
        {
            colorDialog1.Color = Settings1.Default.third_octave_color;
            DialogResult result = colorDialog1.ShowDialog();
            if (colorDialog1.Color != null && result == DialogResult.OK)
            {
                third_octave_color.BackColor = colorDialog1.Color;
                Settings1.Default.third_octave_color = colorDialog1.Color;
                Settings1.Default.Save();
                ColorsAndThemeChanged?.Invoke(this, new EventArgs());
                Logger.Log("Third octave color changed to: " + colorDialog1.Color.ToString(), Logger.LogTypes.Info);
            }
        }

        private void blank_line_color_change_Click(object sender, EventArgs e)
        {
            colorDialog1.Color = Settings1.Default.blank_line_color;
            DialogResult result = colorDialog1.ShowDialog();
            if (colorDialog1.Color != null && result == DialogResult.OK)
            {
                blank_line_color.BackColor = colorDialog1.Color;
                Settings1.Default.blank_line_color = colorDialog1.Color;
                Settings1.Default.Save();
                ColorsAndThemeChanged?.Invoke(this, new EventArgs());
                Logger.Log("Blank line color changed to: " + colorDialog1.Color.ToString(), Logger.LogTypes.Info);
            }
        }

        private void clear_notes_color_change_Click(object sender, EventArgs e)
        {
            colorDialog1.Color = Settings1.Default.clear_notes_color;
            DialogResult result = colorDialog1.ShowDialog();
            if (colorDialog1.Color != null && result == DialogResult.OK)
            {
                clear_notes_color.BackColor = colorDialog1.Color;
                Settings1.Default.clear_notes_color = colorDialog1.Color;
                Settings1.Default.Save();
                ColorsAndThemeChanged?.Invoke(this, new EventArgs());
                Logger.Log("Clear notes color changed to: " + colorDialog1.Color.ToString(), Logger.LogTypes.Info);
            }
        }

        private void unseelct_line_color_change_Click(object sender, EventArgs e)
        {
            colorDialog1.Color = Settings1.Default.unselect_line_color;
            DialogResult result = colorDialog1.ShowDialog();
            if (colorDialog1.Color != null && result == DialogResult.OK)
            {
                unselect_line_color.BackColor = colorDialog1.Color;
                Settings1.Default.unselect_line_color = colorDialog1.Color;
                Settings1.Default.Save();
                ColorsAndThemeChanged?.Invoke(this, new EventArgs());
                Logger.Log("Unselect line color changed to: " + colorDialog1.Color.ToString(), Logger.LogTypes.Info);
            }
        }

        private void erase_whole_line_color_change_Click(object sender, EventArgs e)
        {
            colorDialog1.Color = Settings1.Default.erase_whole_line_color;
            DialogResult result = colorDialog1.ShowDialog();
            if (colorDialog1.Color != null && result == DialogResult.OK)
            {
                erase_whole_line_color.BackColor = colorDialog1.Color;
                Settings1.Default.erase_whole_line_color = colorDialog1.Color;
                Settings1.Default.Save();
                ColorsAndThemeChanged?.Invoke(this, new EventArgs());
                Logger.Log("Erase whole line color changed to: " + colorDialog1.Color.ToString(), Logger.LogTypes.Info);
            }
        }

        private void playback_buttons_color_change_Click(object sender, EventArgs e)
        {
            colorDialog1.Color = Settings1.Default.playback_buttons_color;
            DialogResult result = colorDialog1.ShowDialog();
            if (colorDialog1.Color != null && result == DialogResult.OK)
            {
                playback_buttons_color.BackColor = colorDialog1.Color;
                Settings1.Default.playback_buttons_color = colorDialog1.Color;
                Settings1.Default.Save();
                ColorsAndThemeChanged?.Invoke(this, new EventArgs());
                Logger.Log("Playback buttons color changed to: " + colorDialog1.Color.ToString(), Logger.LogTypes.Info);
            }
        }

        private void metronome_color_change_Click(object sender, EventArgs e)
        {
            colorDialog1.Color = Settings1.Default.metronome_color;
            DialogResult result = colorDialog1.ShowDialog();
            if (colorDialog1.Color != null && result == DialogResult.OK)
            {
                metronome_color.BackColor = colorDialog1.Color;
                Settings1.Default.metronome_color = colorDialog1.Color;
                Settings1.Default.Save();
                ColorsAndThemeChanged?.Invoke(this, new EventArgs());
                Logger.Log("Metronome color changed to: " + colorDialog1.Color.ToString(), Logger.LogTypes.Info);
            }
        }

        private void beep_indicator_color_change_Click(object sender, EventArgs e)
        {
            colorDialog1.Color = Settings1.Default.beep_indicator_color;
            DialogResult result = colorDialog1.ShowDialog();
            if (colorDialog1.Color != null && result == DialogResult.OK)
            {
                beep_indicator_color.BackColor = colorDialog1.Color;
                Settings1.Default.beep_indicator_color = colorDialog1.Color;
                Settings1.Default.Save();
                ColorsAndThemeChanged?.Invoke(this, new EventArgs());
                Logger.Log("Beep indicator color changed to: " + colorDialog1.Color.ToString(), Logger.LogTypes.Info);
            }
        }

        private void note_indicator_color_change_Click(object sender, EventArgs e)
        {
            colorDialog1.Color = Settings1.Default.note_indicator_color;
            DialogResult result = colorDialog1.ShowDialog();
            if (colorDialog1.Color != null && result == DialogResult.OK)
            {
                note_indicator_color.BackColor = colorDialog1.Color;
                Settings1.Default.note_indicator_color = colorDialog1.Color;
                Settings1.Default.Save();
                ColorsAndThemeChanged?.Invoke(this, new EventArgs());
                Logger.Log("Note indicator color changed to: " + colorDialog1.Color.ToString(), Logger.LogTypes.Info);
            }
        }

        private void reset_appearance_settings_Click(object sender, EventArgs e) // Reset to default values
        {
            first_octave_color.BackColor = Settings1.Default.first_octave_color = Color.FromArgb(255, 224, 192);
            second_octave_color.BackColor = Settings1.Default.second_octave_color = Color.FromArgb(192, 192, 255);
            third_octave_color.BackColor = Settings1.Default.third_octave_color = Color.FromArgb(192, 255, 192);
            blank_line_color.BackColor = Settings1.Default.blank_line_color = Color.FromArgb(255, 224, 192);
            clear_notes_color.BackColor = Settings1.Default.clear_notes_color = Color.FromArgb(128, 128, 255);
            unselect_line_color.BackColor = Settings1.Default.unselect_line_color = Color.FromArgb(128, 255, 255);
            erase_whole_line_color.BackColor = Settings1.Default.erase_whole_line_color = Color.FromArgb(255, 128, 128);
            playback_buttons_color.BackColor = Settings1.Default.playback_buttons_color = Color.FromArgb(128, 255, 128);
            metronome_color.BackColor = Settings1.Default.metronome_color = Color.FromArgb(192, 255, 192);
            beep_indicator_color.BackColor = Settings1.Default.beep_indicator_color = Color.Red;
            note_indicator_color.BackColor = Settings1.Default.note_indicator_color = Color.Red;
            markup_color.BackColor = Settings1.Default.markup_color = Color.LightBlue;
            window_border_color.BackColor = Settings1.Default.window_border_color = Color.DeepSkyBlue;
            Settings1.Default.lyricsSize = 32;
            numericUpDownLyricsSize.Value = 32;
            comboBox1.SelectedIndex = 0;
            Settings1.Default.Save();
            SynchronizedSettings synchronizedSettings = new SynchronizedSettings();
            synchronizedSettings.BorderColor = Color.DeepSkyBlue;
            ColorsAndThemeChanged?.Invoke(this, new EventArgs());
            UIHelper.ApplyPreferredWindowColorToAllForms();
            Logger.Log("Appearance settings reset to default values.", Logger.LogTypes.Info);
        }

        /// <summary>
        /// Refreshes the list of available MIDI input devices and updates the related user interface controls to
        /// reflect the current device state.
        /// </summary>
        /// <remarks>This method should be called whenever the set of connected MIDI input devices may
        /// have changed, such as after connecting or disconnecting a device. The enabled state of related controls is
        /// updated based on device availability.</remarks>
        private void RefreshMidiInputDevices()
        {
            comboBox_midi_input_devices.Items.Clear();
            for (int device = 0; device < MidiIn.NumberOfDevices; device++)
            {
                string deviceName = MidiIn.DeviceInfo(device).ProductName;
                comboBox_midi_input_devices.Items.Add(deviceName);
            }
            if (comboBox_midi_input_devices.Items.Count > 0)
            {
                label_midi_input_device.Enabled = true;
                comboBox_midi_input_devices.SelectedIndex = TemporarySettings.MIDIDevices.MIDIInputDevice;
                comboBox_midi_input_devices.Enabled = true;
                checkBox_use_midi_input.Enabled = true;
            }
            else
            {
                label_midi_input_device.Enabled = false;
                comboBox_midi_input_devices.Enabled = false;
                checkBox_use_midi_input.Enabled = false;
                checkBox_use_midi_input.Checked = false;
            }
            Logger.Log("MIDI input devices refreshed.", Logger.LogTypes.Info);
        }

        /// <summary>
        /// Refreshes the list of available MIDI output devices and updates the related user interface controls to
        /// </summary>
        /// <remarks>This method should be called whenever the set of connected MIDI output devices may
        /// have changed, such as after connecting or disconnecting a device. The enabled state of related controls is
        /// updated based on device availability.</remarks>
        private void RefreshMidiOutputDevices()
        {
            comboBox_midi_output_devices.Items.Clear();
            for (int device = 0; device < MidiOut.NumberOfDevices; device++)
            {
                string deviceName = MidiOut.DeviceInfo(device).ProductName;
                comboBox_midi_output_devices.Items.Add(deviceName);
            }
            if (comboBox_midi_output_devices.Items.Count > 0)
            {
                label_midi_output_device.Enabled = true;
                if (TemporarySettings.MIDIDevices.MIDIOutputDevice >= 0 && TemporarySettings.MIDIDevices.MIDIOutputDevice < comboBox_midi_output_devices.Items.Count)
                {
                    comboBox_midi_output_devices.SelectedIndex = TemporarySettings.MIDIDevices.MIDIOutputDevice;
                    comboBox_midi_output_devices.Enabled = true;
                    checkBox_use_midi_output.Enabled = true;
                }
                else if (TemporarySettings.MIDIDevices.MIDIOutputDevice >= 0)
                {
                    comboBox_midi_output_devices.SelectedIndex = 0;
                    comboBox_midi_output_devices.Enabled = true;
                    checkBox_use_midi_output.Enabled = true;
                }
                else
                {
                    comboBox_midi_output_devices.SelectedIndex = -1; // Or handle the invalid case appropriately
                }
                label_channel.Enabled = true;
                comboBox_midi_output_channel.SelectedIndex = TemporarySettings.MIDIDevices.MIDIOutputDeviceChannel;
                comboBox_midi_output_channel.Enabled = true;
                if (TemporarySettings.MIDIDevices.MIDIOutputDeviceChannel != 9)
                {
                    label_instrument.Enabled = true;
                    comboBox_midi_output_instrument.SelectedIndex = TemporarySettings.MIDIDevices.MIDIOutputInstrument;
                    comboBox_midi_output_instrument.Enabled = true;
                }
                else
                {
                    label_instrument.Enabled = false;
                    comboBox_midi_output_instrument.Enabled = false;
                    comboBox_midi_output_instrument.SelectedIndex = -1; // Deselect instrument
                }
            }
            else
            {
                comboBox_midi_output_channel.SelectedIndex = -1;
                comboBox_midi_output_instrument.SelectedIndex = -1;
                label_midi_output_device.Enabled = false;
                comboBox_midi_output_devices.Enabled = false;
                checkBox_use_midi_output.Enabled = false;
                checkBox_use_midi_output.Checked = false;
                label_channel.Enabled = false;
                comboBox_midi_output_channel.Enabled = false;
                label_instrument.Enabled = false;
                comboBox_midi_output_instrument.Enabled = false;
            }
            Logger.Log("MIDI output devices refreshed.", Logger.LogTypes.Info);
        }

        private void refresh_midi_input_button_Click(object sender, EventArgs e)
        {
            RefreshMidiInputDevices();
        }

        private void refresh_midi_output_button_Click(object sender, EventArgs e)
        {
            RefreshMidiOutputDevices();
        }

        private void soundcard_beep_waveform_selection(object sender, EventArgs e)
        {
            if (radioButton_square.Checked == true)
            {
                TemporarySettings.CreatingSounds.soundDeviceBeepWaveform = TemporarySettings.CreatingSounds.SoundDeviceBeepWaveform.Square;
                SoundRenderingEngine.WaveSynthEngine.SquareWave(0, 0, false); // Dummy beep for prevent unintended delay just before playing the beep
                Logger.Log("Square waveform selected.", Logger.LogTypes.Info);
            }
            else if (radioButton_sine.Checked == true)
            {
                TemporarySettings.CreatingSounds.soundDeviceBeepWaveform = TemporarySettings.CreatingSounds.SoundDeviceBeepWaveform.Sine;
                SoundRenderingEngine.WaveSynthEngine.SineWave(0, 0, false); // Dummy beep for prevent unintended delay just before playing the beep
                Logger.Log("Sine waveform selected.", Logger.LogTypes.Info);
            }
            else if (radioButton_triangle.Checked == true)
            {
                TemporarySettings.CreatingSounds.soundDeviceBeepWaveform = TemporarySettings.CreatingSounds.SoundDeviceBeepWaveform.Triangle;
                SoundRenderingEngine.WaveSynthEngine.TriangleWave(0, 0, false); // Dummy beep for prevent unintended delay just before playing the beep
                Logger.Log("Triangle waveform selected.", Logger.LogTypes.Info);
            }
            else if (radioButton_noise.Checked == true)
            {
                TemporarySettings.CreatingSounds.soundDeviceBeepWaveform = TemporarySettings.CreatingSounds.SoundDeviceBeepWaveform.Noise;
                SoundRenderingEngine.WaveSynthEngine.PlayFilteredNoise(1, 0, false); // Dummy beep for prevent unintended delay just before playing the beep
                Logger.Log("Noise waveform selected.", Logger.LogTypes.Info);
            }
        }

        private void checkBox_use_midi_output_CheckedChanged(object sender, EventArgs e)
        {
            if (checkBox_use_midi_output.Checked == true)
            {
                TemporarySettings.MIDIDevices.useMIDIoutput = true;
                Logger.Log("MIDI output device enabled", Logger.LogTypes.Info);
            }
            else
            {
                TemporarySettings.MIDIDevices.useMIDIoutput = false;
                Logger.Log("MIDI output device disabled", Logger.LogTypes.Info);
            }
        }

        private void comboBox_midi_output_devices_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBox_midi_output_devices.SelectedIndex < 0)
            {
                return; // No device selected or deselected due to no available devices
            }
            TemporarySettings.MIDIDevices.MIDIOutputDevice = comboBox_midi_output_devices.SelectedIndex;
            MIDIIOUtils.ChangeOutputDevice(TemporarySettings.MIDIDevices.MIDIOutputDevice);
            Logger.Log("MIDI output device selected: " + comboBox_midi_output_devices.SelectedItem.ToString(), Logger.LogTypes.Info);
        }

        private void comboBox_midi_output_channel_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBox_midi_output_channel.SelectedIndex < 0)
            {
                return; // No channel selected or deselected due to no available devices
            }
            TemporarySettings.MIDIDevices.MIDIOutputDeviceChannel = comboBox_midi_output_channel.SelectedIndex;
            Logger.Log("MIDI output channel selected: Channel " + ((comboBox_midi_output_channel.SelectedIndex + 1) != 10 ?
                (comboBox_midi_output_channel.SelectedIndex + 1).ToString() :
                (comboBox_midi_output_channel.SelectedIndex + 1).ToString() + " (Percussion)"),
                Logger.LogTypes.Info); // +1 to convert zero-based index to one-based channel number while logging
            if (TemporarySettings.MIDIDevices.MIDIOutputDeviceChannel == 9) // Percussion  channel
            {
                label_instrument.Enabled = false; // Disable the label
                comboBox_midi_output_instrument.Enabled = false; // Disable instrument selection
                comboBox_midi_output_instrument.SelectedIndex = -1; // Deselect instrument
                Logger.Log("Percussion or sound effects channel selected; instrument selection disabled.", Logger.LogTypes.Info);
            }
            else
            {
                label_instrument.Enabled = true; // Enable the label
                comboBox_midi_output_instrument.SelectedIndex = TemporarySettings.MIDIDevices.MIDIOutputInstrument;
                comboBox_midi_output_instrument.Enabled = true; // Enable instrument selection
            }
        }

        private void comboBox_midi_output_instrument_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBox_midi_output_instrument.SelectedIndex < 0)
            {
                return; // No instrument selected or deselected by percussion channel or no available devices
            }
            TemporarySettings.MIDIDevices.MIDIOutputInstrument = comboBox_midi_output_instrument.SelectedIndex;
            MIDIIOUtils.ChangeInstrument(MIDIIOUtils._midiOut, TemporarySettings.MIDIDevices.MIDIOutputInstrument,
            TemporarySettings.MIDIDevices.MIDIOutputDeviceChannel);
            Logger.Log("MIDI output instrument selected: " + comboBox_midi_output_instrument.SelectedItem.ToString(), Logger.LogTypes.Info);
        }

        private void checkBox_use_midi_input_CheckedChanged(object sender, EventArgs e)
        {
            if (checkBox_use_midi_input.Checked == true)
            {
                TemporarySettings.MIDIDevices.useMIDIinput = true;
                Logger.Log("MIDI input device enabled", Logger.LogTypes.Info);
            }
            else
            {
                TemporarySettings.MIDIDevices.useMIDIinput = false;
                Logger.Log("MIDI input device disabled", Logger.LogTypes.Info);
            }

            // Notify that MIDI status has changed
            TemporarySettings.MIDIDevices.NotifyMidiStatusChanged();
        }

        private void comboBox_midi_input_devices_SelectedIndexChanged(object sender, EventArgs e)
        {
            int selectedDeviceIndex = comboBox_midi_input_devices.SelectedIndex;
            TemporarySettings.MIDIDevices.MIDIInputDevice = selectedDeviceIndex;

            // Update the MIDI input device in the main window
            if (mainWindow != null)
            {
                mainWindow.UpdateMidiInputDevice(TemporarySettings.MIDIDevices.MIDIInputDevice);
            }

            // Notify other components about the MIDI device change
            TemporarySettings.MIDIDevices.NotifyMidiStatusChanged();
        }
        private void checkBox_use_motor_speed_mod_CheckedChanged(object sender, EventArgs e)
        {
            TemporarySettings.MicrocontrollerSettings.useMicrocontroller = checkBox_use_microcontroller.Checked;
            if (checkBox_use_microcontroller.Checked == true)
            {
                Logger.Log("Microcontroller modulation is enabled.", Logger.LogTypes.Info);
            }
            else
            {
                Logger.Log("Microcontroller modulation is disabled.", Logger.LogTypes.Info);
            }
        }

        private void trackBar_motor_octave_Scroll(object sender, EventArgs e)
        {
            TemporarySettings.MicrocontrollerSettings.stepperMotorOctave = trackBar_stepper_motor_octave.Value;
            Logger.Log("Stepper motor octave: " + trackBar_stepper_motor_octave.Value, Logger.LogTypes.Info);
        }

        private void buttonShowHide_Click(object sender, EventArgs e)
        {
            ShowOrHideAPIKey();
        }

        private void ShowOrHideAPIKey()
        {
            if (buttonShowHide.Text == Properties.Resources.TextShow)
            {
                buttonShowHide.Text = Properties.Resources.TextHide;
                toolTip1.SetToolTip(buttonShowHide, Properties.Resources.HideAPIKeyToolTip);
                buttonShowHide.ImageIndex = 13;
            }
            else
            {
                buttonShowHide.Text = Properties.Resources.TextShow;
                toolTip1.SetToolTip(buttonShowHide, Properties.Resources.ShowAPIKeyToolTip);
                buttonShowHide.ImageIndex = 12;
            }
            if (textBoxAPIKey.UseSystemPasswordChar == false)
            {
                textBoxAPIKey.UseSystemPasswordChar = true;
            }
            else
            {
                textBoxAPIKey.UseSystemPasswordChar = false;
            }
        }

        private void SaveGeminiAPIKey()
        {
            if (CreateMusicWithAI.IsGeminiAPIKeyValidFormat(textBoxAPIKey.Text))
            {
                Action acceptAction = () =>
                {
                    // Encrypt and save the API key with the new keys
                    string unencryptedAPIKey = textBoxAPIKey.Text;
                    decryptedGeminiAPIKey = unencryptedAPIKey;
                    Settings1.Default.EncryptedGeminiAPIKeyBase64 = encryptionHelper.GenerateEncryptedStringBase64(unencryptedAPIKey);
                    Settings1.Default.Save();

                    buttonUpdateAPIKey.Enabled = false;
                    buttonResetAPIKey.Enabled = true;
                    MessageForm.Show(this, Resources.APIKeySaved, String.Empty, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    Logger.Log("API key saved successfully", Logger.LogTypes.Info);
                };
                Action rejectAction = () =>
                {
                    decryptedGeminiAPIKey = string.Empty;
                    textBoxAPIKey.Text = string.Empty;
                    Logger.Log("User rejected the Google Gemini™ Terms of Service. API key not saved.", Logger.LogTypes.Info);
                };
                if (!Settings1.Default.googleGeminiTermsOfServiceAccepted)
                {
                    GoogleGeminiTermsOfServiceAgreement.AskToAgreeTermsAndDoAction(this, acceptAction, rejectAction);
                }
                else
                {
                    acceptAction();
                }
            }
            else
            {
                Logger.Log("Attempted to save an invalid API key format", Logger.LogTypes.Error);
                MessageForm.Show(this, Resources.APIKeyFormatInvalid, String.Empty, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Replace the buttonUpdateAPIKey_Click method
        private void buttonUpdateAPIKey_Click(object sender, EventArgs e)
        {
            try
            {
                switch (comboBoxProvider.SelectedItem?.ToString())
                {
                    case string s when s == aiModelProviders[0].displayName: // Google Gemini™
                        SaveGeminiAPIKey();
                        break;

                    case string s when s == aiModelProviders[1].displayName: // OpenAI
                        SaveOpenAIAPIKey();
                        break;

                    case string s when s == aiModelProviders[2].displayName: // Anthropic
                        SaveAnthropicAPIKey();
                        break;

                    case string s when s == aiModelProviders[3].displayName: // OpenRouter
                        SaveOpenRouterAPIKey();
                        break;
                }
            }
            catch (Exception ex)
            {
                Logger.Log("Error saving API key: " + ex.Message, Logger.LogTypes.Error);
                MessageForm.Show(this, Resources.ErrorSavingAPIKey + ex.Message, Resources.TextError, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveOpenAIAPIKey()
        {
            if (CreateMusicWithAI.IsOpenAIAPIKeyValidFormat(textBoxAPIKey.Text))
            {
                decryptedOpenAIAPIKey = textBoxAPIKey.Text;
                Settings1.Default.EncryptedOpenAIAPIKeyBase64 = encryptionHelper.GenerateEncryptedStringBase64(decryptedOpenAIAPIKey);
                Settings1.Default.Save();
                buttonUpdateAPIKey.Enabled = false;
                buttonResetAPIKey.Enabled = true;
                MessageForm.Show(this, Resources.APIKeySaved, String.Empty, MessageBoxButtons.OK, MessageBoxIcon.Information);
                Logger.Log("OpenAI API key saved successfully", Logger.LogTypes.Info);
            }
            else
            {
                Logger.Log("Attempted to save an invalid API key format", Logger.LogTypes.Error);
                MessageForm.Show(this, Resources.APIKeyFormatInvalid, String.Empty, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveAnthropicAPIKey()
        {
            if (CreateMusicWithAI.IsAnthropicAPIKeyValidFormat(textBoxAPIKey.Text))
            {
                decryptedAnthropicAPIKey = textBoxAPIKey.Text;
                Settings1.Default.EncryptedAnthropicAPIKeyBase64 = encryptionHelper.GenerateEncryptedStringBase64(decryptedAnthropicAPIKey);
                Settings1.Default.Save();
                buttonUpdateAPIKey.Enabled = false;
                buttonResetAPIKey.Enabled = true;
                MessageForm.Show(this, Resources.APIKeySaved, String.Empty, MessageBoxButtons.OK, MessageBoxIcon.Information);
                Logger.Log("Anthropic API key saved successfully", Logger.LogTypes.Info);
            }
            else
            {
                Logger.Log("Attempted to save an invalid API key format", Logger.LogTypes.Error);
                MessageForm.Show(this, Resources.APIKeyFormatInvalid, String.Empty, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveOpenRouterAPIKey()
        {
            if (CreateMusicWithAI.IsOpenRouterAPIKeyValidFormat(textBoxAPIKey.Text))
            {
                decryptedOpenRouterAPIKey = textBoxAPIKey.Text;
                Settings1.Default.EncryptedOpenRouterAPIKeyBase64 = encryptionHelper.GenerateEncryptedStringBase64(decryptedOpenRouterAPIKey);
                Settings1.Default.Save();
                buttonUpdateAPIKey.Enabled = false;
                buttonResetAPIKey.Enabled = true;
                MessageForm.Show(this, Resources.APIKeySaved, String.Empty, MessageBoxButtons.OK, MessageBoxIcon.Information);
                Logger.Log("OpenRouter API key saved successfully", Logger.LogTypes.Info);
            }
            else
            {
                Logger.Log("Attempted to save an invalid API key format", Logger.LogTypes.Error);
                MessageForm.Show(this, Resources.APIKeyFormatInvalid, String.Empty, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void textBoxAPIKey_TextChanged(object sender, EventArgs e)
        {
            switch (comboBoxProvider.SelectedItem)
            {
                case string s when s == aiModelProviders[0].displayName: // Google Gemini™
                    buttonResetAPIKey.Enabled = !string.IsNullOrEmpty(Settings1.Default.EncryptedGeminiAPIKeyBase64);
                    buttonUpdateAPIKey.Enabled = !string.IsNullOrEmpty(textBoxAPIKey.Text) && textBoxAPIKey.Text != decryptedGeminiAPIKey;
                    break;
                case string s when s == aiModelProviders[1].displayName: // OpenAI
                    buttonResetAPIKey.Enabled = !string.IsNullOrEmpty(Settings1.Default.EncryptedOpenAIAPIKeyBase64);
                    buttonUpdateAPIKey.Enabled = !string.IsNullOrEmpty(textBoxAPIKey.Text) && textBoxAPIKey.Text != decryptedOpenAIAPIKey;
                    break;
                case string s when s == aiModelProviders[2].displayName: // Anthropic
                    buttonResetAPIKey.Enabled = !string.IsNullOrEmpty(Settings1.Default.EncryptedAnthropicAPIKeyBase64);
                    buttonUpdateAPIKey.Enabled = !string.IsNullOrEmpty(textBoxAPIKey.Text) && textBoxAPIKey.Text != decryptedAnthropicAPIKey;
                    break;
                case string s when s == aiModelProviders[3].displayName: // OpenRouter
                    buttonResetAPIKey.Enabled = !string.IsNullOrEmpty(Settings1.Default.EncryptedOpenRouterAPIKeyBase64);
                    buttonUpdateAPIKey.Enabled = !string.IsNullOrEmpty(textBoxAPIKey.Text) && textBoxAPIKey.Text != decryptedOpenRouterAPIKey;
                    break;
            }
        }

        private void buttonResetAPIKey_Click(object sender, EventArgs e)
        {
            try
            {
                switch (comboBoxProvider.SelectedItem?.ToString())
                {
                    case string s when s == aiModelProviders[0].displayName: // Google Gemini™
                        decryptedGeminiAPIKey = string.Empty;
                        Settings1.Default.EncryptedGeminiAPIKeyBase64 = string.Empty;
                        break;

                    case string s when s == aiModelProviders[1].displayName: // OpenAI
                        decryptedOpenAIAPIKey = string.Empty;
                        Settings1.Default.EncryptedOpenAIAPIKeyBase64 = string.Empty;
                        break;

                    case string s when s == aiModelProviders[2].displayName: // Anthropic
                        decryptedAnthropicAPIKey = string.Empty;
                        Settings1.Default.EncryptedAnthropicAPIKeyBase64 = string.Empty;
                        break;
                    case string s when s == aiModelProviders[3].displayName: // OpenRouter
                        decryptedOpenRouterAPIKey = string.Empty;
                        Settings1.Default.EncryptedOpenRouterAPIKeyBase64 = string.Empty;
                        break;
                }
                Settings1.Default.Save();
                textBoxAPIKey.Text = string.Empty;
                buttonUpdateAPIKey.Enabled = false;
                buttonResetAPIKey.Enabled = false;
                Logger.Log("API key reset successfully.", Logger.LogTypes.Info);
                MessageForm.Show(this, Resources.APIKeyReset, String.Empty, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Logger.Log("Error resetting API key: " + ex.Message, Logger.LogTypes.Error);
                MessageForm.Show(this, Resources.ErrorResettingAPIKey + ex.Message, String.Empty, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void checkBoxClassicBleeperMode_CheckedChanged(object sender, EventArgs e)
        {
            Settings1.Default.ClassicBleeperMode = checkBoxClassicBleeperMode.Checked;
            Settings1.Default.Save();
            if (Settings1.Default.ClassicBleeperMode == true)
            {
                Application.VisualStyleState = System.Windows.Forms.VisualStyles.VisualStyleState.NonClientAreaEnabled;
                UIHelper.RemoveFluentBackground(this, darkTheme); // Remove Fluent background to achieve a more classic look
                Logger.Log("Classic Bleeper Mode enabled.", Logger.LogTypes.Info);
            }
            else
            {
                Application.VisualStyleState = System.Windows.Forms.VisualStyles.VisualStyleState.ClientAndNonClientAreasEnabled;
                UIHelper.SetFormBackgroundFluent(this, darkTheme); // Restore Fluent background when Classic Bleeper Mode is disabled
                Logger.Log("Classic Bleeper Mode disabled.", Logger.LogTypes.Info);
            }
            foreach (Form openForm in Application.OpenForms)
            {
                openForm.SuspendLayout();
                foreach (Control ctrl in openForm.Controls)
                {
                    RefreshControls(ctrl); // Refresh controls to apply the visual style change properly
                }
                openForm.ResumeLayout();
            }
        }

        /// <summary>
        /// Refreshes the specified control and its child controls to apply visual style changes.
        /// </summary>
        /// <remarks>This method recursively traverses the control hierarchy, refreshing each control.
        /// For NumericUpDown and TextBox controls, it invokes the non-public RecreateHandle method to ensure
        /// that visual style changes are applied correctly.</remarks>
        /// <param name="ctrl"></param>
        private void RefreshControls(Control ctrl)
        {
            if (ctrl.HasChildren)
            {
                foreach (Control child in ctrl.Controls.OfType<Control>().ToList())
                {
                    RefreshControls(child);
                }
            }

            if (ctrl is NumericUpDown numericUpDown)
            {
                if (numericUpDown.IsHandleCreated)
                {
                    typeof(Control)
                        .GetMethod("RecreateHandle", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                        ?.Invoke(numericUpDown, null); // Recreate the handle to apply visual style changes
                }
            }
            if (ctrl is TextBox textBox)
            {
                if (textBox.IsHandleCreated)
                {
                    typeof(Control)
                        .GetMethod("RecreateHandle", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                        ?.Invoke(textBox, null); // Recreate the handle to apply visual style changes
                }
            }

            ctrl.Refresh();
        }

        private void markup_color_change_Click(object sender, EventArgs e)
        {
            colorDialog1.Color = Settings1.Default.markup_color;
            DialogResult result = colorDialog1.ShowDialog();
            if (colorDialog1.Color != null && result == DialogResult.OK)
            {
                markup_color.BackColor = colorDialog1.Color;
                Settings1.Default.markup_color = colorDialog1.Color;
                Settings1.Default.Save();
                ColorsAndThemeChanged?.Invoke(this, new EventArgs());
                Logger.Log("Keyboard markup color changed to: " + colorDialog1.Color.ToString(), Logger.LogTypes.Info);
            }
        }

        private void deviceTypeRadioButtons_CheckedChanged(object sender, EventArgs e)
        {
            var rb = sender as RadioButton;
            if (rb != null && rb.Checked)
            {
                if (rb == radioButtonStepperMotor)
                {
                    TemporarySettings.MicrocontrollerSettings.deviceType = TemporarySettings.MicrocontrollerSettings.DeviceType.StepperMotor;
                    Logger.Log("Device type set to Stepper Motor.", Logger.LogTypes.Info);
                }
                else if (rb == radioButtonDCMotorOrBuzzer)
                {
                    TemporarySettings.MicrocontrollerSettings.deviceType = TemporarySettings.MicrocontrollerSettings.DeviceType.DCMotorOrBuzzer;
                    Logger.Log("Device type set to DC Motor or Buzzer.", Logger.LogTypes.Info);
                }
            }
        }

        private void settings_window_SystemColorsChanged(object sender, EventArgs e)
        {
            SetTheme();
        }

        private void settings_window_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (isTestingSystemSpeaker)
            {
                e.Cancel = true; // Prevent closing while testing system speaker
                return;
            }

            textBoxAPIKey.Text = string.Empty;
            decryptedGeminiAPIKey = string.Empty;
            decryptedOpenAIAPIKey = string.Empty;
            decryptedAnthropicAPIKey = string.Empty;
            decryptedOpenRouterAPIKey = string.Empty;
            ThemeManager.ThemeChanged -= ThemeManager_ThemeChanged;

            if (lyricsOverlay != null && !lyricsOverlay.IsDisposed && !lyricsOverlay.Disposing)
            {
                lyricsOverlay.Close();
                lyricsOverlay.Dispose();
            }
        }

        private void button_show_reason_Click(object sender, EventArgs e)
        {
            string language = Settings1.Default.preferredLanguage;
            string link = "https://github.com/GeniusPilot2016/NeoBleeper/blob/master/docs/TROUBLESHOOTING.md#2-system-speaker-detection--compatibility";
            switch (language)
            {
                case "English":
                    link = "https://github.com/GeniusPilot2016/NeoBleeper/blob/master/docs/TROUBLESHOOTING.md#2-system-speaker-detection--compatibility";
                    break;
                case "Deutsch":
                    link = "https://github.com/GeniusPilot2016/NeoBleeper/blob/master/docs/TROUBLESHOOTING-de.md#2-systemlautsprechererkennung-und--kompatibilit%C3%A4t";
                    break;
                case "Français":
                    link = "https://github.com/GeniusPilot2016/NeoBleeper/blob/master/docs/TROUBLESHOOTING-fr.md#2-d%C3%A9tection-et-compatibilit%C3%A9-des-haut-parleurs-syst%C3%A8me";
                    break;
                case "Español":
                    link = "https://github.com/GeniusPilot2016/NeoBleeper/blob/master/docs/TROUBLESHOOTING-es.md#2-detecci%C3%B3n-y-compatibilidad-de-altavoces-del-sistema";
                    break;
                case "Italiano":
                    link = "https://github.com/GeniusPilot2016/NeoBleeper/blob/master/docs/TROUBLESHOOTING-it.md#2-rilevamento-e-compatibilit%C3%A0-degli-altoparlanti-di-sistema";
                    break;
                case "Türkçe":
                    link = "https://github.com/GeniusPilot2016/NeoBleeper/blob/master/docs/TROUBLESHOOTING-tr.md#2-sistem-hoparl%C3%B6r%C3%BC-alg%C4%B1lama-ve-uyumluluk";
                    break;
                case "Русский":
                    link = "https://github.com/GeniusPilot2016/NeoBleeper/blob/master/docs/TROUBLESHOOTING-ru.md#2-%D0%BE%D0%B1%D0%BD%D0%B0%D1%80%D1%83%D0%B6%D0%B5%D0%BD%D0%B8%D0%B5-%D0%B8-%D1%81%D0%BE%D0%B2%D0%BC%D0%B5%D1%81%D1%82%D0%B8%D0%BC%D0%BE%D1%81%D1%82%D1%8C-%D1%81%D0%B8%D1%81%D1%82%D0%B5%D0%BC%D0%BD%D1%8B%D1%85-%D0%B4%D0%B8%D0%BD%D0%B0%D0%BC%D0%B8%D0%BA%D0%BE%D0%B2";
                    break;
                case "українська":
                    link = "https://github.com/GeniusPilot2016/NeoBleeper/blob/master/docs/TROUBLESHOOTING-ukr.md#2-%D0%B2%D0%B8%D1%8F%D0%B2%D0%BB%D0%B5%D0%BD%D0%BD%D1%8F-%D1%82%D0%B0-%D1%81%D1%83%D0%BC%D1%96%D1%81%D0%BD%D1%96%D1%81%D1%82%D1%8C-%D1%81%D0%B8%D1%81%D1%82%D0%B5%D0%BC%D0%BD%D0%B8%D1%85-%D0%B4%D0%B8%D0%BD%D0%B0%D0%BC%D1%96%D0%BA%D1%96%D0%B2";
                    break;
                case "Tiếng Việt":
                    link = "https://github.com/GeniusPilot2016/NeoBleeper/blob/master/docs/TROUBLESHOOTING-vn.md#2-ph%C3%A1t-hi%E1%BB%87n-v%C3%A0-t%C6%B0%C6%A1ng-th%C3%ADch-loa-h%E1%BB%87-th%E1%BB%91ng";
                    break;
                default:
                    link = "https://github.com/GeniusPilot2016/NeoBleeper/blob/master/docs/TROUBLESHOOTING.md#2-system-speaker-detection--compatibility";
                    break;
            }
            LinkHelper.OpenLink(link, this);
        }

        private void numericUpDownLyricsSize_ValueChanged(object sender, EventArgs e)
        {
            if ((float)numericUpDownLyricsSize.Value != Settings1.Default.lyricsSize)
            {
                try
                {
                    Settings1.Default.lyricsSize = (float)numericUpDownLyricsSize.Value;
                    Settings1.Default.Save();
                    Logger.Log($"Lyrics/Text events size is changed to {Settings1.Default.lyricsSize} pt", Logger.LogTypes.Info);
                }
                catch (Exception ex)
                {
                    Logger.Log($"An error occurred while lyrics/text event size is changing: {ex.Message}", Logger.LogTypes.Error);
                    MessageForm.Show(this, $"{Resources.MessageAnErrorOccurred} {ex.Message}", string.Empty, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private async void buttonPreviewLyrics_Click(object sender, EventArgs e) // Preview lyrics/text events
        {
            try
            {
                Logger.Log("Previewing lyrics/text events...", Logger.LogTypes.Info);
                if (lyricsOverlay != null && !lyricsOverlay.IsDisposed && !lyricsOverlay.Disposing)
                {
                    lyricsOverlay.Show();
                    this.BringToFront();
                    lyricsOverlay.PrintLyrics(Resources.LyricsExampleText);
                    await HighPrecisionSleep.SleepAsync(1000);
                    lyricsOverlay.Hide();
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"An error occurred while showing lyrics: {ex.Message}", Logger.LogTypes.Error);
                MessageForm.Show(this, $"{Resources.MessageAnErrorOccurred} {ex.Message}", string.Empty, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        private void comboBoxLanguage_SelectedIndexChanged(object sender, EventArgs e)
        {
            int selectedIndex = comboBoxProvider.SelectedIndex;
            if (comboBoxLanguage.SelectedItem == null)
                return;
            string headerText = mainWindow.Text;
            string formerNeoBleeperName = Resources.NeoBleeperName;
            string AIgeneratedText = Resources.TextAIGeneratedMusic;
            string selectedLanguage = comboBoxLanguage.SelectedItem.ToString();

            if (selectedLanguage == Settings1.Default.preferredLanguage)
                return;

            // Capture the current semantic values BEFORE changing the language.
            var noteProperties = GetNoteProperties(mainWindow.listViewNotes);
            var copiedDisplayValues = CopyPositionDisplayValues();
            var synchronizedSettings = SynchronizedSettings.Load();

            Settings1.Default.preferredLanguage = selectedLanguage;
            Settings1.Default.Save();

            if (!ProgramPrecheck.IsARM64())
            {
                synchronizedSettings.Language = selectedLanguage;
            }

            // Change resource language.
            UIHelper.SetLanguageByName(selectedLanguage);

            // Update all controls in the UI.
            UIHelper.ApplyLanguageChangeToUI();

            // Replace the AI-generated text with the new language version if it was present in the header before the language change.
            headerText = headerText.Replace(formerNeoBleeperName + " - " + AIgeneratedText, Resources.NeoBleeperName + " - " + Resources.TextAIGeneratedMusic);

            headerText = headerText.Replace(formerNeoBleeperName + " - ", Resources.NeoBleeperName + " - ");
            // Sync header text
            mainWindow.Text = headerText;

            // Sync trackbar values
            mainWindow.SyncTrackbarValues();

            // Sync note labels
            mainWindow.SyncNoteLabels();

            // Re-translate the position display values using the new language.
            RetranslatePositionDisplayValues(copiedDisplayValues);

            // Re-translate the ListView values using the new language.
            RetranslateNoteProperties(mainWindow.listViewNotes, noteProperties);
            aiModelProviders = new List<AIModelProviders>
            {
                new AIModelProviders(comboBoxProvider.Items[0]?.ToString(), CreateMusicWithAI.IsGeminiAPIAvailableInCountry()),
                new AIModelProviders(comboBoxProvider.Items[1]?.ToString(), CreateMusicWithAI.IsOpenAIAPIAvailableInCountry()),
                new AIModelProviders(comboBoxProvider.Items[2]?.ToString(), CreateMusicWithAI.IsAnthropicAPIAvailableInCountry()),
                new AIModelProviders(comboBoxProvider.Items[3]?.ToString(), CreateMusicWithAI.IsOpenRouterAvailableInCountry())
            };
            comboBoxProvider.Items.Clear();
            foreach (var provider in aiModelProviders)
            {
                if (provider.isAvailableInCountry)
                {
                    comboBoxProvider.Items.Add(provider.displayName);
                }
            }
            comboBoxProvider.SelectedIndex = selectedIndex;
        }
        private List<(string Length, string Modifier, string Articulation)> GetNoteProperties(ListView listView)
        {
            var result = new List<(string Length, string Modifier, string Articulation)>();

            foreach (ListViewItem item in listView.Items)
            {
                string length = item.SubItems[0].Text;
                string modifier = item.SubItems[5].Text;
                string articulation = item.SubItems[6].Text;

                result.Add((
                    StandardizeLength(length),
                    StandardizeModifier(modifier),
                    StandardizeArticulation(articulation)
                ));
            }

            return result;
        }
        string StandardizeLength(string value)
        {
            if (value == Resources.WholeNote)
                return "Whole";

            if (value == Resources.HalfNote)
                return "Half";

            if (value == Resources.QuarterNote)
                return "Quarter";

            if (value == Resources.EighthNote)
                return "1/8";

            if (value == Resources.SixteenthNote)
                return "1/16";

            if (value == Resources.ThirtySecondNote)
                return "1/32";

            return "Quarter";
        }

        private string StandardizeModifier(string value)
        {
            if (value == Resources.DottedModifier)
                return "Dot";

            if (value == Resources.TripletModifier)
                return "Tri";

            return string.Empty;
        }

        private string StandardizeArticulation(string value)
        {
            if (value == Resources.StaccatoArticulation)
                return "Sta";

            if (value == Resources.SpiccatoArticulation)
                return "Spi";

            if (value == Resources.FermataArticulation)
                return "Fer";

            return string.Empty;
        }
        private string TranslateLength(string value)
        {
            return value switch
            {
                "Whole" => Resources.WholeNote,
                "Half" => Resources.HalfNote,
                "Quarter" => Resources.QuarterNote,
                "1/8" => Resources.EighthNote,
                "1/16" => Resources.SixteenthNote,
                "1/32" => Resources.ThirtySecondNote,
                _ => Resources.QuarterNote
            };
        }

        private string TranslateModifier(string value)
        {
            return value switch
            {
                "Dot" => Resources.DottedModifier,
                "Tri" => Resources.TripletModifier,
                _ => string.Empty
            };
        }

        private string TranslateArticulation(string value)
        {
            return value switch
            {
                "Sta" => Resources.StaccatoArticulation,
                "Spi" => Resources.SpiccatoArticulation,
                "Fer" => Resources.FermataArticulation,
                _ => string.Empty
            };
        }

        private void RetranslateNoteProperties(
    ListView listView,
    List<(string Length, string Modifier, string Articulation)> noteProperties)
        {
            int count = Math.Min(listView.Items.Count, noteProperties.Count);

            for (int i = 0; i < count; i++)
            {
                var properties = noteProperties[i];

                listView.Items[i].SubItems[0].Text =
                    TranslateLength(properties.Length);

                listView.Items[i].SubItems[5].Text =
                    TranslateModifier(properties.Modifier);

                listView.Items[i].SubItems[6].Text =
                    TranslateArticulation(properties.Articulation);
            }
            mainWindow.ResizeColumn(); // Resize the columns to fit the new text after translation
        }

        private (string measure, string beat, string traditionalBeat) CopyPositionDisplayValues()
        {
            // Copy the values from the main window's labels to local variables
            string copiedMeasure = mainWindow.lbl_measure_value.Text;
            string copiedBeat = mainWindow.lbl_beat_value.Text;
            string copiedTraditionalBeat = mainWindow.lbl_beat_traditional_value.Text;
            copiedTraditionalBeat = copiedTraditionalBeat.Replace(Resources.TextBeatError, "(Error)"); // Replace the localized "(Error)" with a standard representation
            return (copiedMeasure, copiedBeat, copiedTraditionalBeat); // Return the values as a tuple
        }

        private void RetranslatePositionDisplayValues((string measure, string beat, string traditionalBeat) positionValues)
        {
            mainWindow.lbl_measure_value.Text = positionValues.measure;
            mainWindow.lbl_beat_value.Text = positionValues.beat;
            mainWindow.lbl_beat_traditional_value.Text = positionValues.traditionalBeat.Replace("(Error)", Resources.TextBeatError); // Replace the standard "(Error)" with the localized version
        }

        private void button_get_firmware_Click(object sender, EventArgs e)
        {
            GetFirmwareWindow getFirmwareWindow = new GetFirmwareWindow(this);
            getFirmwareWindow.ShowDialog();
        }

        private async void standardTuneTestToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Logger.Log("Testing system speaker with standard tune test...", Logger.LogTypes.Info);
            await TestSystemSpeakerAsync();
        }

        private void advancedSystemSpeakerTestToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (!isTestingSystemSpeaker)
            // Debounce check to prevent multiple clicks to test the system speaker
            {
                isTestingSystemSpeaker = true; // Set the flag to true to indicate that the system speaker is being tested
                Logger.Log("Opening advanced system speaker test window...", Logger.LogTypes.Info);
                isTestingSystemSpeaker = true; // Set the flag to true to indicate that the system speaker is being tested
                AdvancedSystemSpeakerTest advancedSystemSpeakerTest = new AdvancedSystemSpeakerTest(this);
                advancedSystemSpeakerTest.ShowDialog();
                isTestingSystemSpeaker = false; // Reset the flag after the tune is played
                isTestingSystemSpeaker = false; // Reset the flag after the tune is played
            }
            else
            {
                SystemSounds.Beep.Play(); // Play a simple beep sound to indicate that a test is already in progress
                Logger.Log("System speaker test is already in progress. Ignoring additional test request.", Logger.LogTypes.Warning);
            }
        }
        private Panel[,] _sysExPreviewCells;
        private const int SysExPreviewGridSize = 16; // matches the real emulator's 16x16 resolution

        /// <summary>
        /// Builds a simple eighth-note glyph as a 16x16 boolean grid (true = pixel on).
        /// Built programmatically instead of as literal ASCII-art strings to avoid
        /// silent row-length mismatches that would throw mid-render and leave the
        /// preview blank.
        /// </summary>
        /// <summary>
        /// Builds a cute round mascot face as a 16x16 boolean grid (true = pixel on).
        /// Drop-in replacement for BuildSysExPreviewSampleBitmap() — swap the method body
        /// (and rename SysExPreviewSampleBitmap's initializer) to preview the mascot
        /// instead of the eighth-note glyph in the Settings window's SysEx emulator sample.
        /// </summary>
        private static bool[,] BuildSysExPreviewSampleBitmap()
        {
            // Same row-per-string layout used to design the mascot earlier:
            // '1' = pixel on, '0' = pixel off. Indexed as [x, y] to match the
            // existing SysExPreviewSampleBitmap / _sysExPreviewCells convention.
            string[] rows =
            {
        "0000111111110000",
        "0011111111111100",
        "0111111111111110",
        "0111011110111110",
        "1110011001111111",
        "1110011001111111",
        "1111011110111111",
        "1111111111111111",
        "1101111111111011",
        "1100111111110011",
        "1110011111100111",
        "0111001111001110",
        "0111100000111110",
        "0011111111111100",
        "0001111111110000",
        "0000011111000000",
    };

            bool[,] bitmap = new bool[SysExPreviewGridSize, SysExPreviewGridSize];
            for (int y = 0; y < SysExPreviewGridSize; y++)
            {
                for (int x = 0; x < SysExPreviewGridSize; x++)
                {
                    bitmap[x, y] = rows[y][x] == '1';
                }
            }
            return bitmap;
        }

        private static readonly bool[,] SysExPreviewSampleBitmap = BuildSysExPreviewSampleBitmap();
        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBox1.SelectedIndex == Settings1.Default.SysExEmulatorColor)
            {
                return; // No change in selection, exit the method
            }
            Settings1.Default.SysExEmulatorColor = comboBox1.SelectedIndex;
            Settings1.Default.Save();
            string normalizedColorName = string.Empty;
            switch (comboBox1.SelectedIndex)
            {
                case 0:
                    normalizedColorName = "Classic";
                    break;
                case 1:
                    normalizedColorName = "Industrial";
                    break;
                case 2:
                    normalizedColorName = "Cool White";
                    break;
                case 3:
                    normalizedColorName = "Warm Amber";
                    break;
            }
            Logger.Log($"SysEx Emulator color scheme changed to: {normalizedColorName}", Logger.LogTypes.Info);
            PrepareSysExDisplayPreview();
        }
        /// <summary>
        /// Builds and colors a small sample SysEx display inside tableLayoutPanel1 on the
        /// Settings window, so the user can preview the selected color scheme immediately,
        /// without needing to open the actual SysEx Display Emulator.
        /// </summary>
        private void PrepareSysExDisplayPreview()
        {
            if (tableLayoutPanel1 == null)
            {
                return;
            }

            Color background;
            Color pixel;
            switch (comboBox1.SelectedIndex)
            {
                case 0: // Classic
                    background = Color.FromArgb(173, 216, 23);
                    pixel = Color.FromArgb(35, 43, 18);
                    break;
                case 1: // Industrial
                    background = Color.FromArgb(110, 185, 240);
                    pixel = Color.FromArgb(10, 25, 45);
                    break;
                case 2: // Cool White
                    background = Color.FromArgb(220, 230, 242);
                    pixel = Color.FromArgb(28, 32, 38);
                    break;
                case 3: // Warm Amber
                    background = Color.FromArgb(245, 150, 20);
                    pixel = Color.FromArgb(45, 25, 5);
                    break;
                default:
                    background = Color.Black;
                    pixel = Color.Lime;
                    break;
            }

            tableLayoutPanel1.SuspendLayout();
            try
            {
                // Rebuild the grid if it doesn't exist yet OR if a previous run left it
                // in a mismatched state (defensive — avoids "gone" cells after an error).
                bool needsRebuild = _sysExPreviewCells == null ||
                                     tableLayoutPanel1.ColumnCount != SysExPreviewGridSize ||
                                     tableLayoutPanel1.RowCount != SysExPreviewGridSize;

                if (needsRebuild)
                {
                    tableLayoutPanel1.Controls.Clear();
                    tableLayoutPanel1.ColumnStyles.Clear();
                    tableLayoutPanel1.RowStyles.Clear();

                    tableLayoutPanel1.ColumnCount = SysExPreviewGridSize;
                    tableLayoutPanel1.RowCount = SysExPreviewGridSize;
                    tableLayoutPanel1.CellBorderStyle = TableLayoutPanelCellBorderStyle.None;

                    // Ensure the panel actually has room to render 16x16 cells visibly.
                    if (tableLayoutPanel1.Width < SysExPreviewGridSize || tableLayoutPanel1.Height < SysExPreviewGridSize)
                    {
                        tableLayoutPanel1.MinimumSize = new Size(160, 160);
                    }

                    for (int i = 0; i < SysExPreviewGridSize; i++)
                    {
                        tableLayoutPanel1.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / SysExPreviewGridSize));
                        tableLayoutPanel1.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / SysExPreviewGridSize));
                    }

                    _sysExPreviewCells = new Panel[SysExPreviewGridSize, SysExPreviewGridSize];

                    for (int y = 0; y < SysExPreviewGridSize; y++)
                    {
                        for (int x = 0; x < SysExPreviewGridSize; x++)
                        {
                            Panel cell = new Panel
                            {
                                Dock = DockStyle.Fill,
                                Margin = Padding.Empty,
                                TabStop = false
                            };
                            _sysExPreviewCells[x, y] = cell;
                            tableLayoutPanel1.Controls.Add(cell, x, y);
                        }
                    }
                }

                for (int y = 0; y < SysExPreviewGridSize; y++)
                {
                    for (int x = 0; x < SysExPreviewGridSize; x++)
                    {
                        bool isOn = SysExPreviewSampleBitmap[x, y];
                        _sysExPreviewCells[x, y].BackColor = isOn ? pixel : background;
                    }
                }

                tableLayoutPanel1.BackColor = background;
            }
            finally
            {
                tableLayoutPanel1.ResumeLayout(true); // true forces an immediate layout pass
                tableLayoutPanel1.Invalidate(true);   // force a repaint of the panel and all its children
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                // Open the sound settings called mmsys.cpl using Process.Start with UseShellExecute set to true
                Process.Start(new ProcessStartInfo
                {
                    FileName = "mmsys.cpl",
                    UseShellExecute = true
                });
            }
            catch (System.Exception ex)
            {
                // Handle exception if file is missing or access is denied
                Logger.Log("Error opening Sound settings: " + ex.Message, Logger.LogTypes.Error);
            }
        }

        private void window_border_color_change_Click(object sender, EventArgs e)
        {
            colorDialog1.Color = Settings1.Default.window_border_color;
            DialogResult result = colorDialog1.ShowDialog();
            if (colorDialog1.Color != null && result == DialogResult.OK)
            {
                window_border_color.BackColor = colorDialog1.Color;
                SynchronizedSettings synchronizedSettings = SynchronizedSettings.Load();
                if (!ProgramPrecheck.IsARM64())
                {
                    // Update synchronized settings for Beep Stopper if not running on ARM64 architecture
                    synchronizedSettings.BorderColor = colorDialog1.Color;
                }
                Settings1.Default.window_border_color = colorDialog1.Color;
                Settings1.Default.Save();
                UIHelper.ApplyPreferredWindowColorToAllForms();
                Logger.Log("Window border color changed to: " + colorDialog1.Color.ToString(), Logger.LogTypes.Info);
            }
        }

        private void comboBoxProvider_SelectedIndexChanged(object sender, EventArgs e)
        {
            if(APIKeyInitializing)
            {
                return; // Skip processing if the API key initialization is still in progress
            }
            if (CreateMusicWithAI.IsGeminiAPIAvailableInCountry() && IsPotentiallyPaidApiCountry() && comboBoxProvider.SelectedItem?.ToString() == aiModelProviders[0].displayName)
            {
                labelGoogleGeminiAPIWarning.Visible = true;
            }
            else
            {
                labelGoogleGeminiAPIWarning.Visible = false;
            }
            buttonShowHide.Text = Properties.Resources.TextShow;
            toolTip1.SetToolTip(buttonShowHide, Properties.Resources.ShowAPIKeyToolTip);
            buttonShowHide.ImageIndex = 12;
            textBoxAPIKey.UseSystemPasswordChar = true;
            switch (comboBoxProvider.SelectedItem?.ToString())
            {
                case string s when s == aiModelProviders[0].displayName:
                    textBoxAPIKey.Text = decryptedGeminiAPIKey;
                    buttonResetAPIKey.Enabled = !string.IsNullOrEmpty(Settings1.Default.EncryptedGeminiAPIKeyBase64);
                    break;

                case string s when s == aiModelProviders[1].displayName:
                    textBoxAPIKey.Text = decryptedOpenAIAPIKey;
                    buttonResetAPIKey.Enabled = !string.IsNullOrEmpty(Settings1.Default.EncryptedOpenAIAPIKeyBase64);
                    break;

                case string s when s == aiModelProviders[2].displayName:
                    textBoxAPIKey.Text = decryptedAnthropicAPIKey;
                    buttonResetAPIKey.Enabled = !string.IsNullOrEmpty(Settings1.Default.EncryptedAnthropicAPIKeyBase64);
                    break;
                case string s when s == aiModelProviders[3].displayName:
                    textBoxAPIKey.Text = decryptedOpenRouterAPIKey;
                    buttonResetAPIKey.Enabled = !string.IsNullOrEmpty(Settings1.Default.EncryptedOpenRouterAPIKeyBase64);
                    break;
            }
        }
    }
}
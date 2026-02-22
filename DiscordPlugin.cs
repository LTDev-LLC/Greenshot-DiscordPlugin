// MIT License - Copyright (c) 2026 LTDev LLC
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Greenshot.Base.Core;
using Greenshot.Base.Interfaces;
using Greenshot.Base.Interfaces.Plugin;
using Resources = GreenshotDiscordPlugin.Properties.Resources;

[assembly: AssemblyTitle("Greenshot Discord Plugin")]
[assembly: AssemblyProduct("Greenshot")]
[assembly: AssemblyCompany("LTDev LLC")]
[assembly: AssemblyPluginIdentifier("Discord")]

namespace Greenshot.Plugin.Discord
{
    internal enum DelayProfile
    {
        Fast,
        Normal,
        Slow
    }

    internal enum PasteMode
    {
        CtrlV,
        ShiftInsert
    }

    internal sealed class PluginSettings
    {
        public bool EnterToSend { get; set; } = true;
        public bool RestoreOriginalWindow { get; set; } = true;
        public bool RestoreDiscordState { get; set; } = true;
        public bool ShowStatusToast { get; set; } = false;
        public bool RequireChatScreen { get; set; } = false;
        public DelayProfile DelayProfile { get; set; } = DelayProfile.Normal;
        public PasteMode PasteMode { get; set; } = PasteMode.CtrlV;
    }

    internal static class PluginSettingsStore
    {
        private const string SettingsFileName = "Greenshot.Plugin.Discord.settings";

        public static PluginSettings Load()
        {
            var settings = new PluginSettings();
            try
            {
                string path = GetSettingsPath();
                // Return defaults when settings file is missing
                if (!File.Exists(path))
                {
                    return settings;
                }

                foreach (string line in File.ReadAllLines(path))
                {
                    // Skip blank and comment lines
                    if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
                    {
                        continue;
                    }

                    var split = line.Split(new[] { '=' }, 2);
                    // Ignore malformed key value entries
                    if (split.Length != 2)
                    {
                        continue;
                    }

                    string key = split[0].Trim();
                    string value = split[1].Trim();

                    // Handle EnterToSend setting
                    if (key.Equals("EnterToSend", StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsedBool;
                        // Apply parsed bool value for EnterToSend
                        if (bool.TryParse(value, out parsedBool))
                        {
                            settings.EnterToSend = parsedBool;
                        }
                    }
                    else if (key.Equals("RestoreOriginalWindow", StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsedBool;
                        // Apply parsed bool value for RestoreOriginalWindow
                        if (bool.TryParse(value, out parsedBool))
                        {
                            settings.RestoreOriginalWindow = parsedBool;
                        }
                    }
                    else if (key.Equals("RestoreDiscordState", StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsedBool;
                        // Apply parsed bool value for RestoreDiscordState
                        if (bool.TryParse(value, out parsedBool))
                        {
                            settings.RestoreDiscordState = parsedBool;
                        }
                    }
                    else if (key.Equals("ShowStatusToast", StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsedBool;
                        // Apply parsed bool value for ShowStatusToast
                        if (bool.TryParse(value, out parsedBool))
                        {
                            settings.ShowStatusToast = parsedBool;
                        }
                    }
                    else if (key.Equals("RequireChatScreen", StringComparison.OrdinalIgnoreCase))
                    {
                        bool parsedBool;
                        // Apply parsed bool value for RequireChatScreen
                        if (bool.TryParse(value, out parsedBool))
                        {
                            settings.RequireChatScreen = parsedBool;
                        }
                    }
                    else if (key.Equals("DelayProfile", StringComparison.OrdinalIgnoreCase))
                    {
                        DelayProfile parsedProfile;
                        // Apply parsed enum value for DelayProfile
                        if (Enum.TryParse(value, true, out parsedProfile))
                        {
                            settings.DelayProfile = parsedProfile;
                        }
                    }
                    else if (key.Equals("PasteMode", StringComparison.OrdinalIgnoreCase))
                    {
                        PasteMode parsedPasteMode;
                        // Apply parsed enum value for PasteMode
                        if (Enum.TryParse(value, true, out parsedPasteMode))
                        {
                            settings.PasteMode = parsedPasteMode;
                        }
                    }
                }
            }
            catch
            {
                // Fall back to defaults when settings cannot be loaded
            }

            return settings;
        }

        public static void Save(PluginSettings settings)
        {
            string dir = Path.GetDirectoryName(GetSettingsPath());
            // Create settings folder when needed
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var lines = new[]
            {
                "# Greenshot Discord plugin settings",
                "EnterToSend=" + settings.EnterToSend.ToString(),
                "RestoreOriginalWindow=" + settings.RestoreOriginalWindow.ToString(),
                "RestoreDiscordState=" + settings.RestoreDiscordState.ToString(),
                "ShowStatusToast=" + settings.ShowStatusToast.ToString(),
                "RequireChatScreen=" + settings.RequireChatScreen.ToString(),
                "DelayProfile=" + settings.DelayProfile.ToString(),
                "PasteMode=" + settings.PasteMode.ToString()
            };

            File.WriteAllLines(GetSettingsPath(), lines);
        }

        private static string GetSettingsPath()
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appData, "Greenshot", "Plugins", SettingsFileName);
        }
    }

    internal sealed class PluginSettingsForm : Form
    {
        private readonly CheckBox _enterToSendCheckbox;
        private readonly CheckBox _restoreOriginalWindowCheckbox;
        private readonly CheckBox _restoreDiscordStateCheckbox;
        private readonly CheckBox _showStatusToastCheckbox;
        private readonly CheckBox _requireChatScreenCheckbox;
        private readonly ComboBox _delayProfileCombo;
        private readonly ComboBox _pasteModeCombo;

        public bool EnterToSend => _enterToSendCheckbox.Checked;
        public bool RestoreOriginalWindow => _restoreOriginalWindowCheckbox.Checked;
        public bool RestoreDiscordState => _restoreDiscordStateCheckbox.Checked;
        public bool ShowStatusToast => _showStatusToastCheckbox.Checked;
        public bool RequireChatScreen => _requireChatScreenCheckbox.Checked;
        public DelayProfile DelayProfile => (DelayProfile)_delayProfileCombo.SelectedItem;
        public PasteMode PasteMode => (PasteMode)_pasteModeCombo.SelectedItem;

        public PluginSettingsForm(PluginSettings settings)
        {
            Text = "Discord Plugin Settings";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(440, 326);

            _enterToSendCheckbox = new CheckBox
            {
                Left = 16,
                Top = 16,
                Width = 340,
                Text = "Press Enter after paste (send message)",
                Checked = settings.EnterToSend
            };

            _restoreOriginalWindowCheckbox = new CheckBox
            {
                Left = 16,
                Top = 46,
                Width = 360,
                Text = "Restore focus to original window after send",
                Checked = settings.RestoreOriginalWindow
            };

            _restoreDiscordStateCheckbox = new CheckBox
            {
                Left = 16,
                Top = 76,
                Width = 380,
                Text = "Restore Discord window state after send",
                Checked = settings.RestoreDiscordState
            };

            _showStatusToastCheckbox = new CheckBox
            {
                Left = 16,
                Top = 106,
                Width = 400,
                Text = "Show status toast on success/failure",
                Checked = settings.ShowStatusToast
            };

            _requireChatScreenCheckbox = new CheckBox
            {
                Left = 16,
                Top = 136,
                Width = 400,
                Text = "Only send when Discord is on a chat screen (heuristic)",
                Checked = settings.RequireChatScreen
            };

            var delayLabel = new Label
            {
                Left = 16,
                Top = 176,
                Width = 120,
                Text = "Key Delay Profile:"
            };

            _delayProfileCombo = new ComboBox
            {
                Left = 140,
                Top = 172,
                Width = 210,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _delayProfileCombo.Items.Add(DelayProfile.Fast);
            _delayProfileCombo.Items.Add(DelayProfile.Normal);
            _delayProfileCombo.Items.Add(DelayProfile.Slow);
            _delayProfileCombo.SelectedItem = settings.DelayProfile;
            // Fall back to Normal when saved value is missing or invalid
            if (_delayProfileCombo.SelectedItem == null)
            {
                _delayProfileCombo.SelectedItem = DelayProfile.Normal;
            }

            var pasteModeLabel = new Label
            {
                Left = 16,
                Top = 208,
                Width = 120,
                Text = "Paste Mode:"
            };

            _pasteModeCombo = new ComboBox
            {
                Left = 140,
                Top = 204,
                Width = 210,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _pasteModeCombo.Items.Add(PasteMode.CtrlV);
            _pasteModeCombo.Items.Add(PasteMode.ShiftInsert);
            _pasteModeCombo.SelectedItem = settings.PasteMode;
            // Fall back to CtrlV when saved value is missing or invalid
            if (_pasteModeCombo.SelectedItem == null)
            {
                _pasteModeCombo.SelectedItem = PasteMode.CtrlV;
            }

            var okButton = new Button
            {
                Text = "OK",
                DialogResult = DialogResult.OK,
                Left = 144,
                Width = 75,
                Top = 270
            };

            var cancelButton = new Button
            {
                Text = "Cancel",
                DialogResult = DialogResult.Cancel,
                Left = 225,
                Width = 75,
                Top = 270
            };

            Controls.Add(_enterToSendCheckbox);
            Controls.Add(_restoreOriginalWindowCheckbox);
            Controls.Add(_restoreDiscordStateCheckbox);
            Controls.Add(_showStatusToastCheckbox);
            Controls.Add(_requireChatScreenCheckbox);
            Controls.Add(delayLabel);
            Controls.Add(_delayProfileCombo);
            Controls.Add(pasteModeLabel);
            Controls.Add(_pasteModeCombo);
            Controls.Add(okButton);
            Controls.Add(cancelButton);

            AcceptButton = okButton;
            CancelButton = cancelButton;
        }
    }

    public class DiscordPlugin : IGreenshotPlugin
    {
        internal static PluginSettings Settings { get; private set; } = PluginSettingsStore.Load();

        public string Name => "Discord";
        public bool IsConfigurable => true;

        // Provide destinations consumed by Greenshot during plugin initialization
        private IEnumerable<IDestination> Destinations()
        {
            yield return new DiscordDestination();
        }

        public bool Initialize()
        {
            Settings = PluginSettingsStore.Load();
            // Register destinations into Greenshot runtime service container
            SimpleServiceProvider.Current.AddService(Destinations());
            return true;
        }

        public void Configure()
        {
            var form = new PluginSettingsForm(Settings);
            // Persist settings only when dialog is confirmed
            if (form.ShowDialog() == DialogResult.OK)
            {
                Settings = new PluginSettings
                {
                    EnterToSend = form.EnterToSend,
                    RestoreOriginalWindow = form.RestoreOriginalWindow,
                    RestoreDiscordState = form.RestoreDiscordState,
                    ShowStatusToast = form.ShowStatusToast,
                    RequireChatScreen = form.RequireChatScreen,
                    DelayProfile = form.DelayProfile,
                    PasteMode = form.PasteMode
                };
                PluginSettingsStore.Save(Settings);
            }
        }

        public void Shutdown()
        {
            // No teardown work is required
        }

        public void Dispose()
        {
            // Keep IDisposable for interface compliance with nothing to release
        }
    }

    public class DiscordDestination : AbstractDestination
    {
        private static readonly string[] DiscordProcessNames =
        {
            "Discord",
            "DiscordPTB",
            "DiscordCanary"
        };

        private const int SW_RESTORE = 9;
        private const int SW_SHOWNORMAL = 1;
        private const int SW_SHOWMAXIMIZED = 3;
        private const int SW_MINIMIZE = 6;
        private const int ActivateTimeoutMs = 10000;
        private const int ClipboardRetryCount = 5;
        private const int ClipboardRetryDelayMs = 60;
        private static readonly string[] NonChatTitleKeywords =
        {
            "friends",
            "library",
            "nitro",
            "shop",
            "activity",
            "explore",
            "server discovery"
        };

        private sealed class DiscordNotRunningException : Exception
        {
            public DiscordNotRunningException() : base("Discord is not running.")
            {
            }
        }

        private sealed class DiscordNotOnChatScreenException : Exception
        {
            public DiscordNotOnChatScreenException(string title)
                : base(string.IsNullOrWhiteSpace(title)
                    ? "Discord does not appear to be on a chat screen."
                    : "Discord does not appear to be on a chat screen (" + title + ").")
            {
            }
        }

        private sealed class DiscordExitedDuringSendException : Exception
        {
            public DiscordExitedDuringSendException(string step)
                : base("Discord exited while sending (" + step + ").")
            {
            }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ShowWindowAsync(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowPlacement(IntPtr hWnd, ref WINDOWPLACEMENT lpwndpl);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowTextLength(IntPtr hWnd);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct WINDOWPLACEMENT
        {
            public int length;
            public int flags;
            public int showCmd;
            public POINT ptMinPosition;
            public POINT ptMaxPosition;
            public RECT rcNormalPosition;
        }

        public override string Designation => "Send to Discord";
        public override string Description => "Send to Discord";
        public override Image DisplayIcon => Resources.discord_logo;

        public override ExportInformation ExportCapture(bool manuallyInitiated, ISurface surface, ICaptureDetails captureDetails)
        {
            var settings = DiscordPlugin.Settings ?? new PluginSettings();
            int activationDelay = GetDelayMilliseconds(settings.DelayProfile);
            int inputDelay = GetDelayMilliseconds(settings.DelayProfile);
            int postSendDelay = Math.Max(150, inputDelay / 2);

            var exportInfo = new ExportInformation(this.Designation, this.Description);
            Exception exportException = null;
            bool sent = false;

            // Run export automation on STA because Clipboard and SendKeys depend on it
            var exportThread = new Thread(() =>
            {
                IDataObject clipboardSnapshot = null;
                bool hadClipboardData = false;
                try
                {
                    IntPtr originalWindow = GetForegroundWindow();

                    Process discord = EnsureDiscordWindow();

                    // Continue only when a Discord window is available
                    if (discord != null)
                    {
                        IntPtr discordWindow = EnsureDiscordAlive(discord, "before capture");

                        // Snapshot clipboard so we can restore it after automation completes
                        CaptureClipboard(out clipboardSnapshot, out hadClipboardData);

                        using (Image img = surface.GetImageForExport())
                        {
                            SetClipboardImageWithRetry(img);
                        }

                        // Capture Discord current window state so we can restore it later
                        var originalPlacement = new WINDOWPLACEMENT { length = Marshal.SizeOf(typeof(WINDOWPLACEMENT)) };
                        bool hasOriginalPlacement = GetWindowPlacement(discordWindow, ref originalPlacement);

                        // Restore window when Discord starts minimized
                        if (IsIconic(discordWindow))
                        {
                            discordWindow = EnsureDiscordAlive(discord, "before restore");
                            // Restore a minimized window so activation and paste can succeed
                            ShowWindowAsync(discordWindow, SW_RESTORE);
                            Thread.Sleep(activationDelay);
                            discordWindow = EnsureDiscordAlive(discord, "after restore");
                        }

                        discordWindow = EnsureDiscordAlive(discord, "before focus");
                        // Foreground Discord before sending keyboard input
                        SetForegroundWindow(discordWindow);
                        Thread.Sleep(activationDelay);
                        discordWindow = EnsureDiscordAlive(discord, "after focus");

                        // Apply optional chat screen validation before pasting
                        if (settings.RequireChatScreen)
                        {
                            discordWindow = EnsureDiscordAlive(discord, "before chat check");
                            string windowTitle;
                            // Block send when Discord appears to be on non chat screen
                            if (!IsLikelyChatScreen(discordWindow, out windowTitle))
                            {
                                throw new DiscordNotOnChatScreenException(windowTitle);
                            }
                        }

                        EnsureDiscordAlive(discord, "before paste");
                        SendKeys.SendWait(GetPasteKeys(settings.PasteMode));
                        Thread.Sleep(inputDelay);
                        EnsureDiscordAlive(discord, "after paste");
                        // Send Enter only when enabled in settings
                        if (settings.EnterToSend)
                        {
                            EnsureDiscordAlive(discord, "before enter");
                            // Optionally send the message after pasting
                            SendKeys.SendWait("{ENTER}");
                            Thread.Sleep(postSendDelay);
                            EnsureDiscordAlive(discord, "after enter");
                        }
                        // Restore original focus only when enabled in settings
                        if (settings.RestoreOriginalWindow)
                        {
                            // Optionally restore focus for users who prefer returning to previous app
                            SetForegroundWindow(originalWindow);
                        }

                        // Restore Discord window state only when enabled and captured
                        if (settings.RestoreDiscordState && hasOriginalPlacement)
                        {
                            discordWindow = EnsureDiscordAlive(discord, "before state restore");
                            // Put Discord back in the same visual state it started in
                            RestoreWindowState(discordWindow, originalPlacement.showCmd);
                        }

                        sent = true;
                    }
                    else
                    {
                        // Force a visible failure path when Discord cannot be surfaced
                        throw new InvalidOperationException("Discord window could not be opened.");
                    }
                }
                catch (Exception ex)
                {
                    // Bubble worker thread errors back to the caller thread
                    exportException = ex;
                }
                finally
                {
                    // Best effort clipboard restore to avoid clobbering user clipboard state
                    RestoreClipboard(clipboardSnapshot, hadClipboardData);
                }
            });

            // Block until automation finishes so Greenshot gets the final export result
            exportThread.SetApartmentState(ApartmentState.STA);
            exportThread.Start();
            exportThread.Join();

            // Handle any exception from the send pipeline
            if (exportException != null)
            {
                // Let Greenshot reopen destinations silently when Discord is not running
                if (!(exportException is DiscordNotRunningException))
                {
                    bool isChatScreenBlock = exportException is DiscordNotOnChatScreenException;
                    // Use optional toast notifications for visible failures
                    if (settings.ShowStatusToast)
                    {
                        ShowStatusToast(
                            "Send to Discord",
                            (isChatScreenBlock ? "Skipped: " : "Failed: ") + exportException.Message,
                            isChatScreenBlock ? ToolTipIcon.Info : ToolTipIcon.Error);
                    }
                    else
                    {
                        // Surface one direct user error and return an unsuccessful export
                        MessageBox.Show(
                            (isChatScreenBlock ? "Skipped: " : "Error: ") + exportException.Message,
                            isChatScreenBlock ? "Discord Screen Check" : "Plugin Error");
                    }
                }
                else if (settings.ShowStatusToast)
                {
                    ShowStatusToast("Send to Discord", "Discord is not running.", ToolTipIcon.Info);
                }
                return exportInfo;
            }

            // Finalize export only when send completed
            if (sent)
            {
                // Explicit success state is required for Greenshot to close its destination UI
                MarkExportSuccessful(exportInfo);
                // Show optional success toast after marking export success
                if (settings.ShowStatusToast)
                {
                    ShowStatusToast("Send to Discord", "Screenshot sent.", ToolTipIcon.Info);
                }
            }

            return exportInfo;
        }

        private static void MarkExportSuccessful(ExportInformation exportInfo)
        {
            // Cover multiple Greenshot versions with property field and method success markers
            SetSuccessFlag(exportInfo, "ExportMade");
            SetSuccessFlag(exportInfo, "Success");
            SetSuccessFlag(exportInfo, "Succeeded");
            SetSuccessFlag(exportInfo, "IsSuccess");
            InvokeSuccessMethod(exportInfo, "SetExportMade");
            InvokeSuccessMethod(exportInfo, "SetSuccess");
            InvokeSuccessMethod(exportInfo, "MarkAsSuccess");
        }

        private static void SetSuccessFlag(ExportInformation exportInfo, string memberName)
        {
            const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            // Prefer bool properties when present and writable
            var property = typeof(ExportInformation).GetProperty(memberName, Flags);
            // Set writable bool property and exit
            if (property != null && property.CanWrite && property.PropertyType == typeof(bool))
            {
                property.SetValue(exportInfo, true, null);
                return;
            }

            // Fall back to backing fields when no writable property exists
            var field = typeof(ExportInformation).GetField(memberName, Flags);
            // Set bool field when available
            if (field != null && field.FieldType == typeof(bool))
            {
                field.SetValue(exportInfo, true);
            }
        }

        private static void InvokeSuccessMethod(ExportInformation exportInfo, string methodName)
        {
            const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var method = typeof(ExportInformation).GetMethod(methodName, Flags, null, Type.EmptyTypes, null);
            // Call no argument success method when present
            if (method != null)
            {
                // Use no argument success methods when available
                method.Invoke(exportInfo, null);
                return;
            }

            method = typeof(ExportInformation).GetMethod(methodName, Flags, null, new[] { typeof(bool) }, null);
            // Call bool argument success method when present
            if (method != null)
            {
                // Fall back to bool parameter success methods
                method.Invoke(exportInfo, new object[] { true });
            }
        }

        private static Process EnsureDiscordWindow()
        {
            // Fast path uses an existing top level Discord window
            Process discord = FindDiscordWithWindow();
            // Return immediately when Discord window already exists
            if (discord != null)
            {
                return discord;
            }

            // If Discord is fully closed do not auto start and return control to Greenshot
            if (!IsDiscordProcessRunning())
            {
                throw new DiscordNotRunningException();
            }

            // If Discord is tray only with no window ask the running process to restore a window
            StartDiscordWithoutDeepLink();

            var stopAt = DateTime.UtcNow.AddMilliseconds(ActivateTimeoutMs);
            while (DateTime.UtcNow < stopAt)
            {
                // Poll until Discord exposes a usable top level window or timeout elapses
                Thread.Sleep(250);
                discord = FindDiscordWithWindow();
                // Return when Discord window appears during polling
                if (discord != null)
                {
                    return discord;
                }
            }

            return null;
        }

        private static void StartDiscordWithoutDeepLink()
        {
            // Use Discord updater launch flow to restore the existing app context instead of URI routing
            if (TryLaunchDiscordViaUpdater("Discord", "Discord.exe"))
            {
                return;
            }
            if (TryLaunchDiscordViaUpdater("DiscordPTB", "DiscordPTB.exe"))
            {
                return;
            }
            if (TryLaunchDiscordViaUpdater("DiscordCanary", "DiscordCanary.exe"))
            {
                return;
            }

            // Fall back to command-name launch strategies if updater entrypoints are unavailable
            string[] launchNames = { "discord", "discordptb", "discordcanary" };
            foreach (string launchName in launchNames)
            {
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = launchName,
                        UseShellExecute = true
                    });
                    return;
                }
                catch
                {
                    // Try next launch strategy
                }
            }
        }

        private static bool IsDiscordProcessRunning()
        {
            return GetDiscordProcesses().Any();
        }

        private static int GetDelayMilliseconds(DelayProfile profile)
        {
            switch (profile)
            {
                case DelayProfile.Fast:
                    return 150;
                case DelayProfile.Slow:
                    return 700;
                default:
                    return 400;
            }
        }

        private static IntPtr EnsureDiscordAlive(Process discord, string step)
        {
            // Guard null process reference during send sequence
            if (discord == null)
            {
                throw new DiscordExitedDuringSendException(step);
            }

            try
            {
                // Abort when process has exited
                if (discord.HasExited)
                {
                    throw new DiscordExitedDuringSendException(step);
                }

                IntPtr hWnd;
                // Abort when process loses a top level window or denies access to window metadata
                if (!TryGetMainWindowHandle(discord, out hWnd))
                {
                    throw new DiscordExitedDuringSendException(step);
                }

                return hWnd;
            }
            catch (InvalidOperationException)
            {
                throw new DiscordExitedDuringSendException(step);
            }
            catch (Win32Exception)
            {
                throw new DiscordExitedDuringSendException(step);
            }
        }

        private static string GetPasteKeys(PasteMode pasteMode)
        {
            switch (pasteMode)
            {
                case PasteMode.ShiftInsert:
                    return "+{INSERT}";
                default:
                    return "^v";
            }
        }

        private static void CaptureClipboard(out IDataObject clipboardData, out bool hadClipboardData)
        {
            clipboardData = null;
            hadClipboardData = false;

            for (int i = 0; i < ClipboardRetryCount; i++)
            {
                try
                {
                    clipboardData = Clipboard.GetDataObject();
                    hadClipboardData = clipboardData != null;
                    return;
                }
                catch (ExternalException)
                {
                    Thread.Sleep(ClipboardRetryDelayMs);
                }
            }
        }

        private static void SetClipboardImageWithRetry(Image image)
        {
            for (int i = 0; i < ClipboardRetryCount; i++)
            {
                try
                {
                    Clipboard.SetImage(image);
                    return;
                }
                catch (ExternalException)
                {
                    Thread.Sleep(ClipboardRetryDelayMs);
                }
            }

            // Final attempt lets any clipboard exception bubble to caller handling
            Clipboard.SetImage(image);
        }

        private static void RestoreClipboard(IDataObject clipboardData, bool hadClipboardData)
        {
            // Skip restore when there was no preexisting clipboard data
            if (!hadClipboardData)
            {
                return;
            }

            for (int i = 0; i < ClipboardRetryCount; i++)
            {
                try
                {
                    Clipboard.SetDataObject(clipboardData, true);
                    return;
                }
                catch (ExternalException)
                {
                    Thread.Sleep(ClipboardRetryDelayMs);
                }
            }
        }

        private static bool IsLikelyChatScreen(IntPtr hWnd, out string windowTitle)
        {
            windowTitle = GetWindowTitle(hWnd);
            // Treat unknown title as chat to avoid false blocks
            if (string.IsNullOrWhiteSpace(windowTitle))
            {
                // Unknown title is treated as chat to avoid false negatives
                return true;
            }

            string normalized = windowTitle.Trim().ToLowerInvariant();
            // Plain Discord title indicates non chat home style view
            if (normalized == "discord")
            {
                return false;
            }

            // Channel and DM markers strongly indicate chat context
            if (normalized.Contains("#") || normalized.Contains("@"))
            {
                return true;
            }

            return !NonChatTitleKeywords.Any(keyword => normalized.Contains(keyword));
        }

        private static string GetWindowTitle(IntPtr hWnd)
        {
            int length = GetWindowTextLength(hWnd);
            // Return empty string when title length is unavailable
            if (length <= 0)
            {
                return string.Empty;
            }

            var sb = new StringBuilder(length + 1);
            GetWindowText(hWnd, sb, sb.Capacity);
            return sb.ToString();
        }

        private static void ShowStatusToast(string title, string text, ToolTipIcon icon)
        {
            var notifyIcon = new NotifyIcon
            {
                Icon = SystemIcons.Application,
                Visible = true,
                BalloonTipTitle = title,
                BalloonTipText = text,
                BalloonTipIcon = icon
            };

            notifyIcon.ShowBalloonTip(3000);

            var cleanupThread = new Thread(() =>
            {
                Thread.Sleep(4000);
                try
                {
                    notifyIcon.Visible = false;
                    notifyIcon.Dispose();
                }
                catch
                {
                    // Ignore toast cleanup errors
                }
            });
            cleanupThread.IsBackground = true;
            cleanupThread.Start();
        }

        private static Process FindDiscordWithWindow()
        {
            return GetDiscordProcesses()
                .FirstOrDefault(p =>
                {
                    IntPtr hWnd;
                    // A zero handle means no interactive top level window is available
                    return TryGetMainWindowHandle(p, out hWnd);
                });
        }

        private static IEnumerable<Process> GetDiscordProcesses()
        {
            foreach (string processName in DiscordProcessNames)
            {
                Process[] processes;
                try
                {
                    processes = Process.GetProcessesByName(processName);
                }
                catch
                {
                    continue;
                }

                foreach (Process process in processes)
                {
                    yield return process;
                }
            }
        }

        private static void RestoreWindowState(IntPtr hWnd, int showCmd)
        {
            // Restore minimized maximized or normal state captured before activation
            switch (showCmd)
            {
                case SW_MINIMIZE:
                    ShowWindowAsync(hWnd, SW_MINIMIZE);
                    break;
                case SW_SHOWMAXIMIZED:
                    ShowWindowAsync(hWnd, SW_SHOWMAXIMIZED);
                    break;
                default:
                    ShowWindowAsync(hWnd, SW_SHOWNORMAL);
                    break;
            }
        }

        private static bool TryLaunchDiscordViaUpdater(string installFolderName, string processExeName)
        {
            try
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string updateExe = Path.Combine(localAppData, installFolderName, "Update.exe");
                // Skip launch strategy when updater path is missing
                if (!File.Exists(updateExe))
                {
                    return false;
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = updateExe,
                    Arguments = "--processStart " + processExeName,
                    UseShellExecute = false
                });
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool TryGetMainWindowHandle(Process process, out IntPtr hWnd)
        {
            hWnd = IntPtr.Zero;
            // Ignore races or access failures while scanning process list
            if (process == null)
            {
                return false;
            }

            try
            {
                hWnd = process.MainWindowHandle;
                return hWnd != IntPtr.Zero;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
            catch (Win32Exception)
            {
                return false;
            }
        }
    }
}

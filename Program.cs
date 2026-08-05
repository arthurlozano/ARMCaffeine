using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Drawing;
using System.Globalization;

namespace ARMCaffeine
{
    class TrayAppContext : ApplicationContext
    {
        // --- Power Request API ---
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct REASON_CONTEXT
        {
            public uint Version;
            public uint Flags;
            [MarshalAs(UnmanagedType.LPWStr)]
            public string SimpleReasonString;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr PowerCreateRequest(ref REASON_CONTEXT Context);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool PowerSetRequest(IntPtr PowerRequest, int RequestType);

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool PowerClearRequest(IntPtr PowerRequest, int RequestType);

        const int PowerRequestSystemRequired = 0;

        private IntPtr powerHandle = IntPtr.Zero;

        private NotifyIcon trayIcon;
        private ToolStripMenuItem batteryItem;
        private ToolStripMenuItem chargingItem;
        private ToolStripMenuItem startupItem;
        private ToolStripMenuItem languageItem;

        private const string RunKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        private const string PrefKey = @"SOFTWARE\ARMCaffeine";
        private const string AppName = "ARMCaffeine";

        private string currentLanguage = "English";

        public TrayAppContext()
        {
            trayIcon = new NotifyIcon
            {
                Text = AppName,
                Visible = true
            };

            // Atualiza ícone inicial e monitora mudanças de tema
            UpdateTrayIcon(trayIcon);
            MonitorThemeChanges(trayIcon);

            // Carregar idioma salvo ou do sistema
            LoadLanguage();

            var headerItem = new ToolStripMenuItem(LanguageResources.Translate("KeepAwakeHeader", currentLanguage)) { Enabled = false };
            batteryItem = new ToolStripMenuItem(LanguageResources.Translate("BatteryOption", currentLanguage)) { CheckOnClick = true };
            chargingItem = new ToolStripMenuItem(LanguageResources.Translate("ChargingOption", currentLanguage)) { CheckOnClick = true };

            // Restaurar preferências salvas
            LoadPreferences();

            // Salvar sempre que mudar
            batteryItem.CheckedChanged += (s, e) => SavePreferences();
            chargingItem.CheckedChanged += (s, e) => SavePreferences();

            startupItem = new ToolStripMenuItem(LanguageResources.Translate("StartupOption", currentLanguage)) { CheckOnClick = true };
            startupItem.Checked = IsStartupEnabled();
            startupItem.CheckedChanged += (s, e) => ToggleStartup(startupItem.Checked);

            // Menu de idiomas
            languageItem = new ToolStripMenuItem(LanguageResources.Translate("LanguageOption", currentLanguage));
            foreach (var lang in LanguageResources.SupportedLanguages)
            {
                var langItem = new ToolStripMenuItem(lang) { CheckOnClick = true };
                langItem.Checked = (lang == currentLanguage);
                langItem.Click += (s, e) =>
                {
                    currentLanguage = lang;
                    SaveLanguage();
                    UpdateMenuTexts();
                };
                languageItem.DropDownItems.Add(langItem);
            }

            var exitItem = new ToolStripMenuItem(LanguageResources.Translate("ExitOption", currentLanguage), null, (s, e) =>
            {
                ClearPowerRequest();
                trayIcon.Visible = false;
                Application.Exit();
            });

            var contextMenu = new ContextMenuStrip();
            contextMenu.Items.Add(headerItem);
            contextMenu.Items.Add(new ToolStripSeparator());
            contextMenu.Items.Add(batteryItem);
            contextMenu.Items.Add(chargingItem);
            contextMenu.Items.Add(new ToolStripSeparator());
            contextMenu.Items.Add(startupItem);
            contextMenu.Items.Add(new ToolStripSeparator());
            contextMenu.Items.Add(languageItem);
            contextMenu.Items.Add(new ToolStripSeparator());
            contextMenu.Items.Add(exitItem);

            trayIcon.ContextMenuStrip = contextMenu;

            var timer = new System.Windows.Forms.Timer { Interval = 5000 };
            timer.Tick += (s, e) => CheckPowerState();
            timer.Start();
        }

        private void CheckPowerState()
        {
            var status = SystemInformation.PowerStatus;
            bool onBattery = status.PowerLineStatus == PowerLineStatus.Offline;
            bool onCharging = status.PowerLineStatus == PowerLineStatus.Online;

            string powerStatus = onBattery ? LanguageResources.Translate("BatteryOption", currentLanguage)
                                           : onCharging ? LanguageResources.Translate("ChargingOption", currentLanguage)
                                           : "Unknown";

            string activeOptions = "";
            if (batteryItem.Checked) activeOptions += LanguageResources.Translate("BatteryOption", currentLanguage) + ", ";
            if (chargingItem.Checked) activeOptions += LanguageResources.Translate("ChargingOption", currentLanguage) + ", ";
            if (activeOptions.EndsWith(", ")) activeOptions = activeOptions[..^2];
            if (string.IsNullOrWhiteSpace(activeOptions))
                activeOptions = "None";

            trayIcon.Text = $"{AppName}\nStatus: {powerStatus}\nActive: {activeOptions}";

            if ((onBattery && batteryItem.Checked) || (onCharging && chargingItem.Checked))
            {
                SetPowerRequest();
            }
            else
            {
                ClearPowerRequest();
            }
        }

        private void SetPowerRequest()
        {
            if (powerHandle == IntPtr.Zero)
            {
                var reason = new REASON_CONTEXT
                {
                    Version = 0,
                    Flags = 0,
                    SimpleReasonString = "ARMCaffeine keeping system awake"
                };
                powerHandle = PowerCreateRequest(ref reason);
            }

            PowerSetRequest(powerHandle, PowerRequestSystemRequired);
        }

        private void ClearPowerRequest()
        {
            if (powerHandle != IntPtr.Zero)
            {
                PowerClearRequest(powerHandle, PowerRequestSystemRequired);
            }
        }

        // --- Persistência via Registro ---
        private void SavePreferences()
        {
            using (var key = Registry.CurrentUser.CreateSubKey(PrefKey))
            {
                key.SetValue("Battery", batteryItem.Checked ? 1 : 0);
                key.SetValue("Charging", chargingItem.Checked ? 1 : 0);
            }
        }

        private void LoadPreferences()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(PrefKey))
            {
                if (key != null)
                {
                    batteryItem.Checked = (int)(key.GetValue("Battery", 0)) == 1;
                    chargingItem.Checked = (int)(key.GetValue("Charging", 0)) == 1;
                }
            }
        }

        private void SaveLanguage()
        {
            using (var key = Registry.CurrentUser.CreateSubKey(PrefKey))
            {
                key.SetValue("Language", currentLanguage);
            }
        }

        private void LoadLanguage()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(PrefKey))
            {
                if (key != null)
                {
                    currentLanguage = key.GetValue("Language", "English").ToString();
                }
                else
                {
                    // tenta usar idioma do sistema
                    var sysLang = CultureInfo.CurrentUICulture.Name; // exemplo: "pt-BR"
                    switch (sysLang)
                    {
                        case "pt-BR":
                            currentLanguage = "Português (Brasil)";
                            break;
                        case "pt-PT":
                            currentLanguage = "Português (Portugal)";
                            break;
                        case "es-ES":
                            currentLanguage = "Español";
                            break;
                        case "it-IT":
                            currentLanguage = "Italiano";
                            break;
                        case "ja-JP":
                            currentLanguage = "日本語";
                            break;
                        case "de-DE":
                            currentLanguage = "Deutsch";
                            break;
                        case "zh-CN":
                        case "zh-TW":
                            currentLanguage = "中文";
                            break;
                        case "ko-KR":
                            currentLanguage = "한국어";
                            break;
                        case "hi-IN":
                            currentLanguage = "हिन्दी";
                            break;
                        default:
                            currentLanguage = "English";
                            break;
                    }
                }
            }
        }

        private void UpdateMenuTexts()
        {
            trayIcon.ContextMenuStrip.Items[0].Text = LanguageResources.Translate("KeepAwakeHeader", currentLanguage);
            batteryItem.Text = LanguageResources.Translate("BatteryOption", currentLanguage);
            chargingItem.Text = LanguageResources.Translate("ChargingOption", currentLanguage);
            startupItem.Text = LanguageResources.Translate("StartupOption", currentLanguage);
            languageItem.Text = LanguageResources.Translate("LanguageOption", currentLanguage);
            trayIcon.ContextMenuStrip.Items[^1].Text = LanguageResources.Translate("ExitOption", currentLanguage);

            foreach (ToolStripMenuItem item in languageItem.DropDownItems)
                item.Checked = (item.Text == currentLanguage);
        }

        private bool IsStartupEnabled()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(RunKey, false))
            {
                return key?.GetValue(AppName) != null;
            }
        }

        private void ToggleStartup(bool enable)
        {
            using (var key = Registry.CurrentUser.OpenSubKey(RunKey, true))
            {
                if (enable)
                {
                    string exePath = Application.ExecutablePath;
                    key.SetValue(AppName, exePath);
                }
                else
                {
                    key.DeleteValue(AppName, false);
                }
            }
        }

        // --- Tema claro/escuro ---
        private static bool IsDarkMode()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            {
                var value = key?.GetValue("SystemUsesLightTheme");
                return value is int intValue && intValue == 0; // 0 = escuro
            }
        }

        private static void UpdateTrayIcon(NotifyIcon trayIcon)
        {
            if (IsDarkMode())
                trayIcon.Icon = Properties.Resources.ARMCaffeine_White;
            else
                trayIcon.Icon = Properties.Resources.ARMCaffeine_Black;
        }

        private static void MonitorThemeChanges(NotifyIcon trayIcon)
        {
            SystemEvents.UserPreferenceChanged += (s, e) =>
            {
                if (e.Category == UserPreferenceCategory.General)
                    UpdateTrayIcon(trayIcon);
            };
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Verifica se foi iniciado pelo Windows (auto-start)
            var args = Environment.GetCommandLineArgs();
            bool autoStart = args.Length > 1 && args[1] == "/autostart";

            if (!autoStart)
            {
                using (var splash = new SplashForm())
                {
                    splash.ShowDialog();
                }
            }

            Application.Run(new TrayAppContext());
        }
    }
}

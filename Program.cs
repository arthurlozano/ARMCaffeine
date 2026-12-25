using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;
using System.Drawing;
using System.Globalization;
using System.Threading;
using System.IO;
using System.Reflection;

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

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CloseHandle(IntPtr hObject);

        // POWER_REQUEST_TYPE: DisplayRequired=0, SystemRequired=1,
        // AwayModeRequired=2, ExecutionRequired=3. O valor antigo (0)
        // pedia a tela acesa, não o sistema trabalhando.
        const int PowerRequestSystemRequired = 1;
        // ExecutionRequired=3: no Modern Standby (S0) impede a suspensão do
        // processo; implica SystemRequired. Não segura a tela.
        const int PowerRequestExecutionRequired = 3;
        // Sem esta flag o Windows espera o formato detalhado (módulo + ID de
        // recurso) e PowerCreateRequest falha; com ela, vale SimpleReasonString.
        const uint PowerRequestContextSimpleString = 0x1;
        private static readonly IntPtr InvalidHandle = new IntPtr(-1);

        private IntPtr powerHandle = IntPtr.Zero;
        private bool powerRequestActive;
        private bool executionRequestActive;
        private string lastLoggedState = "";
        private int lastPowerError;
        private System.Windows.Forms.Timer timer = null!;
        private bool shutdownDone;

        private NotifyIcon trayIcon = null!;
        private ToolStripMenuItem batteryItem = null!;
        private ToolStripMenuItem chargingItem = null!;
        private ToolStripMenuItem startupItem = null!;
        private ToolStripMenuItem languageItem = null!;

        private const string RunKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        private const string PrefKey = @"SOFTWARE\ARMCaffeine";
        private const string AppName = "ARMCaffeine";
        private static readonly string AppVersion =
            Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.1.0";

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

            // Salvar e reaplicar na hora sempre que mudar
            batteryItem.CheckedChanged += (s, e) => { SavePreferences(); CheckPowerState(); };
            chargingItem.CheckedChanged += (s, e) => { SavePreferences(); CheckPowerState(); };

            startupItem = new ToolStripMenuItem(LanguageResources.Translate("StartupOption", currentLanguage)) { CheckOnClick = true };
            startupItem.Checked = IsStartupEnabled();
            // Migra valor antigo gravado sem aspas e sem /autostart.
            if (startupItem.Checked) ToggleStartup(true);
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

            var versionItem = new ToolStripMenuItem($"{AppName} v{AppVersion}") { Enabled = false };
            var exitItem = new ToolStripMenuItem(LanguageResources.Translate("ExitOption", currentLanguage), null, (s, e) =>
            {
                Shutdown();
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
            contextMenu.Items.Add(versionItem);
            contextMenu.Items.Add(exitItem);

            trayIcon.ContextMenuStrip = contextMenu;

            timer = new System.Windows.Forms.Timer { Interval = 5000 };
            timer.Tick += (s, e) => CheckPowerState();
            timer.Start();
            // Primeira checagem imediata, sem esperar o primeiro tick.
            CheckPowerState();
        }

        private void CheckPowerState()
        {
            var status = SystemInformation.PowerStatus;
            bool onBattery = status.PowerLineStatus == PowerLineStatus.Offline;
            bool onCharging = status.PowerLineStatus == PowerLineStatus.Online;

            bool desired = (onBattery && batteryItem.Checked) || (onCharging && chargingItem.Checked);
            if (desired)
                SetPowerRequest();
            else
                ClearPowerRequest();

            string powerStatus = onBattery ? LanguageResources.Translate("BatteryOption", currentLanguage)
                                           : onCharging ? LanguageResources.Translate("ChargingOption", currentLanguage)
                                           : "Unknown";

            string activeOptions = "";
            if (batteryItem.Checked) activeOptions += LanguageResources.Translate("BatteryOption", currentLanguage) + ", ";
            if (chargingItem.Checked) activeOptions += LanguageResources.Translate("ChargingOption", currentLanguage) + ", ";
            if (activeOptions.EndsWith(", ")) activeOptions = activeOptions[..^2];
            if (string.IsNullOrWhiteSpace(activeOptions))
                activeOptions = "None";

            // Tooltip reflete o estado confirmado pela API, não só a opção marcada.
            string holding = powerRequestActive ? "Yes"
                : desired && lastPowerError != 0 ? $"Error {lastPowerError}"
                : "No";
            string text = $"{AppName} v{AppVersion}\nStatus: {powerStatus}\nActive: {activeOptions}\nHolding awake: {holding}";
            LogStateChange(desired, holding);
            trayIcon.Text = text.Length <= 127 ? text : text[..127];
        }

        private bool SetPowerRequest()
        {
            if (powerRequestActive && executionRequestActive)
                return true;

            if (powerHandle == IntPtr.Zero || powerHandle == InvalidHandle)
            {
                var reason = new REASON_CONTEXT
                {
                    Version = 0, // POWER_REQUEST_CONTEXT_VERSION
                    Flags = PowerRequestContextSimpleString,
                    SimpleReasonString = "ARMCaffeine keeping system awake"
                };
                powerHandle = PowerCreateRequest(ref reason);
                if (powerHandle == IntPtr.Zero || powerHandle == InvalidHandle)
                {
                    lastPowerError = Marshal.GetLastWin32Error();
                    powerHandle = IntPtr.Zero; // permite tentar de novo no próximo tick
                    return false;
                }
            }

            // SystemRequired + ExecutionRequired: a tela pode apagar
            // normalmente, o sistema e o processo continuam trabalhando.
            // Nada de PowerRequestDisplayRequired.
            if (!powerRequestActive && !PowerSetRequest(powerHandle, PowerRequestSystemRequired))
            {
                lastPowerError = Marshal.GetLastWin32Error();
                return false;
            }
            powerRequestActive = true;
            if (!executionRequestActive && !PowerSetRequest(powerHandle, PowerRequestExecutionRequired))
            {
                lastPowerError = Marshal.GetLastWin32Error();
                return false;
            }
            executionRequestActive = true;
            lastPowerError = 0;
            return true;
        }

        private bool ClearPowerRequest()
        {
            if (!powerRequestActive && !executionRequestActive)
                return true;
            if (powerHandle == IntPtr.Zero || powerHandle == InvalidHandle)
            {
                powerRequestActive = false;
                executionRequestActive = false;
                return true;
            }
            if (executionRequestActive && !PowerClearRequest(powerHandle, PowerRequestExecutionRequired))
            {
                lastPowerError = Marshal.GetLastWin32Error();
                return false;
            }
            executionRequestActive = false;
            if (powerRequestActive && !PowerClearRequest(powerHandle, PowerRequestSystemRequired))
            {
                lastPowerError = Marshal.GetLastWin32Error();
                return false;
            }
            powerRequestActive = false;
            lastPowerError = 0;
            return true;
        }

        // Log simples só em mudança de estado/erro, sem spam a cada tick.
        private void LogStateChange(bool desired, string holding)
        {
            string state = $"desired={desired} holding={holding} error={lastPowerError}";
            if (state == lastLoggedState)
                return;
            lastLoggedState = state;
            try
            {
                string dir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    AppName);
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "log.txt");
                var info = new FileInfo(path);
                if (info.Exists && info.Length > 256 * 1024)
                {
                    string old = path + ".old";
                    if (File.Exists(old)) File.Delete(old);
                    File.Move(path, old);
                }
                File.AppendAllText(path,
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} v{AppVersion} {state}{Environment.NewLine}");
            }
            catch
            {
                // Log nunca pode derrubar o utilitário.
            }
        }

        private void Shutdown()
        {
            if (shutdownDone)
                return;
            shutdownDone = true;
            timer?.Stop();
            ClearPowerRequest();
            if (powerHandle != IntPtr.Zero && powerHandle != InvalidHandle)
            {
                // Fechar o handle também libera qualquer pedido restante.
                CloseHandle(powerHandle);
                powerHandle = IntPtr.Zero;
                powerRequestActive = false;
                executionRequestActive = false;
            }
            trayIcon.Visible = false;
            trayIcon.Dispose();
            timer?.Dispose();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                Shutdown();
            base.Dispose(disposing);
        }

        // --- Persistência via Registro ---
        private void SavePreferences()
        {
            using (var key = Registry.CurrentUser.CreateSubKey(PrefKey))
            {
                key!.SetValue("Battery", batteryItem.Checked ? 1 : 0);
                key.SetValue("Charging", chargingItem.Checked ? 1 : 0);
            }
        }

        private void LoadPreferences()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(PrefKey))
            {
                if (key != null)
                {
                    batteryItem.Checked = Convert.ToInt32(key.GetValue("Battery", 0)) == 1;
                    chargingItem.Checked = Convert.ToInt32(key.GetValue("Charging", 0)) == 1;
                }
            }
        }

        private void SaveLanguage()
        {
            using (var key = Registry.CurrentUser.CreateSubKey(PrefKey))
            {
                key!.SetValue("Language", currentLanguage);
            }
        }

        private void LoadLanguage()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(PrefKey))
            {
                if (key != null)
                {
                    var saved = key.GetValue("Language", "English")?.ToString();
                    currentLanguage = saved != null && LanguageResources.SupportedLanguages.Contains(saved)
                        ? saved : "English";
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
            trayIcon.ContextMenuStrip!.Items[0].Text = LanguageResources.Translate("KeepAwakeHeader", currentLanguage);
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
                if (key == null)
                    return;
                if (enable)
                {
                    // Aspas para caminhos com espaço e /autostart para não
                    // mostrar a splash quando o Windows inicia o app.
                    key.SetValue(AppName, $"\"{Application.ExecutablePath}\" /autostart");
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
            // Instância única: duas cópias disputando o mesmo pedido só
            // confundem o powercfg e o menu da bandeja.
            using var mutex = new Mutex(true, @"Local\ARMCaffeine", out bool createdNew);
            if (!createdNew)
                return;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Verifica se foi iniciado pelo Windows (auto-start)
            var args = Environment.GetCommandLineArgs();
            bool autoStart = args.Length > 1 && args[1] == "/autostart";

            // Cria o contexto antes da splash: o pedido de energia já entra
            // na abertura, sem esperar a animação terminar.
            var context = new TrayAppContext();

            if (!autoStart)
            {
                // Splash não modal: a bandeja responde durante a animação e
                // o pedido de energia já entrou na criação do contexto.
                var splash = new SplashForm();
                splash.FormClosed += (s, e) => splash.Dispose();
                splash.Show();
            }

            Application.Run(context);
        }
    }
}

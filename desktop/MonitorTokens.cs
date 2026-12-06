using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MonitorTokensDesktop
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool first;
            using (var mutex = new Mutex(true, "Local\\MonitorTokensESP32Desktop", out first))
            {
                if (!first) { MessageBox.Show("O monitor já está aberto. Procure o ícone na área de notificação do Windows.", "Monitor ESP32"); return; }
                try
                {
                    using (var form = new MonitorForm())
                    {
                        // Renderização local opcional para conferir o layout sem iniciar o servidor.
                        if (Array.IndexOf(args, "--preview") >= 0)
                        {
                            form.CreateControl();
                            using (var bitmap = new Bitmap(form.Width, form.Height))
                            {
                                form.DrawToBitmap(bitmap, form.ClientRectangle);
                                bitmap.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "desktop-preview.png"));
                            }
                            return;
                        }
                        form.StartMinimized = Array.IndexOf(args, "--minimized") >= 0;
                        Application.Run(form);
                    }
                }
                catch (Exception error) { MessageBox.Show(error.Message, "Não foi possível abrir o monitor", MessageBoxButtons.OK, MessageBoxIcon.Error); }
            }
        }
    }

    sealed class MonitorForm : Form
    {
        readonly string root = AppDomain.CurrentDomain.BaseDirectory;
        readonly HttpClient http;
        readonly Label status = new Label();
        readonly TextBox log = new TextBox();
        readonly Button start = new Button();
        readonly Button stop = new Button();
        readonly CheckBox startup = new CheckBox();
        readonly NotifyIcon tray;
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        Process child;
        ProcessJob job;
        bool checking, starting, exiting, settingStartup;
        DateTime nextRestart = DateTime.MinValue;
        bool maintainServer = true;
        string panelUrl;
        public bool StartMinimized;

        public MonitorForm()
        {
            Text = "Monitor ESP32 — Servidor";
            ClientSize = new Size(600, 420);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10);
            BackColor = Color.FromArgb(20, 27, 40);
            ForeColor = Color.FromArgb(231, 237, 244);
            Icon = SystemIcons.Application;
            var title = new Label { Text = "Monitor ESP32", Font = new Font("Segoe UI", 21, FontStyle.Bold), AutoSize = true, Location = new Point(22, 18) };
            Controls.Add(title);
            Controls.Add(new Label { Text = "Servidor intermediário do Codex para o display OLED", AutoSize = true, Location = new Point(24, 66) });
            status.SetBounds(24, 104, 550, 48);
            status.Text = "Verificando servidor…";
            status.ForeColor = Color.FromArgb(110, 231, 183);
            Controls.Add(status);
            int port;
            if (!int.TryParse(Environment.GetEnvironmentVariable("MONITOR_PORT"), out port) || port < 1 || port > 65535) port = 8765;
            panelUrl = "http://127.0.0.1:" + port;
            Controls.Add(new Label { Text = "Painel local: " + panelUrl, AutoSize = true, Location = new Point(24, 158) });
            SetupButton(start, "Iniciar", 24, async delegate { maintainServer = true; nextRestart = DateTime.MinValue; await RefreshState(true); });
            SetupButton(stop, "Parar", 157, delegate { maintainServer = false; StopOwned(); SetStatus("Servidor parado por você.", false); });
            var open = new Button();
            SetupButton(open, "Abrir painel", 290, delegate { OpenPanel(); });
            var minimize = new Button();
            SetupButton(minimize, "Minimizar", 423, delegate { HideToTray(); });
            stop.Enabled = false;
            startup.SetBounds(24, 246, 550, 26);
            startup.Text = "Iniciar automaticamente ao entrar no Windows";
            startup.AutoSize = false;
            settingStartup = true;
            startup.Checked = IsStartupEnabled();
            settingStartup = false;
            startup.CheckedChanged += StartupChanged;
            Controls.Add(startup);
            log.SetBounds(24, 284, 552, 82);
            log.Multiline = true;
            log.ReadOnly = true;
            log.ScrollBars = ScrollBars.Vertical;
            log.BackColor = Color.FromArgb(31, 41, 55);
            log.ForeColor = ForeColor;
            log.BorderStyle = BorderStyle.FixedSingle;
            Controls.Add(log);
            Controls.Add(new Label { Text = "Fechar a janela mantém o monitor na área de notificação.", AutoSize = true, Location = new Point(24, 384), Font = new Font("Segoe UI", 9) });
            var menu = new ContextMenuStrip();
            menu.Items.Add("Mostrar monitor", null, delegate { ShowWindow(); });
            menu.Items.Add("Abrir painel", null, delegate { OpenPanel(); });
            menu.Items.Add("Sair e parar servidor", null, delegate { exiting = true; Close(); });
            tray = new NotifyIcon { Icon = Icon, Text = "Monitor ESP32", ContextMenuStrip = menu, Visible = false };
            tray.DoubleClick += delegate { ShowWindow(); };
            timer.Interval = 5000;
            timer.Tick += async delegate { await RefreshState(false); };
            Shown += async delegate { tray.Visible = true; if (StartMinimized) HideToTray(); timer.Start(); await RefreshState(true); };
            FormClosing += delegate(object sender, FormClosingEventArgs e)
            {
                if (!exiting && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; HideToTray(); return; }
                exiting = true;
                timer.Stop();
                StopOwned();
                tray.Visible = false;
            };
            http = new HttpClient(new HttpClientHandler { UseProxy = false });
            http.Timeout = TimeSpan.FromSeconds(2);
        }

        void SetupButton(Button button, string text, int x, EventHandler handler)
        {
            button.SetBounds(x, 199, 123, 34);
            button.Text = text;
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = Color.FromArgb(38, 52, 69);
            button.ForeColor = ForeColor;
            button.Click += handler;
            Controls.Add(button);
        }

        async Task RefreshState(bool requested)
        {
            if (checking || starting || exiting) return;
            checking = true;
            try
            {
                Dictionary<string, object> metrics = null;
                bool occupied = false;
                try
                {
                    using (var response = await http.GetAsync(panelUrl + "/metrics"))
                    {
                        occupied = true;
                        if (response.IsSuccessStatusCode)
                        {
                            var json = await response.Content.ReadAsStringAsync();
                            if (json.Length < 8192) metrics = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
                        }
                    }
                }
                catch (HttpRequestException) { }
                catch (TaskCanceledException) { }
                catch (ArgumentException) { }
                catch (InvalidOperationException) { }
                if (exiting) return;
                object source;
                if (metrics != null && metrics.TryGetValue("source", out source) && Convert.ToString(source) == "codex_app_server")
                {
                    bool owned = child != null && !child.HasExited;
                    string serverStatus = metrics.ContainsKey("status") ? Convert.ToString(metrics["status"]) : "unavailable";
                    if (serverStatus == "ok") SetStatus("Conectado ao Codex. Dados disponíveis para o ESP32." + (owned ? "" : "\nServidor já estava ativo em outro processo."), true);
                    else SetStatus("Servidor ativo; aguardando uma leitura válida do Codex.\nConfira o login da conta se a espera continuar.", false);
                    start.Enabled = false;
                    stop.Enabled = owned;
                    return;
                }
                if (occupied)
                {
                    SetStatus("A porta do monitor está sendo usada por outro serviço.", false);
                    return;
                }
                if (child != null && !child.HasExited) { SetStatus("Iniciando servidor e consultando o Codex…", false); return; }
                start.Enabled = true;
                stop.Enabled = false;
                if (maintainServer && (requested || DateTime.UtcNow >= nextRestart)) StartServer();
                else SetStatus(maintainServer ? "Servidor indisponível. Nova tentativa em até 30 segundos." : "Servidor parado por você.", false);
            }
            catch (Exception error) { AppendLog(error.Message); SetStatus("Não foi possível consultar o servidor.", false); }
            finally { checking = false; }
        }

        void StartServer()
        {
            starting = true;
            nextRestart = DateTime.UtcNow.AddSeconds(30);
            try
            {
                StopOwned();
                string launcher = Path.Combine(root, "Iniciar-Monitor.ps1");
                if (!File.Exists(launcher) || !File.Exists(Path.Combine(root, "bridge", "server.mjs"))) throw new FileNotFoundException("Mantenha o executável na pasta do projeto, junto de Iniciar-Monitor.ps1 e bridge.");
                job = new ProcessJob();
                var info = new ProcessStartInfo
                {
                    FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "WindowsPowerShell", "v1.0", "powershell.exe"),
                    Arguments = "-NoProfile -ExecutionPolicy Bypass -File \"" + launcher + "\"",
                    WorkingDirectory = root,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                child = new Process { StartInfo = info };
                child.OutputDataReceived += delegate(object sender, DataReceivedEventArgs e) { if (e.Data != null) AppendLog(e.Data); };
                child.ErrorDataReceived += delegate(object sender, DataReceivedEventArgs e) { if (e.Data != null) AppendLog(e.Data); };
                child.Start();
                job.Assign(child);
                child.BeginOutputReadLine();
                child.BeginErrorReadLine();
                start.Enabled = false;
                stop.Enabled = true;
                SetStatus("Iniciando servidor e consultando o Codex…", false);
                AppendLog("Servidor iniciado em segundo plano.");
            }
            catch (Exception error) { StopOwned(); AppendLog(error.Message); SetStatus("Falha ao iniciar. Confira a mensagem abaixo.", false); start.Enabled = true; }
            finally { starting = false; }
        }

        void StopOwned()
        {
            if (job != null) { job.Dispose(); job = null; }
            if (child != null)
            {
                try { if (!child.HasExited) child.Kill(); } catch (InvalidOperationException) { } catch (System.ComponentModel.Win32Exception) { }
                child.Dispose(); child = null;
            }
            stop.Enabled = false;
        }

        void SetStatus(string text, bool ok)
        {
            status.Text = text;
            status.ForeColor = ok ? Color.FromArgb(110, 231, 183) : Color.FromArgb(251, 191, 36);
        }
        void AppendLog(string line)
        {
            if (IsDisposed || Disposing || !IsHandleCreated) return;
            if (InvokeRequired) { try { BeginInvoke(new Action<string>(AppendLog), line); } catch (InvalidOperationException) { } return; }
            if (log.TextLength > 12000) log.Clear();
            log.AppendText(line + Environment.NewLine);
        }
        void OpenPanel() { try { Process.Start(new ProcessStartInfo(panelUrl) { UseShellExecute = true }); } catch (Exception error) { AppendLog(error.Message); } }
        void HideToTray() { tray.Visible = true; Hide(); }
        void ShowWindow() { Show(); WindowState = FormWindowState.Normal; Activate(); }
        bool IsStartupEnabled()
        {
            using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
            { return key != null && Convert.ToString(key.GetValue("MonitorTokensESP32")) == StartupCommand(); }
        }
        string StartupCommand() { return "\"" + Application.ExecutablePath + "\" --minimized"; }
        void StartupChanged(object sender, EventArgs e)
        {
            if (settingStartup) return;
            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                {
                    if (startup.Checked) key.SetValue("MonitorTokensESP32", StartupCommand(), RegistryValueKind.String);
                    else if (Convert.ToString(key.GetValue("MonitorTokensESP32")) == StartupCommand()) key.DeleteValue("MonitorTokensESP32", false);
                }
                AppendLog(startup.Checked ? "Inicialização automática ativada para este usuário." : "Inicialização automática desativada.");
            }
            catch (Exception error)
            {
                settingStartup = true; startup.Checked = IsStartupEnabled(); settingStartup = false;
                AppendLog("Não foi possível configurar o início automático: " + error.Message);
            }
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing) { timer.Dispose(); StopOwned(); tray.Dispose(); http.Dispose(); }
            base.Dispose(disposing);
        }
    }

    // Um job do Windows limita Parar/Sair apenas aos processos iniciados pelo app.
    sealed class ProcessJob : IDisposable
    {
        IntPtr handle;
        [StructLayout(LayoutKind.Sequential)] struct BasicLimits
        {
            public long ProcessTime, JobTime;
            public uint Flags;
            public UIntPtr MinimumWorkingSet, MaximumWorkingSet;
            public uint ActiveProcesses;
            public UIntPtr Affinity;
            public uint Priority, Scheduling;
        }
        [StructLayout(LayoutKind.Sequential)] struct IoCounters { public ulong ReadOps, WriteOps, OtherOps, ReadBytes, WriteBytes, OtherBytes; }
        [StructLayout(LayoutKind.Sequential)] struct ExtendedLimits
        {
            public BasicLimits Basic;
            public IoCounters Io;
            public UIntPtr ProcessMemory, JobMemory, PeakProcessMemory, PeakJobMemory;
        }
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern IntPtr CreateJobObject(IntPtr attributes, string name);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetInformationJobObject(IntPtr job, int infoClass, IntPtr info, uint length);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
        public ProcessJob()
        {
            handle = CreateJobObject(IntPtr.Zero, null);
            if (handle == IntPtr.Zero) throw new System.ComponentModel.Win32Exception();
            var limits = new ExtendedLimits(); limits.Basic.Flags = 0x2000;
            int size = Marshal.SizeOf(limits);
            IntPtr memory = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.StructureToPtr(limits, memory, false);
                if (!SetInformationJobObject(handle, 9, memory, (uint)size)) { int error = Marshal.GetLastWin32Error(); Dispose(); throw new System.ComponentModel.Win32Exception(error); }
            }
            finally { Marshal.FreeHGlobal(memory); }
        }
        public void Assign(Process process) { if (!AssignProcessToJobObject(handle, process.Handle)) throw new System.ComponentModel.Win32Exception(); }
        public void Dispose() { if (handle != IntPtr.Zero) { CloseHandle(handle); handle = IntPtr.Zero; } }
    }
}

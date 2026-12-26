using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("ARSES SOUND PRO")]
[assembly: AssemblyProduct("ARSES SOUND PRO")]
[assembly: AssemblyCompany("BORTECH Yazılım")]
[assembly: AssemblyVersion("1.2.5.0")]

namespace ArsesSoundPro
{
    public class SplashForm : Form
    {
        private System.Windows.Forms.Timer animTimer;
        private ProgressBar bar;
        private Label subLabel;
        private int ticks = 0;
        private bool setupMode;

        public SplashForm(bool isSetup)
        {
            setupMode = isSetup;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(420, 180);
            BackColor = Color.FromArgb(13, 13, 13);
            Opacity = 0.96;
            TopMost = true;
            ShowInTaskbar = isSetup;

            Label title = new Label
            {
                Text = "ARSES SOUND PRO",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = Color.FromArgb(57, 255, 20),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 65
            };

            subLabel = new Label
            {
                Text = isSetup ? "İlk kurulum hazırlanıyor..." : "Müzik & Medya Motoru Başlatılıyor...",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Color.Silver,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 40
            };

            bar = new ProgressBar
            {
                Location = new Point(40, 120),
                Size = new Size(340, 14),
                Style = ProgressBarStyle.Continuous,
                Minimum = 0,
                Maximum = 100,
                Value = 0
            };

            Controls.Add(bar);
            Controls.Add(subLabel);
            Controls.Add(title);

            if (!isSetup)
            {
                animTimer = new System.Windows.Forms.Timer { Interval = 25 };
                animTimer.Tick += OnTick;
                animTimer.Start();
            }
            else
            {
                Shown += (s, e) => StartAutoSetup();
            }
        }

        private void OnTick(object sender, EventArgs e)
        {
            ticks++;
            if (bar.Value < 100)
                bar.Value = Math.Min(100, ticks * 3 + 10);

            if (ticks >= 28)
            {
                Opacity = Math.Max(0.0, Opacity - 0.12);
                if (Opacity <= 0.05)
                {
                    animTimer.Stop();
                    Close();
                }
            }
        }

        private void UpdateStatus(string text, int percent)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => UpdateStatus(text, percent)));
                return;
            }
            subLabel.Text = text;
            bar.Value = Math.Max(0, Math.Min(100, percent));
        }

        private void StartAutoSetup()
        {
            Thread t = new Thread(() =>
            {
                try
                {
                    ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
                    string baseDir = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                        "ARSES SOUND PRO"
                    );
                    Directory.CreateDirectory(baseDir);

                    string selfExe = Application.ExecutablePath;
                    string targetExe = Path.Combine(baseDir, "ARSES_SOUND_PRO.exe");
                    if (!selfExe.Equals(targetExe, StringComparison.OrdinalIgnoreCase))
                    {
                        File.Copy(selfExe, targetExe, true);
                    }

                    string script = Path.Combine(baseDir, "desktop_app.py");
                    string pythonDir = Path.Combine(baseDir, ".tools", "python");
                    string python = null;
                    string pythonw = null;

                    UpdateStatus("1/4: Uygulama dosyaları indiriliyor...", 15);
                    string tempZip = Path.Combine(Path.GetTempPath(), "arses_pkg.zip");
                    using (WebClient wc = new WebClient())
                    {
                        wc.Headers.Add("User-Agent", "ARSES-SOUND-PRO");
                        wc.DownloadFile("https://github.com/borayurtsevenofficial/ARSES_SOUND_PRO/releases/latest/download/guncelleme.zip", tempZip);
                    }
                    using (ZipArchive archive = ZipFile.OpenRead(tempZip))
                    {
                        foreach (ZipArchiveEntry entry in archive.Entries)
                        {
                            if (string.IsNullOrEmpty(entry.Name)) continue;
                            if (entry.Name.Equals("ARSES_SOUND_PRO.exe", StringComparison.OrdinalIgnoreCase)) continue;
                            string destPath = Path.Combine(baseDir, entry.FullName);
                            Directory.CreateDirectory(Path.GetDirectoryName(destPath));
                            entry.ExtractToFile(destPath, true);
                        }
                    }
                    if (File.Exists(tempZip)) File.Delete(tempZip);

                    UpdateStatus("2/4: Python kontrol ediliyor...", 35);
                    if (!Program.FindPython(baseDir, out python, out pythonw))
                    {
                        UpdateStatus("2/4: Python bulunamadı, indiriliyor...", 45);
                        Directory.CreateDirectory(pythonDir);
                        python = Path.Combine(pythonDir, "python.exe");
                        pythonw = Path.Combine(pythonDir, "pythonw.exe");
                        string pyZip = Path.Combine(Path.GetTempPath(), "py_embed.zip");
                        using (WebClient wc = new WebClient())
                        {
                            wc.Headers.Add("User-Agent", "ARSES-SOUND-PRO");
                            wc.DownloadFile("https://www.python.org/ftp/python/3.11.9/python-3.11.9-embed-amd64.zip", pyZip);
                        }
                        ZipFile.ExtractToDirectory(pyZip, pythonDir);
                        if (File.Exists(pyZip)) File.Delete(pyZip);

                        string pthFile = Path.Combine(pythonDir, "python311._pth");
                        if (File.Exists(pthFile))
                        {
                            string pthContent = File.ReadAllText(pthFile).Replace("#import site", "import site");
                            File.WriteAllText(pthFile, pthContent);
                        }

                        UpdateStatus("3/4: Paket yöneticisi (pip) kuruluyor...", 60);
                        string getPip = Path.Combine(Path.GetTempPath(), "get-pip.py");
                        using (WebClient wc = new WebClient())
                        {
                            wc.Headers.Add("User-Agent", "ARSES-SOUND-PRO");
                            wc.DownloadFile("https://bootstrap.pypa.io/get-pip.py", getPip);
                        }
                        RunHidden(python, "\"" + getPip + "\" --no-warn-script-location", pythonDir);
                        if (File.Exists(getPip)) File.Delete(getPip);
                    }

                    UpdateStatus("3/4: Eksik kütüphaneler kontrol ediliyor...", 70);
                    string pyWorkDir = Path.GetDirectoryName(python);
                    string[,] pkgs = new string[,] {
                        { "fastapi", "fastapi" },
                        { "uvicorn", "uvicorn" },
                        { "webview", "pywebview" },
                        { "yt_dlp", "yt-dlp" },
                        { "imageio_ffmpeg", "imageio-ffmpeg" }
                    };
                    string missing = "";
                    for (int i = 0; i < pkgs.GetLength(0); i++)
                    {
                        if (RunHiddenExitCode(python, "-c \"import " + pkgs[i, 0] + "\"", pyWorkDir) != 0)
                        {
                            missing += " " + pkgs[i, 1];
                        }
                    }
                    if (!string.IsNullOrWhiteSpace(missing))
                    {
                        UpdateStatus("4/4: Eksik kütüphaneler yükleniyor:" + missing, 82);
                        RunHidden(python, "-m pip install --no-warn-script-location" + missing, pyWorkDir);
                    }

                    UpdateStatus("Kısayollar oluşturuluyor...", 95);
                    RunHidden("icacls", "\"" + baseDir + "\" /grant *S-1-5-32-545:(OI)(CI)M /T /C /Q", baseDir);
                    CreateShortcut(
                        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), "ARSES SOUND PRO.lnk"),
                        targetExe,
                        baseDir,
                        Path.Combine(baseDir, "app_icon.ico")
                    );
                    CreateShortcut(
                        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "ARSES SOUND PRO.lnk"),
                        targetExe,
                        baseDir,
                        Path.Combine(baseDir, "app_icon.ico")
                    );
                    RegisterControlPanel(baseDir, targetExe);
                    CreateShortcut(
                        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.StartMenu), "Programs", "ARSES SOUND PRO.lnk"),
                        targetExe,
                        baseDir,
                        Path.Combine(baseDir, "app_icon.ico")
                    );

                    UpdateStatus("Hazır! Uygulama başlatılıyor...", 100);
                    Thread.Sleep(400);

                    Process.Start(new ProcessStartInfo
                    {
                        FileName = pythonw,
                        Arguments = "\"" + script + "\"",
                        WorkingDirectory = baseDir,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    });

                    Invoke(new Action(() => Close()));
                }
                catch (Exception ex)
                {
                    Invoke(new Action(() =>
                    {
                        MessageBox.Show("Kurulum hatası:\n" + ex.Message, "ARSES SOUND PRO", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        Close();
                    }));
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private static void RunHidden(string fileName, string arguments, string workingDir)
        {
            RunHiddenExitCode(fileName, arguments, workingDir);
        }

        private static int RunHiddenExitCode(string fileName, string arguments, string workingDir)
        {
            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                WorkingDirectory = workingDir,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (Process p = Process.Start(psi))
            {
                p.WaitForExit();
                return p.ExitCode;
            }
        }

        private static void RegisterControlPanel(string baseDir, string targetExe)
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\ARSES_SOUND_PRO"))
                {
                    if (key == null) return;
                    key.SetValue("DisplayName", "ARSES SOUND PRO");
                    key.SetValue("Publisher", "BORTECH Yazılım");
                    key.SetValue("DisplayVersion", "1.2.5");
                    key.SetValue("DisplayIcon", targetExe);
                    key.SetValue("InstallLocation", baseDir);
                    key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    string uninst = "cmd.exe /c taskkill /f /im pythonw.exe 2>nul & rmdir /s /q \"" + baseDir + "\" & del /f /q \"%PUBLIC%\\Desktop\\ARSES SOUND PRO.lnk\" 2>nul & reg delete \"HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\ARSES_SOUND_PRO\" /f";
                    key.SetValue("UninstallString", uninst);
                }
            }
            catch { }
        }

        private static void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string iconPath)
        {
            try
            {
                string dir = Path.GetDirectoryName(shortcutPath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                dynamic shell = Activator.CreateInstance(shellType);
                dynamic shortcut = shell.CreateShortcut(shortcutPath);
                shortcut.TargetPath = targetPath;
                shortcut.WorkingDirectory = workingDir;
                if (File.Exists(iconPath))
                    shortcut.IconLocation = iconPath;
                shortcut.Save();
                System.Runtime.InteropServices.Marshal.ReleaseComObject(shortcut);
                System.Runtime.InteropServices.Marshal.ReleaseComObject(shell);
            }
            catch { }
        }
    }

    static class Program
    {
        public static bool FindPython(string baseDir, out string pythonExe, out string pythonwExe)
        {
            string localPy = Path.Combine(baseDir, ".tools", "python", "python.exe");
            string localPyw = Path.Combine(baseDir, ".tools", "python", "pythonw.exe");
            if (File.Exists(localPy) && File.Exists(localPyw))
            {
                pythonExe = localPy;
                pythonwExe = localPyw;
                return true;
            }

            string pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
            foreach (string rawDir in pathEnv.Split(';'))
            {
                string dir = rawDir.Trim();
                if (string.IsNullOrEmpty(dir) || dir.IndexOf("WindowsApps", StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;
                try
                {
                    string py = Path.Combine(dir, "python.exe");
                    string pyw = Path.Combine(dir, "pythonw.exe");
                    if (File.Exists(py) && File.Exists(pyw))
                    {
                        pythonExe = py;
                        pythonwExe = pyw;
                        return true;
                    }
                }
                catch { }
            }

            string[] roots = new string[] {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Python"),
                @"C:\"
            };
            foreach (string root in roots)
            {
                if (!Directory.Exists(root)) continue;
                try
                {
                    foreach (string dir in Directory.GetDirectories(root, "Python3*"))
                    {
                        string py = Path.Combine(dir, "python.exe");
                        string pyw = Path.Combine(dir, "pythonw.exe");
                        if (File.Exists(py) && File.Exists(pyw))
                        {
                            pythonExe = py;
                            pythonwExe = pyw;
                            return true;
                        }
                    }
                }
                catch { }
            }

            pythonExe = null;
            pythonwExe = null;
            return false;
        }

        [STAThread]
        static void Main()
        {
            string programFilesDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "ARSES SOUND PRO"
            );
            string baseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            string script = Path.Combine(programFilesDir, "desktop_app.py");
            string python = null;
            string pythonw = null;

            bool forceUpdate = false;
            foreach (string a in Environment.GetCommandLineArgs())
            {
                if (a.Equals("--update", StringComparison.OrdinalIgnoreCase))
                    forceUpdate = true;
            }

            bool hasPython = FindPython(programFilesDir, out python, out pythonw);
            bool inProgramFiles = baseDir.Equals(programFilesDir, StringComparison.OrdinalIgnoreCase);
            bool needsSetup = forceUpdate || !inProgramFiles || !hasPython || !File.Exists(script);

            if (needsSetup)
            {
                bool isAdmin = new System.Security.Principal.WindowsPrincipal(
                    System.Security.Principal.WindowsIdentity.GetCurrent()
                ).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);

                if (!isAdmin)
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = Application.ExecutablePath,
                            Arguments = forceUpdate ? "--update" : "",
                            Verb = "runas",
                            UseShellExecute = true
                        });
                    }
                    catch { }
                    return;
                }
            }
            else
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = pythonw,
                    Arguments = "\"" + script + "\"",
                    WorkingDirectory = programFilesDir,
                    UseShellExecute = false,
                    CreateNoWindow = true
                });
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SplashForm(needsSetup));
        }
    }
}

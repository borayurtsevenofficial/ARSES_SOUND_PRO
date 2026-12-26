using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Threading;
using System.Windows.Forms;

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
                    string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                    string script = Path.Combine(baseDir, "desktop_app.py");
                    string pythonDir = Path.Combine(baseDir, ".tools", "python");
                    string pythonw = Path.Combine(pythonDir, "pythonw.exe");
                    string python = Path.Combine(pythonDir, "python.exe");

                    if (!File.Exists(script))
                    {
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
                    }

                    if (!File.Exists(pythonw))
                    {
                        UpdateStatus("2/4: Taşınabilir Python indiriliyor...", 40);
                        Directory.CreateDirectory(pythonDir);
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

                        UpdateStatus("4/4: Kütüphaneler yükleniyor (1-2 dk sürebilir)...", 80);
                        RunHidden(python, "-m pip install --no-warn-script-location fastapi uvicorn pywebview yt-dlp imageio-ffmpeg", pythonDir);
                    }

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
            }
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string pythonw = Path.Combine(baseDir, ".tools", "python", "pythonw.exe");
            string script = Path.Combine(baseDir, "desktop_app.py");

            bool needsSetup = !File.Exists(pythonw) || !File.Exists(script);

            if (!needsSetup)
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = pythonw,
                    Arguments = "\"" + script + "\"",
                    WorkingDirectory = baseDir,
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

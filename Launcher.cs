using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace ArsesSoundPro
{
    public class SplashForm : Form
    {
        private Timer animTimer;
        private ProgressBar bar;
        private int ticks = 0;

        public SplashForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(380, 170);
            BackColor = Color.FromArgb(13, 13, 13);
            Opacity = 0.95;
            TopMost = true;
            ShowInTaskbar = false;

            Label title = new Label
            {
                Text = "ARSES SOUND PRO",
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                ForeColor = Color.FromArgb(57, 255, 20),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 70
            };

            Label sub = new Label
            {
                Text = "Müzik & Medya Motoru Başlatılıyor...",
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Color.Silver,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 35
            };

            bar = new ProgressBar
            {
                Location = new Point(40, 118),
                Size = new Size(300, 10),
                Style = ProgressBarStyle.Continuous,
                Minimum = 0,
                Maximum = 100,
                Value = 0
            };

            Controls.Add(bar);
            Controls.Add(sub);
            Controls.Add(title);

            animTimer = new Timer { Interval = 25 };
            animTimer.Tick += OnTick;
            animTimer.Start();
        }

        private void OnTick(object sender, EventArgs e)
        {
            ticks++;
            if (bar.Value < 100)
                bar.Value = Math.Min(100, ticks + 10);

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
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string pythonw = Path.Combine(baseDir, ".tools", "python", "pythonw.exe");
            string script = Path.Combine(baseDir, "desktop_app.py");

            if (!File.Exists(pythonw) || !File.Exists(script))
            {
                MessageBox.Show(
                    "Gerekli uygulama dosyalari (.tools\\python\\pythonw.exe veya desktop_app.py) bulunamadi.",
                    "ARSES SOUND PRO",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
                return;
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = pythonw,
                Arguments = "\"" + script + "\"",
                WorkingDirectory = baseDir,
                UseShellExecute = false,
                CreateNoWindow = true
            });

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SplashForm());
        }
    }
}

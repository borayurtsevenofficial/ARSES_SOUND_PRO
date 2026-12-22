using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace ArsesSoundPro
{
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

            ProcessStartInfo psi = new ProcessStartInfo
            {
                FileName = pythonw,
                Arguments = "\"" + script + "\"",
                WorkingDirectory = baseDir,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            Process.Start(psi);
        }
    }
}

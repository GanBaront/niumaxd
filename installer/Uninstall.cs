using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class Uninstall
{
    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        try
        {
            string dir = Package.Installed;
            if (string.IsNullOrEmpty(dir)) return;
            string self = Path.Combine(dir, Package.Remove);
            string app = Path.Combine(dir, Package.App);
            if (args.Length == 0)
            {
                if (!Package.Same(Application.ExecutablePath, self)) return;
                if (MessageBox.Show("确定卸载牛马薪动器？个人设置将保留。\n" + dir,
                    Package.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                Package.CheckRunning(app);
                string temp = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".exe");
                File.Copy(self, temp);
                Process.Start(new ProcessStartInfo(temp, Process.GetCurrentProcess().Id.ToString())
                    { WorkingDirectory = Path.GetTempPath(), UseShellExecute = false });
                return;
            }
            if (!Package.Same(Path.GetDirectoryName(Application.ExecutablePath), Path.GetTempPath().TrimEnd('\\'))) return;
            try { using (var p = Process.GetProcessById(int.Parse(args[0]))) if (!p.WaitForExit(5000)) return; }
            catch (ArgumentException) { }
            if (!File.Exists(self) || !Package.Same(FileVersionInfo.GetVersionInfo(app).ProductName, Package.Name)) return;
            Package.CheckRunning(app);
            Package.RemoveLink(Package.Menu, app);
            Package.RemoveLink(Package.Desktop, app);
            using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                if (key != null && Package.Same((key.GetValue("NiuMaTuoMinQi") as string ?? "").Trim('"'), app))
                    key.DeleteValue("NiuMaTuoMinQi", false);
            File.Delete(Path.Combine(dir, Package.License));
            File.Delete(app);
            File.Delete(self);
            Registry.CurrentUser.DeleteSubKey(Package.Key, false);
            if (Directory.GetFileSystemEntries(dir).Length == 0) Directory.Delete(dir);
            MessageBox.Show("已卸载牛马薪动器。", Package.Name);
        }
        catch (Exception e) { MessageBox.Show(e.Message, "卸载未完成"); }
    }
}

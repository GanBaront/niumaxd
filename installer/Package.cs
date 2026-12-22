using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

internal static class Package
{
    internal const string Name = "牛马薪动器";
    internal const string App = Name + ".exe";
    internal const string Remove = "卸载牛马薪动器.exe";
    internal const string License = "LICENSE.txt";
    internal const string Key = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\NiuMaTuoMinQi";
    internal static readonly string Desktop = Link(Environment.SpecialFolder.DesktopDirectory);
    internal static readonly string Menu = Link(Environment.SpecialFolder.Programs);
    static string Link(Environment.SpecialFolder folder)
    {
        return Path.Combine(Environment.GetFolderPath(folder), Name + ".lnk");
    }
    internal static string Installed
    {
        get { return Registry.GetValue(@"HKEY_CURRENT_USER\" + Key, "InstallLocation", null) as string; }
    }
    internal static bool Same(string a, string b)
    {
        return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
    static dynamic Shortcut(string path)
    {
        dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        return shell.CreateShortcut(path);
    }
    internal static void RemoveLink(string path, string app)
    {
        if (File.Exists(path) && Same(Shortcut(path).TargetPath, app)) File.Delete(path);
    }
    internal static void CheckRunning(string app)
    {
        foreach (var process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(app)))
        {
            using (process)
            {
                try
                {
                    if (Same(process.MainModule.FileName, app))
                        throw new IOException("请从系统托盘退出正在运行的牛马薪动器后重试。");
                }
                catch (System.ComponentModel.Win32Exception) { }
                catch (InvalidOperationException) { }
            }
        }
    }
#if SETUP
    const string PreviousName = "牛马脱敏器";
    static void UpdateLink(string path, string previous, string app)
    {
        string old = Path.Combine(Path.GetDirectoryName(path), PreviousName + ".lnk");
        if (!File.Exists(old) || !Same(Shortcut(old).TargetPath, previous)) return;
        if (!File.Exists(path)) File.Move(old, path);
        else return;
        dynamic link = Shortcut(path);
        link.TargetPath = app;
        link.Save();
    }

    static void CreateLink(string path, string app)
    {
        if (File.Exists(path)) return;
        dynamic link = Shortcut(path);
        link.TargetPath = app;
        link.WorkingDirectory = Path.GetDirectoryName(app);
        link.Save();
    }
    internal static void Install(string input, bool desktop)
    {
        if (input.Length < 3 || input[1] != ':' || input[2] != '\\')
            throw new IOException(@"请输入完整的本地路径，例如 D:\Apps\牛马薪动器。");
        string dir = Path.GetFullPath(input).TrimEnd('\\');
        if (dir.Length < 3 || dir.Length > 220 || dir.Contains("%"))
            throw new IOException("请使用较短的子目录，路径不能包含百分号。");
        string current = Installed;
        if (current != null && !Same(current, dir))
            throw new IOException("已安装在 " + current + "，如需更改路径，请先卸载原版本。");
        if (Directory.Exists(dir) && current == null && Directory.GetFileSystemEntries(dir).Length != 0)
            throw new IOException("为避免覆盖已有文件，请指定一个新的或空的安装文件夹。");
        string app = Path.Combine(dir, App);
        string uninstall = Path.Combine(dir, Remove);
        CheckRunning(app);
        string previous = Path.Combine(dir, PreviousName + ".exe");
        string oldRemove = Path.Combine(dir, "卸载" + PreviousName + ".exe");
        bool upgrade = current != null && File.Exists(previous) &&
            Same(FileVersionInfo.GetVersionInfo(previous).ProductName, PreviousName) &&
            Same(Registry.GetValue(@"HKEY_CURRENT_USER\" + Key, "DisplayName", null) as string, PreviousName);
        if (upgrade)
        {
            CheckRunning(previous);
            if (File.Exists(app) || File.Exists(uninstall))
                throw new IOException("目标目录中已有同名程序，请先检查安装目录。");
        }
        Directory.CreateDirectory(dir);
        string[] names = { App, License, Remove };
        string stage = Path.Combine(dir, ".setup-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(stage);
        int written = 0;
        try
        {
            foreach (string name in names)
            {
                using (var source = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                using (var dest = File.Create(Path.Combine(stage, name))) source.CopyTo(dest);
            }
            if (upgrade)
            {
                File.Move(previous, app);
                if (File.Exists(oldRemove)) File.Move(oldRemove, uninstall);
            }
            foreach (string name in names)
            {
                string dst = Path.Combine(dir, name);
                string tmp = Path.Combine(stage, name);
                if (File.Exists(dst) && current != null)
                    File.Replace(tmp, dst, tmp + ".bak");
                else File.Move(tmp, dst);
                written++;
            }
            using (var key = Registry.CurrentUser.CreateSubKey(Key))
            {
                key.SetValue("DisplayName", Name);
                key.SetValue("DisplayVersion", FileVersionInfo.GetVersionInfo(app).FileVersion);
                key.SetValue("DisplayIcon", app);
                key.SetValue("UninstallString", "\"" + uninstall + "\"");
                key.SetValue("NoModify", 1);
                key.SetValue("NoRepair", 1);
                key.SetValue("InstallLocation", dir);
            }
        }
        catch
        {
            for (int i = 0; i < written; i++)
            {
                string dst = Path.Combine(dir, names[i]);
                string backup = Path.Combine(stage, names[i] + ".bak");
                if (File.Exists(backup)) File.Replace(backup, dst, null);
                else File.Delete(dst);
            }
            if (upgrade)
            {
                if (File.Exists(app)) File.Move(app, previous);
                if (File.Exists(uninstall)) File.Move(uninstall, oldRemove);
            }
            throw;
        }
        finally
        {
            foreach (string name in names)
            {
                File.Delete(Path.Combine(stage, name));
                File.Delete(Path.Combine(stage, name + ".bak"));
            }
            Directory.Delete(stage);
        }
        try
        {
            if (upgrade)
            {
                using (var run = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                    if (run != null && Same((run.GetValue("NiuMaTuoMinQi") as string ?? "").Trim('"'), previous))
                        run.SetValue("NiuMaTuoMinQi", "\"" + app + "\"");
                UpdateLink(Menu, previous, app);
                UpdateLink(Desktop, previous, app);
            }
            CreateLink(Menu, app);
            if (desktop) CreateLink(Desktop, app);
        }
        catch (Exception ex) { MessageBox.Show("程序已安装，但无法创建快捷方式。\n" + ex.Message); }
    }
#endif
}

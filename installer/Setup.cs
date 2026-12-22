using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Diagnostics;
using Microsoft.Win32;

internal class Setup : Form
{
    TextBox path = new TextBox();
    CheckBox desktop = new CheckBox();
    CheckBox launch = new CheckBox();
    Button install = new Button();
    Button browse = new Button();
    Label note = new Label();
    bool done;

    Setup()
    {
        Text = Package.Name + " 安装向导";
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        BackColor = Color.White;
        ForeColor = Color.FromArgb(25, 57, 86);
        Font = new Font("Microsoft YaHei UI", 10);
        AutoScaleDimensions = new SizeF(96,96);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(540, 346);
        var title = new Label { Text = "安装牛马薪动器", Font = new Font(Font.FontFamily, 18, FontStyle.Bold),
            BackColor = Color.FromArgb(209,237,255), Padding = new Padding(24,0,0,0), TextAlign = ContentAlignment.MiddleLeft };
        Place(title, 0, 0, 540, 76);
        Place(new Label { Text = "安装位置" }, 28, 99, 460, 25);
        path.Text = Package.Installed ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", Package.Name);
        Place(path, 28, 130, 394, 30);
        browse.Text = "浏览…";
        browse.Click += (s,e) => {
            using (var dialog = new FolderBrowserDialog { Description = "选择父目录，将自动创建牛马薪动器文件夹" })
                if (dialog.ShowDialog(this) == DialogResult.OK)
                    path.Text = Package.Same(Path.GetFileName(dialog.SelectedPath), Package.Name)
                        ? dialog.SelectedPath : Path.Combine(dialog.SelectedPath, Package.Name);
        };
        Place(browse, 430, 127, 82, 33);
        note.Text = "仅为当前用户安装，请选择可写的空目录。";
        note.ForeColor = Color.FromArgb(64,96,125);
        Place(note, 28, 169, 480, 32);
        desktop.Text = "创建桌面快捷方式";
        desktop.Checked = true;
        Place(desktop, 28, 209, 200, 30);
        launch.Text = "安装完成后启动";
        launch.Checked = true;
        Place(launch, 235, 209, 240, 30);
        var cancel = new Button { Text = "取消", DialogResult = DialogResult.Cancel };
        Place(cancel, 282, 276, 100, 40);
        CancelButton = cancel;
        install.Text = "开始安装";
        install.BackColor = Color.FromArgb(8,103,198);
        install.ForeColor = Color.White;
        install.FlatStyle = FlatStyle.Flat;
        install.Click += Install;
        Place(install, 392, 276, 120, 40);
        AcceptButton = install;
    }
    void Place(Control item, int x, int y, int width, int height)
    {
        item.SetBounds(x, y, width, height);
        Controls.Add(item);
    }
    void Install(object sender, EventArgs e)
    {
        if (done) { Close(); return; }
        try
        {
            Package.Install(path.Text.Trim(), desktop.Checked);
            done = true;
            path.ReadOnly = true;
            browse.Enabled = desktop.Enabled = launch.Enabled = false;
            note.Text = "安装成功，可从开始菜单启动牛马薪动器。";
            install.Text = "完成";
            ((Button)CancelButton).Visible = false;
            if (launch.Checked) Process.Start(Path.Combine(Package.Installed, Package.App));
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, done ? "已安装，启动失败" : "安装未完成"); }
    }
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        if (Convert.ToInt32(Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full", "Release", 0)) < 528040)
        {
            MessageBox.Show("请先安装 Microsoft .NET Framework 4.8 或更高版本。", Package.Name);
            return;
        }
        Application.Run(new Setup());
    }
}

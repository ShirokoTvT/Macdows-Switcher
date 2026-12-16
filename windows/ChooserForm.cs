namespace OSSwitcher.Windows;

internal enum ChooserAction
{
    None,
    BootWindows,
    BootMacOS
}

internal sealed class ChooserForm : Form
{
    public ChooserAction Action { get; private set; } = ChooserAction.None;

    private readonly Color BackgroundColor = Color.FromArgb(247, 249, 252);
    private readonly Color AccentColor = Color.FromArgb(40, 112, 220);

    public ChooserForm()
    {
        Text = "Macdows Switcher";
        var processPath = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(processPath))
        {
            Icon = Icon.ExtractAssociatedIcon(processPath);
        }

        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = true;
        ClientSize = new Size(480, 370);
        BackColor = BackgroundColor;
        Font = new Font("Microsoft YaHei UI", 9F);

        var header = new Panel
        {
            Location = new Point(0, 0),
            Size = new Size(480, 8),
            BackColor = AccentColor
        };
        Controls.Add(header);

        var heading = new Label
        {
            Text = "选择下一次启动的系统",
            Font = new Font("Microsoft YaHei UI", 17F, FontStyle.Bold),
            ForeColor = Color.FromArgb(30, 39, 54),
            Location = new Point(28, 29),
            Size = new Size(420, 38)
        };
        Controls.Add(heading);

        var subtitle = new Label
        {
            Text = "请选择希望电脑重启后进入的操作系统。",
            Font = new Font("Microsoft YaHei UI", 9F),
            ForeColor = Color.FromArgb(105, 116, 132),
            Location = new Point(30, 76),
            Size = new Size(420, 28)
        };
        Controls.Add(subtitle);

        var winButton = new Button
        {
            Text = "  Windows 11     下次启动进入 Windows",
            Location = new Point(30, 125),
            Size = new Size(420, 52),
            Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold),
            BackColor = Color.White,
            ForeColor = Color.FromArgb(35, 49, 69),
            FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.Hand
        };
        winButton.FlatAppearance.BorderColor = Color.FromArgb(213, 222, 234);
        winButton.FlatAppearance.BorderSize = 1;
        winButton.Click += (_, _) =>
        {
            var confirm = MessageBox.Show(
                "确定把下一次启动设置为 Windows 11 并立即重启吗？\n\n" +
                "这会写入一次性 BootNext；重启后自动失效。",
                "确认重启",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm == DialogResult.Yes)
            {
                Action = ChooserAction.BootWindows;
                DialogResult = DialogResult.OK;
                Close();
            }
        };
        Controls.Add(winButton);

        var macButton = new Button
        {
            Text = "  macOS     下次启动进入 macOS",
            Location = new Point(30, 190),
            Size = new Size(420, 52),
            Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold),
            BackColor = Color.White,
            ForeColor = Color.FromArgb(35, 49, 69),
            FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.Hand
        };
        macButton.FlatAppearance.BorderColor = Color.FromArgb(213, 222, 234);
        macButton.FlatAppearance.BorderSize = 1;
        macButton.Click += (_, _) =>
        {
            var confirm = MessageBox.Show(
                "确定把下一次启动设置为 macOS 并立即重启吗？\n\n" +
                "这会写入一次性 BootNext；重启后自动失效。",
                "确认重启",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm == DialogResult.Yes)
            {
                Action = ChooserAction.BootMacOS;
                DialogResult = DialogResult.OK;
                Close();
            }
        };
        Controls.Add(macButton);

        var note = new Label
        {
            Text = "选择会写入一次性 BootNext，重启后自动失效；取消不会修改启动项。",
            ForeColor = Color.FromArgb(171, 123, 35),
            Font = new Font("Microsoft YaHei UI", 8.5F),
            Location = new Point(30, 267),
            Size = new Size(420, 38)
        };
        Controls.Add(note);

        var cancelButton = new Button
        {
            Text = "取消，留在当前桌面",
            Location = new Point(278, 319),
            Size = new Size(172, 34),
            Font = new Font("Microsoft YaHei UI", 9F),
            BackColor = Color.White,
            ForeColor = Color.FromArgb(55, 66, 82),
            FlatStyle = FlatStyle.Flat,
            DialogResult = DialogResult.Cancel,
            Cursor = Cursors.Hand
        };
        cancelButton.FlatAppearance.BorderColor = Color.FromArgb(210, 218, 229);
        Controls.Add(cancelButton);
        CancelButton = cancelButton;
    }
}

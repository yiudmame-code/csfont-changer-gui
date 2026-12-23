// CS2 Font Changer - 图形界面（Windows Forms / .NET Framework 4.x）
// 编译：build.ps1；核心逻辑见 Core.cs。

using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("CS2 Font Changer GUI")]
[assembly: AssemblyDescription("Counter-Strike 2 字体替换工具（图形界面）")]
[assembly: AssemblyProduct("CS2 Font Changer GUI")]
[assembly: AssemblyCompany("")]
[assembly: AssemblyVersion("3.10.0.0")]
[assembly: AssemblyFileVersion("3.10.0.0")]
[assembly: ComVisible(false)]

namespace Cs2FontChangerGui
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            try
            {
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
                {
                    ShowFatal(e.Exception);
                };
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                string startFont = (args != null && args.Length > 0) ? args[0] : null;
                Application.Run(new MainForm(startFont));
            }
            catch (Exception ex)
            {
                ShowFatal(ex);
            }
        }

        private static void ShowFatal(Exception ex)
        {
            string path = Path.Combine(Path.GetTempPath(), "cs2fontchanger_gui_error.log");
            try
            {
                File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\r\n" + ex + "\r\n\r\n");
            }
            catch { }
            try
            {
                MessageBox.Show(
                    "程序遇到错误：\r\n\r\n" + ex.Message + "\r\n\r\n详细信息已写入：\r\n" + path,
                    "CS2 字体更改器", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch { }
        }
    }

    internal sealed class MainForm : Form
    {
        private TextBox txtFont;
        private TextBox txtGame;
        private TextBox txtLog;
        private Label lblFontInfo;
        private Label lblGameInfo;
        private Label lblBackupInfo;
        private Label lblStatus;
        private NumericUpDown numScale;
        private Button btnSelectFont;
        private Button btnSelectGame;
        private Button btnApply;
        private Button btnRestore;
        private Button btnRestoreFromFile;
        private Button btnCopyLog;

        private string fontPath;
        private string fontFamily;
        private bool busy;
        private readonly string startFont;

        private static readonly Color ColorBg = Color.FromArgb(243, 244, 246);
        private static readonly Color ColorHeader = Color.FromArgb(23, 32, 48);
        private static readonly Color ColorText = Color.FromArgb(31, 41, 55);
        private static readonly Color ColorMuted = Color.FromArgb(107, 114, 128);
        private static readonly Color ColorOk = Color.FromArgb(22, 163, 74);
        private static readonly Color ColorErr = Color.FromArgb(220, 38, 38);
        private static readonly Color ColorAccent = Color.FromArgb(37, 99, 235);
        private static readonly Color ColorWarn = Color.FromArgb(180, 83, 9);

        public MainForm(string startFont)
        {
            this.startFont = startFont;
            BuildUi();
            InitializeValues();
        }

        // ============================================================ 界面

        private void BuildUi()
        {
            Text = "CS2 字体更改器 · 图形版";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            ClientSize = new Size(740, 646);
            BackColor = ColorBg;
            Font = new Font("Microsoft YaHei UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            AllowDrop = true;
            Icon = SystemIcons.Application;

            // ---------- 顶部标题栏 ----------
            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 76;
            header.BackColor = ColorHeader;
            Controls.Add(header);

            Label title = new Label();
            title.Text = "CS2 字体更改器";
            title.ForeColor = Color.White;
            title.Font = new Font("Microsoft YaHei UI", 17f, FontStyle.Bold);
            title.AutoSize = true;
            title.Location = new Point(24, 13);
            header.Controls.Add(title);

            Label subtitle = new Label();
            subtitle.Text = "可视化替换 CS2 游戏字体 · 支持拖入 .ttf / .otf 文件";
            subtitle.ForeColor = Color.FromArgb(156, 163, 175);
            subtitle.Font = new Font("Microsoft YaHei UI", 9f);
            subtitle.AutoSize = true;
            subtitle.Location = new Point(25, 47);
            header.Controls.Add(subtitle);

            Label ver = new Label();
            ver.Text = "v3.10 · GUI";
            ver.ForeColor = Color.FromArgb(107, 114, 128);
            ver.Font = new Font("Microsoft YaHei UI", 8.5f);
            ver.AutoSize = true;
            ver.Location = new Point(650, 22);
            header.Controls.Add(ver);

            // ---------- 1. 字体 ----------
            GroupBox grpFont = MakeGroup("1｜选择字体文件", 20, 88, 700, 86);
            Controls.Add(grpFont);

            txtFont = new TextBox();
            txtFont.Location = new Point(14, 26);
            txtFont.Size = new Size(562, 26);
            txtFont.ReadOnly = true;
            txtFont.BackColor = Color.White;
            txtFont.Font = new Font("Microsoft YaHei UI", 9.5f);
            grpFont.Controls.Add(txtFont);

            btnSelectFont = new Button();
            btnSelectFont.Text = "选择字体…";
            btnSelectFont.Location = new Point(586, 24);
            btnSelectFont.Size = new Size(100, 28);
            StyleLightButton(btnSelectFont);
            btnSelectFont.Click += delegate { OnSelectFont(null, EventArgs.Empty); };
            grpFont.Controls.Add(btnSelectFont);

            lblFontInfo = new Label();
            lblFontInfo.AutoSize = false;
            lblFontInfo.AutoEllipsis = true;
            lblFontInfo.Location = new Point(14, 57);
            lblFontInfo.Size = new Size(672, 21);
            lblFontInfo.Font = new Font("Microsoft YaHei UI", 8.5f);
            lblFontInfo.ForeColor = ColorMuted;
            lblFontInfo.Text = "尚未选择字体文件";
            grpFont.Controls.Add(lblFontInfo);

            // ---------- 2. 游戏目录 ----------
            GroupBox grpGame = MakeGroup("2｜选择游戏目录", 20, 180, 700, 96);
            Controls.Add(grpGame);

            txtGame = new TextBox();
            txtGame.Location = new Point(14, 26);
            txtGame.Size = new Size(562, 26);
            txtGame.BackColor = Color.White;
            txtGame.Font = new Font("Microsoft YaHei UI", 9.5f);
            txtGame.TextChanged += delegate { UpdateGameInfo(); };
            grpGame.Controls.Add(txtGame);

            btnSelectGame = new Button();
            btnSelectGame.Text = "选择目录…";
            btnSelectGame.Location = new Point(586, 24);
            btnSelectGame.Size = new Size(100, 28);
            StyleLightButton(btnSelectGame);
            btnSelectGame.Click += delegate { OnSelectGame(null, EventArgs.Empty); };
            grpGame.Controls.Add(btnSelectGame);

            lblGameInfo = new Label();
            lblGameInfo.AutoSize = false;
            lblGameInfo.Location = new Point(14, 57);
            lblGameInfo.Size = new Size(672, 32);
            lblGameInfo.Font = new Font("Microsoft YaHei UI", 8.5f);
            lblGameInfo.ForeColor = ColorMuted;
            lblGameInfo.Text = "未选择游戏目录";
            grpGame.Controls.Add(lblGameInfo);

            // ---------- 3. 缩放 ----------
            GroupBox grpScale = MakeGroup("3｜字体缩放（可选）", 20, 282, 700, 72);
            Controls.Add(grpScale);

            numScale = new NumericUpDown();
            numScale.Location = new Point(14, 26);
            numScale.Size = new Size(90, 26);
            numScale.Minimum = 0.50m;
            numScale.Maximum = 2.00m;
            numScale.Increment = 0.05m;
            numScale.DecimalPlaces = 2;
            numScale.Value = 1.00m;
            numScale.Font = new Font("Microsoft YaHei UI", 9.5f);
            grpScale.Controls.Add(numScale);

            Label scaleHint = new Label();
            scaleHint.Text = "1.00 = 原始大小，推荐 0.90 – 1.10（对 HUD 等字号生效）";
            scaleHint.AutoSize = true;
            scaleHint.Location = new Point(116, 30);
            scaleHint.Font = new Font("Microsoft YaHei UI", 8.5f);
            scaleHint.ForeColor = ColorMuted;
            grpScale.Controls.Add(scaleHint);

            // ---------- 操作按钮 ----------
            btnApply = new Button();
            btnApply.Text = "应用字体";
            btnApply.Location = new Point(20, 366);
            btnApply.Size = new Size(340, 44);
            StyleAccentButton(btnApply, ColorAccent, Color.FromArgb(29, 78, 216), Color.White, Color.Empty);
            btnApply.Click += delegate { OnApply(null, EventArgs.Empty); };
            Controls.Add(btnApply);

            btnRestore = new Button();
            btnRestore.Text = "一键还原默认字体";
            btnRestore.Location = new Point(372, 366);
            btnRestore.Size = new Size(348, 44);
            StyleAccentButton(btnRestore, Color.FromArgb(254, 242, 242), Color.FromArgb(254, 226, 226),
                Color.FromArgb(185, 28, 28), Color.FromArgb(252, 165, 165));
            btnRestore.Click += delegate { OnRestore(null, EventArgs.Empty); };
            Controls.Add(btnRestore);

            btnRestoreFromFile = new Button();
            btnRestoreFromFile.Text = "从备份文件还原…";
            btnRestoreFromFile.Location = new Point(20, 420);
            btnRestoreFromFile.Size = new Size(160, 28);
            StyleLightButton(btnRestoreFromFile);
            btnRestoreFromFile.Click += delegate { OnRestoreFromFile(null, EventArgs.Empty); };
            Controls.Add(btnRestoreFromFile);

            lblBackupInfo = new Label();
            lblBackupInfo.AutoSize = false;
            lblBackupInfo.AutoEllipsis = true;
            lblBackupInfo.Location = new Point(190, 425);
            lblBackupInfo.Size = new Size(420, 20);
            lblBackupInfo.Font = new Font("Microsoft YaHei UI", 8.5f);
            lblBackupInfo.ForeColor = ColorMuted;
            lblBackupInfo.Text = "";
            Controls.Add(lblBackupInfo);

            btnCopyLog = new Button();
            btnCopyLog.Text = "复制日志";
            btnCopyLog.Location = new Point(620, 420);
            btnCopyLog.Size = new Size(100, 28);
            StyleLightButton(btnCopyLog);
            btnCopyLog.Click += delegate { OnCopyLog(null, EventArgs.Empty); };
            Controls.Add(btnCopyLog);

            // ---------- 状态 ----------
            lblStatus = new Label();
            lblStatus.AutoSize = false;
            lblStatus.AutoEllipsis = true;
            lblStatus.Location = new Point(20, 456);
            lblStatus.Size = new Size(700, 22);
            lblStatus.Font = new Font("Microsoft YaHei UI", 9f);
            lblStatus.ForeColor = ColorText;
            lblStatus.Text = "就绪";
            Controls.Add(lblStatus);

            // ---------- 日志 ----------
            txtLog = new TextBox();
            txtLog.Location = new Point(20, 484);
            txtLog.Size = new Size(700, 146);
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.BackColor = Color.FromArgb(17, 24, 39);
            txtLog.ForeColor = Color.FromArgb(229, 231, 235);
            txtLog.BorderStyle = BorderStyle.FixedSingle;
            txtLog.Font = new Font("Consolas", 9f);
            txtLog.WordWrap = false;
            txtLog.TabStop = false;
            Controls.Add(txtLog);

            // ---------- 拖放 / 关闭 ----------
            DragEnter += delegate(object s, DragEventArgs e)
            {
                if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                    if (files != null && files.Length > 0)
                    {
                        string ext = Path.GetExtension(files[0]).ToLowerInvariant();
                        e.Effect = (ext == ".ttf" || ext == ".otf") ? DragDropEffects.Copy : DragDropEffects.None;
                        return;
                    }
                }
                e.Effect = DragDropEffects.None;
            };
            DragDrop += delegate(object s, DragEventArgs e)
            {
                if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                    if (files != null && files.Length > 0) LoadFontFile(files[0]);
                }
            };
            FormClosing += delegate(object s, FormClosingEventArgs e)
            {
                if (busy)
                {
                    e.Cancel = true;
                    SetStatus("正在处理，请稍候…", ColorWarn);
                }
            };
        }

        private static GroupBox MakeGroup(string title, int x, int y, int w, int h)
        {
            GroupBox gb = new GroupBox();
            gb.Text = title;
            gb.Location = new Point(x, y);
            gb.Size = new Size(w, h);
            gb.BackColor = Color.White;
            gb.ForeColor = ColorText;
            gb.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Bold);
            return gb;
        }

        private static void StyleLightButton(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Color.FromArgb(209, 213, 219);
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(229, 231, 235);
            b.BackColor = Color.White;
            b.ForeColor = Color.FromArgb(55, 65, 81);
            b.Font = new Font("Microsoft YaHei UI", 9f);
            b.Cursor = Cursors.Hand;
            b.UseVisualStyleBackColor = false;
        }

        private static void StyleAccentButton(Button b, Color back, Color hover, Color fore, Color border)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = (border == Color.Empty) ? 0 : 1;
            b.FlatAppearance.BorderColor = border;
            b.FlatAppearance.MouseOverBackColor = hover;
            b.BackColor = back;
            b.ForeColor = fore;
            b.Font = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold);
            b.Cursor = Cursors.Hand;
            b.UseVisualStyleBackColor = false;
        }

        private void InitializeValues()
        {
            UpdateGameInfo();
            AppendLog("就绪：选择字体与游戏目录后点击“应用字体”；首次应用会自动备份原始字体。");

            if (!string.IsNullOrEmpty(startFont)) LoadFontFile(startFont);

            string detected = Core.DetectGamePath();
            if (!string.IsNullOrEmpty(detected))
            {
                txtGame.Text = detected;
                AppendLog("已自动检测到游戏目录：" + detected);
            }
            else
            {
                lblGameInfo.ForeColor = ColorWarn;
                lblGameInfo.Text = "未自动检测到游戏目录，请手动点击“选择目录…”。";
                AppendLog("未自动检测到游戏目录，请手动选择。");
            }
        }

        // ============================================================ 交互

        private void OnSelectFont(object sender, EventArgs e)
        {
            if (busy) return;
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "选择字体文件";
                dlg.Filter = "字体文件 (*.ttf;*.otf)|*.ttf;*.otf|所有文件 (*.*)|*.*";
                dlg.CheckFileExists = true;
                dlg.Multiselect = false;
                if (!string.IsNullOrEmpty(fontPath))
                {
                    try { dlg.InitialDirectory = Path.GetDirectoryName(fontPath); } catch { }
                }
                if (dlg.ShowDialog(this) == DialogResult.OK) LoadFontFile(dlg.FileName);
            }
        }

        private void OnSelectGame(object sender, EventArgs e)
        {
            if (busy) return;
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = "选择 Counter-Strike Global Offensive 文件夹";
                dlg.ShowNewFolderButton = false;
                string current = Core.NormalizePath(txtGame.Text);
                if (current != null && Directory.Exists(current)) dlg.SelectedPath = current;
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    txtGame.Text = dlg.SelectedPath;
                    UpdateGameInfo();
                }
            }
        }

        private void LoadFontFile(string path)
        {
            if (!File.Exists(path))
            {
                MessageBox.Show(this, "文件不存在：\n" + path, "加载字体", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext != ".ttf" && ext != ".otf")
            {
                MessageBox.Show(this, "仅支持 .ttf 或 .otf 字体文件。", "加载字体", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string family;
            try
            {
                family = Core.GetFontFamilyName(path);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "读取字体文件失败：" + ex.Message, "加载字体", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (string.IsNullOrEmpty(family))
            {
                MessageBox.Show(this, "无法从该文件中读取字体族名，可能不是有效的字体文件。", "加载字体",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            fontPath = path;
            fontFamily = family;
            txtFont.Text = path;
            lblFontInfo.ForeColor = ColorOk;
            lblFontInfo.Text = "已识别字体族名：" + family + "  →  将部署为 " + Core.SanitizeFileName(family) + ".ttf";
            SetStatus("字体已加载，可以点击“应用字体”", ColorText);
        }

        private void UpdateGameInfo()
        {
            string path = txtGame.Text.Trim();
            if (path.Length == 0)
            {
                lblGameInfo.ForeColor = ColorMuted;
                lblGameInfo.Text = "未选择游戏目录";
                UpdateBackupInfo();
                return;
            }
            string err = Core.ValidateInstallLocation(path);
            if (err == null)
            {
                lblGameInfo.ForeColor = ColorOk;
                lblGameInfo.Text = "路径有效：已检测到 Counter-Strike 2";
            }
            else
            {
                lblGameInfo.ForeColor = ColorErr;
                lblGameInfo.Text = err;
            }
            UpdateBackupInfo();
        }

        private void UpdateBackupInfo()
        {
            if (lblBackupInfo == null) return;
            string install = Core.NormalizePath(txtGame.Text);
            if (install == null || !Directory.Exists(install))
            {
                lblBackupInfo.Text = "";
                return;
            }
            string backup = Path.Combine(install, Core.BackupFileName);
            if (File.Exists(backup))
            {
                lblBackupInfo.ForeColor = ColorOk;
                lblBackupInfo.Text = "备份文件：已存在";
            }
            else
            {
                lblBackupInfo.ForeColor = ColorMuted;
                lblBackupInfo.Text = "备份文件：尚未创建（首次应用时自动生成）";
            }
        }

        private void OnApply(object sender, EventArgs e)
        {
            if (busy) return;
            if (string.IsNullOrEmpty(fontPath) || string.IsNullOrEmpty(fontFamily))
            {
                MessageBox.Show(this, "请先选择字体文件。", "应用字体", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string install = Core.NormalizePath(txtGame.Text);
            string err = Core.ValidateInstallLocation(install);
            if (err != null)
            {
                MessageBox.Show(this, err, "应用字体", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (Core.IsGameRunning())
            {
                DialogResult r = MessageBox.Show(this,
                    "检测到 CS2 正在运行。\n建议先关闭游戏，否则字体替换可能无法生效。\n\n仍然继续吗？",
                    "CS2 正在运行", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (r != DialogResult.Yes) return;
            }

            string fp = fontPath;
            string fam = fontFamily;
            double scale = (double)numScale.Value;
            AppendLog("");
            AppendLog("=== 应用字体：" + Path.GetFileName(fp) + "（" + fam + "）===");
            RunTask("正在应用字体…", delegate
            {
                Core.CreateBackupIfMissing(install, AppendLog);
                Core.Deploy(install, fp, fam, scale, AppendLog);
            }, "字体应用完成，请启动 CS2 查看效果");
        }

        private void OnRestore(object sender, EventArgs e)
        {
            if (busy) return;
            string install = Core.NormalizePath(txtGame.Text);
            string err = Core.ValidateInstallLocation(install);
            if (err != null)
            {
                MessageBox.Show(this, err, "一键还原", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string backup = Path.Combine(install, Core.BackupFileName);
            if (!File.Exists(backup))
            {
                MessageBox.Show(this,
                    "未找到备份文件：\n" + backup + "\n\n首次点击“应用字体”时程序会自动创建备份。\n也可以点击“从备份文件还原…”手动选择备份。",
                    "一键还原", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DialogResult r = MessageBox.Show(this,
                "将使用以下备份还原游戏默认字体：\n" + backup +
                "\n\n当前的自定义字体与配置会被替换。继续吗？",
                "一键还原", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) return;

            AppendLog("");
            AppendLog("=== 一键还原 ===");
            string chosen = backup;
            RunTask("正在还原默认字体…", delegate
            {
                Core.RestoreBackup(install, chosen, AppendLog);
            }, "默认字体已还原，请启动 CS2 确认");
        }

        private void OnRestoreFromFile(object sender, EventArgs e)
        {
            if (busy) return;
            string install = Core.NormalizePath(txtGame.Text);
            string err = Core.ValidateInstallLocation(install);
            if (err != null)
            {
                MessageBox.Show(this, err, "从备份文件还原", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string chosen = null;
            using (OpenFileDialog dlg = new OpenFileDialog())
            {
                dlg.Title = "选择备份文件（backup_original_fonts.zip）";
                dlg.Filter = "备份文件 (*.zip)|*.zip|所有文件 (*.*)|*.*";
                dlg.CheckFileExists = true;
                dlg.Multiselect = false;
                try { dlg.InitialDirectory = install; } catch { }
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                chosen = dlg.FileName;
            }
            DialogResult r = MessageBox.Show(this,
                "将使用所选备份还原游戏默认字体：\n" + chosen +
                "\n\n当前的自定义字体与配置会被替换。继续吗？",
                "从备份文件还原", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) return;

            AppendLog("");
            AppendLog("=== 从备份文件还原：" + Path.GetFileName(chosen) + " ===");
            string chosenFile = chosen;
            RunTask("正在还原默认字体…", delegate
            {
                Core.RestoreBackup(install, chosenFile, AppendLog);
            }, "默认字体已还原，请启动 CS2 确认");
        }

        private void OnCopyLog(object sender, EventArgs e)
        {
            if (txtLog.TextLength == 0)
            {
                SetStatus("日志为空", ColorWarn);
                return;
            }
            try
            {
                Clipboard.SetText(txtLog.Text);
                SetStatus("日志已复制到剪贴板", ColorOk);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "复制失败：" + ex.Message, "复制日志", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ============================================================ 异步任务

        private void RunTask(string startText, Action work, string successText)
        {
            busy = true;
            SetBusyUi(true);
            SetStatus(startText, ColorAccent);

            Task<Exception> task = Task.Run(new Func<Exception>(delegate
            {
                try
                {
                    work();
                    return null;
                }
                catch (Exception ex)
                {
                    try { AppendLog("错误：" + ex.Message); } catch { }
                    return ex;
                }
            }));

            task.ContinueWith(delegate(Task<Exception> t)
            {
                busy = false;
                SetBusyUi(false);
                UpdateBackupInfo();
                Exception error = t.IsFaulted ? t.Exception.GetBaseException() : t.Result;
                if (error != null)
                {
                    SetStatus("操作失败：" + error.Message, ColorErr);
                    MessageBox.Show(this, "操作失败：\n\n" + error.Message, "CS2 字体更改器",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    SetStatus(successText, ColorOk);
                }
            }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void SetBusyUi(bool value)
        {
            btnSelectFont.Enabled = !value;
            btnSelectGame.Enabled = !value;
            btnApply.Enabled = !value;
            btnRestore.Enabled = !value;
            btnRestoreFromFile.Enabled = !value;
            btnCopyLog.Enabled = !value;
            numScale.Enabled = !value;
            txtGame.Enabled = !value;
            UseWaitCursor = value;
        }

        private void AppendLog(string line)
        {
            if (IsHandleCreated && InvokeRequired)
            {
                try { BeginInvoke(new Action<string>(AppendLog), line); } catch (InvalidOperationException) { }
                return;
            }
            txtLog.AppendText(line + Environment.NewLine);
        }

        private void SetStatus(string text, Color color)
        {
            if (IsHandleCreated && InvokeRequired)
            {
                try { BeginInvoke(new Action<string, Color>(SetStatus), text, color); } catch (InvalidOperationException) { }
                return;
            }
            lblStatus.ForeColor = color;
            lblStatus.Text = text;
        }
    }
}

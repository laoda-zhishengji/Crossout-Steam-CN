using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace CrossoutSteamCN
{
    public class MainForm : Form
    {
        private TextBox txtSteamDir;
        private Button btnBrowseSteam;
        private CheckBox chkMergeCn;
        private TextBox txtCnDir;
        private Button btnBrowseCn;
        private Label lblCnHint;
        private Button btnApply;
        private Button btnRestore;
        private Button btnStatus;
        private TextBox txtLog;
        private bool isBusy;

        public MainForm()
        {
            InitializeUi();
            AutoDetectPaths();
        }

        private void InitializeUi()
        {
            this.Text = "创世战车 Steam 国际服原生简中工具 v" + PatchEngine.AppVersion;
            this.ClientSize = new Size(640, 480);
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular);
            this.BackColor = Color.FromArgb(248, 249, 251);

            Panel header = new Panel();
            header.Location = new Point(0, 0);
            header.Size = new Size(640, 68);
            header.BackColor = Color.FromArgb(30, 58, 95);

            Label lblTitle = new Label();
            lblTitle.Text = "创世战车 Steam 国际服原生简体中文工具";
            lblTitle.Font = new Font("Microsoft YaHei UI", 13.5f, FontStyle.Bold);
            lblTitle.ForeColor = Color.White;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(20, 13);
            header.Controls.Add(lblTitle);

            Label lblSub = new Label();
            lblSub.Text = "不改任何核心封包 / 启用游戏内置思源黑体 / 开源透明 / 支持一键还原";
            lblSub.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular);
            lblSub.ForeColor = Color.FromArgb(210, 224, 242);
            lblSub.AutoSize = true;
            lblSub.Location = new Point(21, 41);
            header.Controls.Add(lblSub);

            this.Controls.Add(header);

            int y = 84;

            Label lblSteam = new Label();
            lblSteam.Text = "Steam 国际服目录（Crossout）：";
            lblSteam.AutoSize = true;
            lblSteam.Location = new Point(20, y);
            this.Controls.Add(lblSteam);

            y += 23;
            txtSteamDir = new TextBox();
            txtSteamDir.Location = new Point(20, y);
            txtSteamDir.Size = new Size(512, 24);
            this.Controls.Add(txtSteamDir);

            btnBrowseSteam = new Button();
            btnBrowseSteam.Text = "浏览...";
            btnBrowseSteam.Location = new Point(540, y - 1);
            btnBrowseSteam.Size = new Size(80, 26);
            btnBrowseSteam.Click += OnBrowseSteamClick;
            this.Controls.Add(btnBrowseSteam);

            y += 38;
            chkMergeCn = new CheckBox();
            chkMergeCn.Text = "同时合并本地国服最新词条（可选，补齐少量缺失并润色译名）";
            chkMergeCn.AutoSize = true;
            chkMergeCn.Location = new Point(20, y);
            chkMergeCn.CheckedChanged += OnMergeCheckedChanged;
            this.Controls.Add(chkMergeCn);

            y += 26;
            txtCnDir = new TextBox();
            txtCnDir.Location = new Point(20, y);
            txtCnDir.Size = new Size(512, 24);
            this.Controls.Add(txtCnDir);

            btnBrowseCn = new Button();
            btnBrowseCn.Text = "浏览...";
            btnBrowseCn.Location = new Point(540, y - 1);
            btnBrowseCn.Size = new Size(80, 26);
            btnBrowseCn.Click += OnBrowseCnClick;
            this.Controls.Add(btnBrowseCn);

            y += 27;
            lblCnHint = new Label();
            lblCnHint.AutoSize = true;
            lblCnHint.ForeColor = Color.FromArgb(95, 105, 120);
            lblCnHint.Location = new Point(20, y);
            this.Controls.Add(lblCnHint);

            y += 30;
            btnApply = new Button();
            btnApply.Text = "一键汉化";
            btnApply.Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold);
            btnApply.BackColor = Color.FromArgb(37, 138, 78);
            btnApply.ForeColor = Color.White;
            btnApply.FlatStyle = FlatStyle.Flat;
            btnApply.FlatAppearance.BorderSize = 0;
            btnApply.Location = new Point(20, y);
            btnApply.Size = new Size(190, 38);
            btnApply.Cursor = Cursors.Hand;
            btnApply.Click += OnApplyClick;
            this.Controls.Add(btnApply);

            btnRestore = new Button();
            btnRestore.Text = "一键还原原版";
            btnRestore.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);
            btnRestore.BackColor = Color.FromArgb(228, 232, 238);
            btnRestore.ForeColor = Color.FromArgb(35, 42, 52);
            btnRestore.FlatStyle = FlatStyle.Flat;
            btnRestore.FlatAppearance.BorderColor = Color.FromArgb(190, 198, 210);
            btnRestore.Location = new Point(225, y);
            btnRestore.Size = new Size(190, 38);
            btnRestore.Cursor = Cursors.Hand;
            btnRestore.Click += OnRestoreClick;
            this.Controls.Add(btnRestore);

            btnStatus = new Button();
            btnStatus.Text = "检查状态";
            btnStatus.Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);
            btnStatus.BackColor = Color.FromArgb(228, 232, 238);
            btnStatus.ForeColor = Color.FromArgb(35, 42, 52);
            btnStatus.FlatStyle = FlatStyle.Flat;
            btnStatus.FlatAppearance.BorderColor = Color.FromArgb(190, 198, 210);
            btnStatus.Location = new Point(430, y);
            btnStatus.Size = new Size(190, 38);
            btnStatus.Cursor = Cursors.Hand;
            btnStatus.Click += OnStatusClick;
            this.Controls.Add(btnStatus);

            y += 50;
            txtLog = new TextBox();
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.BackColor = Color.White;
            txtLog.ForeColor = Color.FromArgb(35, 42, 52);
            txtLog.Font = new Font("Consolas", 9f, FontStyle.Regular);
            txtLog.Location = new Point(20, y);
            txtLog.Size = new Size(600, 182);
            this.Controls.Add(txtLog);
        }

        private void AutoDetectPaths()
        {
            string steamDir = PatchEngine.DetectSteamCrossoutDir();
            txtSteamDir.Text = steamDir;

            string cnDir = PatchEngine.DetectCnCrossoutDir();
            if (!string.IsNullOrEmpty(cnDir))
            {
                txtCnDir.Text = cnDir;
                chkMergeCn.Checked = true;
                lblCnHint.Text = "已检测到本地国服，可合并最新简中词条。";
                lblCnHint.ForeColor = Color.FromArgb(37, 138, 78);
            }
            else
            {
                txtCnDir.Text = string.Empty;
                chkMergeCn.Checked = false;
                lblCnHint.Text = "未检测到本地国服，仍可直接使用国际服自带 99.7% 简中。";
                lblCnHint.ForeColor = Color.FromArgb(95, 105, 120);
            }

            UpdateCnControls();

            AppendLog("已自动检测路径：");
            AppendLog("  Steam 国际服: " + steamDir + (PatchEngine.IsValidSteamCrossoutDir(steamDir) ? " [有效]" : " [未找到，请手动选择]"));
            AppendLog("  本地国服    : " + (string.IsNullOrEmpty(cnDir) ? "未检测到（可选）" : cnDir + " [有效]"));
            AppendLog("提示：操作前请先退出游戏。每次 Steam 更新后重新点击“一键汉化”即可。");
        }

        private void UpdateCnControls()
        {
            bool enabled = !isBusy && chkMergeCn.Checked;
            txtCnDir.Enabled = enabled;
            btnBrowseCn.Enabled = enabled;
        }

        private void SetBusy(bool busy)
        {
            isBusy = busy;
            btnApply.Enabled = !busy;
            btnRestore.Enabled = !busy;
            btnStatus.Enabled = !busy;
            btnBrowseSteam.Enabled = !busy;
            txtSteamDir.Enabled = !busy;
            chkMergeCn.Enabled = !busy;
            UpdateCnControls();
            this.Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
        }

        private void ClearLog()
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action(ClearLog));
                return;
            }
            txtLog.Clear();
        }

        private void AppendLog(string message)
        {
            if (this.InvokeRequired)
            {
                this.BeginInvoke(new Action<string>(AppendLog), message);
                return;
            }
            txtLog.AppendText(message + "\r\n");
        }

        private void OnMergeCheckedChanged(object sender, EventArgs e)
        {
            UpdateCnControls();
        }

        private void OnBrowseSteamClick(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = "请选择 Steam 国际服《创世战车》根目录（包含 language.blk 和 data 文件夹）";
                dlg.SelectedPath = txtSteamDir.Text;
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    txtSteamDir.Text = dlg.SelectedPath;
                }
            }
        }

        private void OnBrowseCnClick(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = "请选择国服《创世战车》根目录（可选，用于合并最新中文词条）";
                dlg.SelectedPath = txtCnDir.Text;
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    txtCnDir.Text = dlg.SelectedPath;
                    if (PatchEngine.IsValidCnCrossoutDir(dlg.SelectedPath))
                    {
                        lblCnHint.Text = "国服目录有效，汉化时将自动合并最新中文词条。";
                        lblCnHint.ForeColor = Color.FromArgb(37, 138, 78);
                    }
                    else
                    {
                        lblCnHint.Text = "该目录未找到 data\\strings.pk2 或 data_china，将跳过词条合并。";
                        lblCnHint.ForeColor = Color.FromArgb(180, 90, 20);
                    }
                }
            }
        }

        private void OnApplyClick(object sender, EventArgs e)
        {
            string steamDir = txtSteamDir.Text.Trim();
            string cnDir = txtCnDir.Text.Trim();
            bool mergeCn = chkMergeCn.Checked;

            ClearLog();
            SetBusy(true);
            ThreadPool.QueueUserWorkItem(delegate (object state)
            {
                try
                {
                    PatchEngine.ApplyPatch(steamDir, cnDir, mergeCn, AppendLog);
                }
                catch (Exception ex)
                {
                    AppendLog("[错误] " + ex.Message);
                    this.BeginInvoke(new Action(delegate ()
                    {
                        MessageBox.Show(this, ex.Message, "汉化失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }));
                }
                finally
                {
                    this.BeginInvoke(new Action(delegate ()
                    {
                        SetBusy(false);
                    }));
                }
            });
        }

        private void OnRestoreClick(object sender, EventArgs e)
        {
            string steamDir = txtSteamDir.Text.Trim();

            ClearLog();
            SetBusy(true);
            ThreadPool.QueueUserWorkItem(delegate (object state)
            {
                try
                {
                    PatchEngine.RestoreOriginal(steamDir, AppendLog);
                }
                catch (Exception ex)
                {
                    AppendLog("[错误] " + ex.Message);
                    this.BeginInvoke(new Action(delegate ()
                    {
                        MessageBox.Show(this, ex.Message, "还原失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }));
                }
                finally
                {
                    this.BeginInvoke(new Action(delegate ()
                    {
                        SetBusy(false);
                    }));
                }
            });
        }

        private void OnStatusClick(object sender, EventArgs e)
        {
            string steamDir = txtSteamDir.Text.Trim();
            ClearLog();
            SetBusy(true);
            ThreadPool.QueueUserWorkItem(delegate (object state)
            {
                try
                {
                    string report = PatchEngine.GetStatusReport(steamDir);
                    AppendLog(report);
                }
                catch (Exception ex)
                {
                    AppendLog("[错误] " + ex.Message);
                }
                finally
                {
                    this.BeginInvoke(new Action(delegate ()
                    {
                        SetBusy(false);
                    }));
                }
            });
        }
    }
}

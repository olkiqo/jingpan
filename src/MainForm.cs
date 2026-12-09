using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace JingPan
{
    public class MainForm : Form
    {
        private ScanResult _scan;
        private int _filter;
        private bool _scanning;
        private bool _busy;

        private TitleBar _titleBar;
        private Panel _body;
        private Panel _sidebar;
        private Panel _pageHost;
        private Panel _cleanPage;
        private Panel _quarantinePage;
        private Panel _rulesPage;
        private Panel _aboutPage;

        private NavButton[] _navs;
        private Label _adminLabel;
        private Label _diskLabel;
        private Label _versionLabel;
        private CardPanel _safeCard;

        private Label _pageTitle;
        private Label _pageSub;
        private Label _scanTime;
        private HeroPanel _hero;
        private Panel _filterPanel;
        private FilterChip[] _chips;
        private AccentButton _selectRec;
        private Panel _listHost;
        private ScrollPanel _listPanel;
        private EmptyState _empty;
        private LoadingOverlay _loading;
        private CardPanel _bottomBar;
        private Label _selLabel;
        private Label _selSub;
        private AccentButton _exportBtn;
        private AccentButton _cleanBtn;

        private readonly List<Control> _ordered = new List<Control>();
        private readonly List<FindingRow> _rows = new List<FindingRow>();
        private readonly List<QuarantineCard> _qCards = new List<QuarantineCard>();
        private readonly List<CardPanel> _ruleCards = new List<CardPanel>();

        private Label _qSummary;
        private AccentButton _qClear;
        private ScrollPanel _qScroll;
        private EmptyState _qEmpty;
        private Panel _qHost;
        private Panel _rulesScrollHost;
        private ScrollPanel _rulesScroll;
        private Label _aboutLog;

        public MainForm()
        {
            Text = AppInfo.ShortName + " v" + AppInfo.Version;
            ClientSize = new Size(1220, 800);
            MinimumSize = new Size(1080, 720);
            StartPosition = FormStartPosition.Manual;
            FormBorderStyle = FormBorderStyle.None;
            BackColor = Theme.Bg;
            DoubleBuffered = true;
            KeyPreview = true;
            Font = Theme.FontBody;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BuildUi();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.Style |= 0x00040000; // WS_THICKFRAME
                cp.Style |= 0x00020000; // WS_MINIMIZEBOX
                cp.Style |= 0x00010000; // WS_MAXIMIZEBOX
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Native.EnableDarkWindow(Handle);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Rectangle wa = Screen.FromControl(this).WorkingArea;
            Location = new Point(wa.Left + (wa.Width - Width) / 2, wa.Top + (wa.Height - Height) / 2);
            LayoutAll();
            Timer t = new Timer();
            t.Interval = 260;
            t.Tick += delegate
            {
                t.Stop();
                t.Dispose();
                if (_scan == null && !_scanning) StartScan();
            };
            t.Start();
        }

        private void BuildUi()
        {
            _titleBar = new TitleBar(this);
            _titleBar.Dock = DockStyle.Top;

            _body = new Panel();
            _body.Dock = DockStyle.Fill;
            _body.BackColor = Theme.Bg;

            _sidebar = BuildSidebar();
            _sidebar.Dock = DockStyle.Left;

            _pageHost = new Panel();
            _pageHost.Dock = DockStyle.Fill;
            _pageHost.BackColor = Theme.Bg;

            _body.Controls.Add(_pageHost);
            _body.Controls.Add(_sidebar);
            Controls.Add(_body);
            Controls.Add(_titleBar);

            BuildCleanPage();
            BuildQuarantinePage();
            BuildRulesPage();
            BuildAboutPage();
            _pageHost.Controls.Add(_cleanPage);
            _pageHost.Controls.Add(_quarantinePage);
            _pageHost.Controls.Add(_rulesPage);
            _pageHost.Controls.Add(_aboutPage);
            ShowPage(0);
        }

        private Panel BuildSidebar()
        {
            Panel p = new Panel();
            p.Width = 228;
            p.BackColor = Theme.Sidebar;
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(Theme.BorderSoft))
                    e.Graphics.DrawLine(pen, p.Width - 1, 0, p.Width - 1, p.Height);
            };

            Label cap = new Label();
            cap.Text = "工作台";
            cap.Font = Theme.FontTiny;
            cap.ForeColor = Theme.Muted;
            cap.BackColor = Theme.Sidebar;
            cap.AutoSize = false;
            cap.TextAlign = ContentAlignment.MiddleLeft;
            cap.Location = new Point(28, 20);
            cap.Size = new Size(160, 20);
            p.Controls.Add(cap);

            _navs = new NavButton[4];
            string[] labels = new string[] { "一键清理", "隔离区", "规则库", "关于" };
            string[] glyphs = new string[] { "\uE74C", "\uE7B8", "\uE8F1", "\uE946" };
            for (int i = 0; i < 4; i++)
            {
                NavButton b = new NavButton();
                b.Text = labels[i];
                b.IconGlyph = glyphs[i];
                b.Location = new Point(12, 58 + i * 50);
                b.Width = 204;
                int idx = i;
                b.Click += delegate { ShowPage(idx); };
                p.Controls.Add(b);
                _navs[i] = b;
            }

            _adminLabel = new Label();
            _adminLabel.Font = Theme.FontTiny;
            _adminLabel.ForeColor = Theme.Muted;
            _adminLabel.BackColor = Theme.Sidebar;
            _adminLabel.AutoSize = false;
            _adminLabel.TextAlign = ContentAlignment.MiddleLeft;
            _adminLabel.Text = "标准权限";
            p.Controls.Add(_adminLabel);

            _diskLabel = new Label();
            _diskLabel.Font = Theme.FontTiny;
            _diskLabel.ForeColor = Theme.Muted;
            _diskLabel.BackColor = Theme.Sidebar;
            _diskLabel.AutoSize = false;
            _diskLabel.TextAlign = ContentAlignment.MiddleLeft;
            p.Controls.Add(_diskLabel);

            CardPanel safe = new CardPanel();
            _safeCard = safe;
            safe.FillColor = Theme.Card;
            safe.BorderColor = Theme.BorderSoft;
            safe.Radius = 10;
            safe.Size = new Size(196, 96);
            safe.Location = new Point(16, 600);
            safe.Anchor = AnchorStyles.Left | AnchorStyles.Bottom;
            p.Controls.Add(safe);

            Label st = new Label();
            st.Text = "安全模式";
            st.Font = Theme.FontSemibold;
            st.ForeColor = Theme.Accent;
            st.BackColor = Theme.Card;
            st.AutoSize = false;
            st.Location = new Point(14, 12);
            st.Size = new Size(160, 22);
            safe.Controls.Add(st);

            Label sd = new Label();
            sd.Text = "先隔离，后清理\n随时可一键还原";
            sd.Font = Theme.FontTiny;
            sd.ForeColor = Theme.Sub;
            sd.BackColor = Theme.Card;
            sd.AutoSize = false;
            sd.Location = new Point(14, 38);
            sd.Size = new Size(168, 40);
            safe.Controls.Add(sd);

            _versionLabel = new Label();
            _versionLabel.Text = AppInfo.ShortName + " v" + AppInfo.Version + " · by " + AppInfo.Author;
            _versionLabel.Font = Theme.FontTiny;
            _versionLabel.ForeColor = Theme.Muted;
            _versionLabel.BackColor = Theme.Sidebar;
            _versionLabel.AutoSize = false;
            _versionLabel.TextAlign = ContentAlignment.MiddleLeft;
            _versionLabel.Size = new Size(180, 18);
            p.Controls.Add(_versionLabel);

            p.Resize += delegate { LayoutSidebar(); };
            LayoutSidebar();
            return p;
        }

        private void LayoutSidebar()
        {
            if (_sidebar == null) return;
            int h = _sidebar.Height;
            _versionLabel.Location = new Point(24, h - 26);
            _adminLabel.Location = new Point(24, h - 150);
            _adminLabel.Size = new Size(180, 18);
            _diskLabel.Location = new Point(24, h - 130);
            _diskLabel.Size = new Size(180, 18);
            if (_safeCard != null) _safeCard.Top = h - 112;

            bool admin = Native.IsAdmin();
            _adminLabel.Text = admin ? "管理员权限" : "标准权限";
            _adminLabel.ForeColor = admin ? Theme.Accent : Theme.Muted;
            try
            {
                DriveInfo d = new DriveInfo(Path.GetPathRoot(Application.StartupPath));
                _diskLabel.Text = "C: 可用 " + (d.AvailableFreeSpace / 1024L / 1024 / 1024) + " GB";
            }
            catch { _diskLabel.Text = ""; }
        }

        private void BuildCleanPage()
        {
            _cleanPage = new Panel();
            _cleanPage.Dock = DockStyle.Fill;
            _cleanPage.BackColor = Theme.Bg;

            _pageTitle = MakeLabel("一键清理", Theme.FontPageTitle, Theme.Text);
            _pageSub = MakeLabel("扫描并清除软件捆绑的看图、播放器、桌面组件等无关模块", Theme.FontSmall, Theme.Sub);
            _scanTime = MakeLabel("", Theme.FontTiny, Theme.Muted);
            _scanTime.TextAlign = ContentAlignment.MiddleRight;

            _hero = new HeroPanel();
            _hero.PrimaryClick += delegate
            {
                if (_scan == null) StartScan();
                else CleanSelected();
            };
            _hero.SecondaryClick += delegate { StartScan(); };

            _filterPanel = new Panel();
            _filterPanel.BackColor = Theme.Bg;
            _chips = new FilterChip[4];
            string[] names = new string[] { "全部", "推荐清理", "谨慎选择", "深度清理" };
            int x = 0;
            for (int i = 0; i < 4; i++)
            {
                FilterChip c = new FilterChip();
                c.Label = names[i];
                c.Location = new Point(x, 0);
                c.Selected = i == 0;
                int idx = i;
                c.Click += delegate { _filter = idx; UpdateChips(); BuildFindings(); };
                _filterPanel.Controls.Add(c);
                _chips[i] = c;
                x += c.Width + 10;
            }
            _selectRec = new AccentButton();
            _selectRec.Variant = ButtonVariant.Subtle;
            _selectRec.Font = Theme.FontSmall;
            _selectRec.Text = "全选推荐";
            _selectRec.Size = new Size(96, 30);
            _selectRec.Click += delegate { SelectRecommended(); };
            _filterPanel.Controls.Add(_selectRec);

            _listHost = new Panel();
            _listHost.BackColor = Theme.Bg;
            _listPanel = new ScrollPanel();
            _listPanel.Dock = DockStyle.Fill;
            _empty = new EmptyState();
            _empty.Dock = DockStyle.Fill;
            _empty.Visible = false;
            _loading = new LoadingOverlay();
            _loading.Dock = DockStyle.Fill;
            _loading.Visible = false;
            _listHost.Controls.Add(_listPanel);
            _listHost.Controls.Add(_empty);
            _listHost.Controls.Add(_loading);
            _listPanel.Resize += delegate { RelayoutList(); };

            _bottomBar = new CardPanel();
            _bottomBar.Radius = 12;
            _bottomBar.FillColor = Theme.Card;
            _bottomBar.BorderColor = Theme.BorderSoft;
            _selLabel = MakeLabel("尚未扫描", Theme.FontSemibold, Theme.Text);
            _selSub = MakeLabel("扫描后在这里查看可释放空间", Theme.FontTiny, Theme.Muted);
            _selLabel.BackColor = Theme.Card;
            _selSub.BackColor = Theme.Card;

            _exportBtn = new AccentButton();
            _exportBtn.Variant = ButtonVariant.Ghost;
            _exportBtn.Font = Theme.FontSmall;
            _exportBtn.Text = "导出报告";
            _exportBtn.Size = new Size(96, 36);
            _exportBtn.Enabled = false;
            _exportBtn.Click += delegate { ExportReport(); };

            _cleanBtn = new AccentButton();
            _cleanBtn.Text = "一键清理";
            _cleanBtn.IconGlyph = "\uE74D";
            _cleanBtn.Size = new Size(136, 40);
            _cleanBtn.Enabled = false;
            _cleanBtn.Click += delegate { CleanSelected(); };

            _bottomBar.Controls.Add(_selLabel);
            _bottomBar.Controls.Add(_selSub);
            _bottomBar.Controls.Add(_exportBtn);
            _bottomBar.Controls.Add(_cleanBtn);

            _cleanPage.Controls.Add(_pageTitle);
            _cleanPage.Controls.Add(_pageSub);
            _cleanPage.Controls.Add(_scanTime);
            _cleanPage.Controls.Add(_hero);
            _cleanPage.Controls.Add(_filterPanel);
            _cleanPage.Controls.Add(_listHost);
            _cleanPage.Controls.Add(_bottomBar);
            _cleanPage.Resize += delegate { LayoutCleanPage(); };
        }

        private Label MakeLabel(string text, Font font, Color color)
        {
            Label l = new Label();
            l.Text = text;
            l.Font = font;
            l.ForeColor = color;
            l.BackColor = Theme.Bg;
            l.AutoSize = false;
            l.TextAlign = ContentAlignment.MiddleLeft;
            return l;
        }

        private void LayoutCleanPage()
        {
            if (_cleanPage == null) return;
            int w = _cleanPage.ClientSize.Width;
            int h = _cleanPage.ClientSize.Height;
            int pad = 34;
            int cw = w - pad * 2;

            _pageTitle.Location = new Point(pad, 10);
            _pageTitle.Size = new Size(360, 40);
            _pageSub.Location = new Point(pad, 48);
            _pageSub.Size = new Size(cw - 320, 22);
            _scanTime.Location = new Point(w - pad - 300, 20);
            _scanTime.Size = new Size(300, 20);

            _hero.Location = new Point(pad, 86);
            _hero.Size = new Size(cw, 160);

            _filterPanel.Location = new Point(pad, 258);
            _filterPanel.Size = new Size(cw, 32);
            int x = 0;
            foreach (FilterChip c in _chips)
            {
                c.Location = new Point(x, 0);
                x += c.Width + 10;
            }
            _selectRec.Location = new Point(cw - _selectRec.Width, 1);
            _selectRec.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            int listTop = 298;
            int bottomH = 64;
            _listHost.Location = new Point(pad, listTop);
            _listHost.Size = new Size(cw, Math.Max(120, h - listTop - bottomH - 8));

            _bottomBar.Location = new Point(pad, h - bottomH);
            _bottomBar.Size = new Size(cw, 56);
            _selLabel.Location = new Point(18, 8);
            _selLabel.Size = new Size(360, 22);
            _selSub.Location = new Point(18, 29);
            _selSub.Size = new Size(cw - 420, 18);
            _cleanBtn.Location = new Point(cw - 18 - _cleanBtn.Width, 8);
            _exportBtn.Location = new Point(cw - 18 - _cleanBtn.Width - 10 - _exportBtn.Width, 10);
        }

        private void ShowPage(int idx)
        {
            if (_cleanPage == null) return;
            _cleanPage.Visible = idx == 0;
            _quarantinePage.Visible = idx == 1;
            _rulesPage.Visible = idx == 2;
            _aboutPage.Visible = idx == 3;
            for (int i = 0; i < _navs.Length; i++) _navs[i].Selected = i == idx;
            if (idx == 1) RefreshQuarantine();
            if (idx == 2) LayoutRules();
            if (idx == 3) LayoutAbout();
        }

        private void UpdateChips()
        {
            int total = _scan == null ? 0 : _scan.Findings.Count;
            int rec = 0, cau = 0, deep = 0;
            if (_scan != null)
            {
                foreach (Finding f in _scan.Findings)
                {
                    if (f.Risk == Risk.Recommended) rec++;
                    else if (f.Risk == Risk.Caution) cau++;
                    else deep++;
                }
            }
            int[] counts = new int[] { total, rec, cau, deep };
            for (int i = 0; i < _chips.Length; i++)
            {
                _chips[i].Count = counts[i];
                _chips[i].Selected = i == _filter;
                _chips[i].Invalidate();
            }
        }

        private void StartScan()
        {
            StartScanAsync();
        }

        private async void StartScanAsync()
        {
            if (_scanning || _busy) return;
            _scanning = true;
            _scan = null;
            _ordered.Clear();
            _rows.Clear();
            _listPanel.Controls.Clear();
            _empty.Visible = false;
            _loading.Start("正在检查已安装软件…");
            _hero.SetData(0, 0, 0, 0, 0, 0, false);
            _hero.Primary.Enabled = false;
            _cleanBtn.Enabled = false;
            _exportBtn.Enabled = false;
            _scanTime.Text = "正在扫描…";
            UpdateChips();

            try
            {
                ScanResult r = await Task.Run(delegate { return Rules.Scan(); });
                _scan = r;
                _scanning = false;
                _loading.Stop();
                _scanTime.Text = "上次扫描 " + r.ScannedAt.ToString("HH:mm:ss");
                BuildFindings();
                UpdateHero();
            }
            catch (Exception ex)
            {
                _scanning = false;
                _loading.Stop();
                Log.Error("Scan failed: " + ex);
                InfoDialog d = new InfoDialog("扫描失败", "无法完成扫描", ex.Message);
                d.ShowDialog(this);
                UpdateHero();
            }
        }

        private void BuildFindings()
        {
            _ordered.Clear();
            _rows.Clear();
            _listPanel.SuspendLayout();
            foreach (Control c in _listPanel.Controls) c.Dispose();
            _listPanel.Controls.Clear();

            if (_scan != null)
            {
                string[] order = new string[] { Rules.Vendor.Baidu, Rules.Vendor.Quark, Rules.Vendor.Thunder, Rules.Vendor.Other };
                foreach (string vendor in order)
                {
                    List<Finding> items = new List<Finding>();
                    foreach (Finding f in _scan.Findings)
                    {
                        if (f.Vendor != vendor) continue;
                        if (_filter == 1 && f.Risk != Risk.Recommended) continue;
                        if (_filter == 2 && f.Risk != Risk.Caution) continue;
                        if (_filter == 3 && f.Risk != Risk.Deep) continue;
                        items.Add(f);
                    }
                    if (items.Count == 0) continue;

                    long size = 0;
                    foreach (Finding f in items) size += f.Size;
                    GroupHeader gh = new GroupHeader();
                    gh.Text = vendor;
                    gh.Sub = items.Count + " 项 · " + Fmt.Bytes(size);
                    gh.DotColor = Theme.VendorColor(Rules.VendorKey(vendor));
                    AddOrdered(gh);

                    items.Sort(delegate(Finding a, Finding b)
                    {
                        int r = ((int)a.Risk).CompareTo((int)b.Risk);
                        if (r != 0) return r;
                        return b.Size.CompareTo(a.Size);
                    });
                    foreach (Finding f in items)
                    {
                        FindingRow row = new FindingRow();
                        row.SetFinding(f);
                        row.SelectionChanged += delegate { UpdateHero(); };
                        row.ExpandedChanged += delegate { RelayoutList(); };
                        AddOrdered(row);
                        _rows.Add(row);
                    }
                }
            }

            _listPanel.ResumeLayout();
            _listPanel.AutoScrollPosition = new Point(0, 0);
            RelayoutList();
            UpdateChips();
            UpdateEmptyState();
        }

        private void AddOrdered(Control c)
        {
            _listPanel.Controls.Add(c);
            _ordered.Add(c);
        }

        private void RelayoutList()
        {
            if (_listPanel == null) return;
            int width = Math.Max(320, _listPanel.ClientSize.Width - 24);
            int y = 6;
            foreach (Control c in _ordered)
            {
                c.Left = 12;
                c.Width = width;
                c.Top = y;
                y += c.Height + 2;
            }
            _listPanel.AutoScrollMinSize = new Size(0, y + 8);
        }

        private void UpdateEmptyState()
        {
            if (_empty == null) return;
            bool empty = _ordered.Count == 0;
            _empty.Visible = empty && !_scanning;
            if (!empty) return;
            if (_scan == null) { _empty.Title = "准备扫描"; _empty.Subtitle = "正在检查系统中的捆绑组件…"; }
            else if (_scan.Findings.Count == 0)
            {
                _empty.Title = "没有发现可清理的伴随组件";
                _empty.Subtitle = "这台电脑当前很干净，或相关软件未安装。";
            }
            else
            {
                _empty.Title = "当前筛选下没有项目";
                _empty.Subtitle = "切换上方的筛选条件查看其他结果。";
            }
            _empty.BringToFront();
            _empty.Invalidate();
        }

        private void UpdateHero()
        {
            if (_scan == null)
            {
                _hero.SetData(0, 0, 0, 0, 0, 0, false);
                _selLabel.Text = _scanning ? "正在扫描…" : "尚未扫描";
                _selSub.Text = _scanning ? "正在读取已安装软件与组件信息" : "扫描后在这里查看可释放空间";
                _cleanBtn.Enabled = false;
                _exportBtn.Enabled = false;
                return;
            }

            int sel = 0, rec = 0, cau = 0, deep = 0;
            long size = 0;
            foreach (Finding f in _scan.Findings)
            {
                if (!f.Selected) continue;
                sel++;
                size += f.Size;
                if (f.Risk == Risk.Recommended) rec++;
                else if (f.Risk == Risk.Caution) cau++;
                else deep++;
            }
            _hero.SetData(size, sel, _scan.Findings.Count, rec, cau, deep, true);
            _hero.Primary.Enabled = sel > 0 && !_busy && !_scanning;
            _selLabel.Text = sel == 0 ? "未选择任何项目" : "已选择 " + sel + " 项";
            _selSub.Text = sel == 0 ? "勾选项目后即可一键清理" : "预计释放 " + Fmt.Bytes(size) +
                ((cau + deep) > 0 ? "  ·  含谨慎项目" : "");
            _selSub.ForeColor = (cau + deep) > 0 ? Theme.Warn : Theme.Muted;
            _cleanBtn.Enabled = sel > 0 && !_busy && !_scanning;
            _exportBtn.Enabled = !_busy;
            _selectRec.Enabled = !_busy && !_scanning;
        }

        private void SelectRecommended()
        {
            if (_scan == null) return;
            foreach (Finding f in _scan.Findings) f.Selected = f.Risk == Risk.Recommended;
            foreach (FindingRow row in _rows) row.SetFinding(row.Data);
            UpdateHero();
        }

        private async void CleanSelected()
        {
            if (_scan == null || _busy) return;
            List<Finding> selected = new List<Finding>();
            foreach (Finding f in _scan.Findings) if (f.Selected) selected.Add(f);
            if (selected.Count == 0) return;

            ConfirmDialog confirm = new ConfirmDialog(selected, _scan.IsAdmin);
            if (confirm.ShowDialog(this) != DialogResult.OK) return;

            if (Cleaner.NeedsAdmin(selected) && !_scan.IsAdmin)
            {
                RunElevatedClean(selected, confirm.Options);
                return;
            }

            _busy = true;
            _loading.Start("正在清理…");
            _cleanBtn.Enabled = false;
            _hero.Primary.Enabled = false;
            _selectRec.Enabled = false;

            try
            {
                Progress<CleanProgress> progress = new Progress<CleanProgress>(delegate(CleanProgress p)
                {
                    _loading.SetStatus(p.Text, p.Percent);
                });
                CleanReport report = await Task.Run(delegate
                {
                    return Cleaner.Clean(selected, confirm.Options, delegate(string text, int pct)
                    {
                        ((IProgress<CleanProgress>)progress).Report(new CleanProgress { Text = text, Percent = pct });
                    });
                });

                _loading.Stop();
                _busy = false;
                ResultDialog rd = new ResultDialog(report.FreedBytes, report.CleanedItems, report.ErrorCount, "");
                rd.ShowDialog(this);
                if (rd.OpenQuarantine) ShowPage(1);
                StartScan();
            }
            catch (Exception ex)
            {
                _loading.Stop();
                _busy = false;
                Log.Error("Clean failed: " + ex);
                InfoDialog d = new InfoDialog("清理失败", "操作没有完成", ex.Message);
                d.ShowDialog(this);
                UpdateHero();
            }
        }

        private class CleanProgress
        {
            public string Text;
            public int Percent;
        }

        /// <summary>部分项目位于 Program Files / HKLM，需要管理员权限时通过 UAC 重新执行。</summary>
        private async void RunElevatedClean(List<Finding> selected, CleanOptions options)
        {
            _busy = true;
            _loading.Start("正在请求管理员权限…");
            _cleanBtn.Enabled = false;
            _hero.Primary.Enabled = false;
            _selectRec.Enabled = false;
            string resultPath = null;
            try
            {
                CleanPlan plan = new CleanPlan();
                plan.Id = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff");
                plan.CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                plan.User = Environment.UserName;
                plan.LockComponents = options.LockComponents;
                plan.RestoreAssociations = options.RestoreAssociations;
                foreach (Finding f in selected) plan.FindingIds.Add(f.Id);

                string planPath = Cleaner.WritePlan(plan);
                resultPath = Path.Combine(Paths.PlansRoot, plan.Id + ".result.json");
                if (File.Exists(resultPath)) File.Delete(resultPath);

                ProcessStartInfo psi = new ProcessStartInfo(Paths.ExePath,
                    "--elevated-clean \"" + planPath + "\" \"" + resultPath + "\"");
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                try { psi.WorkingDirectory = Path.GetDirectoryName(Paths.ExePath); } catch { }

                Process proc = Process.Start(psi);
                await Task.Run(delegate { proc.WaitForExit(900000); });

                _loading.Stop();
                _busy = false;

                CleanResult res = null;
                if (File.Exists(resultPath))
                {
                    try { res = Json.Deserialize<CleanResult>(File.ReadAllText(resultPath, Encoding.UTF8)); }
                    catch { }
                }
                if (res == null)
                {
                    InfoDialog d = new InfoDialog("未完成", "管理员模式下没有返回结果",
                        "可能取消了 UAC 授权，或被安全软件拦截。可以重试，或右键“以管理员身份运行”净界。");
                    d.ShowDialog(this);
                }
                else
                {
                    ResultDialog rd = new ResultDialog(res.FreedBytes, res.CleanedItems, res.ErrorCount, "");
                    rd.ShowDialog(this);
                    if (rd.OpenQuarantine) ShowPage(1);
                }
                StartScan();
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                _loading.Stop();
                _busy = false;
                if (ex.NativeErrorCode == 1223)
                {
                    InfoDialog d = new InfoDialog("已取消", "没有获得管理员权限", "清理未执行，文件没有任何改动。");
                    d.ShowDialog(this);
                }
                else
                {
                    InfoDialog d = new InfoDialog("无法提权", "启动管理员模式失败", ex.Message);
                    d.ShowDialog(this);
                }
                UpdateHero();
            }
            catch (Exception ex)
            {
                _loading.Stop();
                _busy = false;
                Log.Error("Elevated clean failed: " + ex);
                InfoDialog d = new InfoDialog("清理失败", "操作没有完成", ex.Message);
                d.ShowDialog(this);
                UpdateHero();
            }
        }

        private void ExportReport()
        {
            if (_scan == null) return;
            try
            {
                string dir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                if (string.IsNullOrEmpty(dir)) dir = Paths.UserProfile;
                string file = Path.Combine(dir, "净界-扫描报告-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt");
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("净界 · 捆绑组件扫描报告");
                sb.AppendLine("时间：" + _scan.ScannedAt.ToString("yyyy-MM-dd HH:mm:ss"));
                sb.AppendLine("系统：" + Environment.OSVersion.VersionString + " / " + Environment.UserName);
                sb.AppendLine("管理员：" + (_scan.IsAdmin ? "是" : "否"));
                sb.AppendLine("发现：" + _scan.Findings.Count + " 项，合计 " + Fmt.Bytes(_scan.TotalSize));
                sb.AppendLine("已选：" + _scan.SelectedCount + " 项，预计释放 " + Fmt.Bytes(_scan.SelectedSize));
                sb.AppendLine(new string('-', 72));
                foreach (Finding f in _scan.Findings)
                {
                    sb.AppendLine((f.Selected ? "[x] " : "[ ] ") + f.Vendor + " / " + f.Title);
                    sb.AppendLine("    风险：" + f.RiskLabel + "  大小：" + f.SizeLabel +
                                  (f.FileCount > 0 ? "  (" + f.FileCount + " 个文件)" : ""));
                    if (!string.IsNullOrEmpty(f.Path)) sb.AppendLine("    路径：" + f.Path);
                    sb.AppendLine("    说明：" + f.Summary);
                    sb.AppendLine();
                }
                File.WriteAllText(file, sb.ToString(), Encoding.UTF8);
                InfoDialog d = new InfoDialog("报告已导出", "扫描结果已保存到桌面", file);
                d.ShowDialog(this);
            }
            catch (Exception ex)
            {
                InfoDialog d = new InfoDialog("导出失败", "无法写入报告文件", ex.Message);
                d.ShowDialog(this);
            }
        }

        // ---------------- quarantine ----------------

        private void BuildQuarantinePage()
        {
            _quarantinePage = new Panel();
            _quarantinePage.Dock = DockStyle.Fill;
            _quarantinePage.BackColor = Theme.Bg;

            Label title = MakeLabel("隔离区", Theme.FontPageTitle, Theme.Text);
            title.Location = new Point(34, 16);
            title.Size = new Size(360, 40);
            Label sub = MakeLabel("清理的文件先放在这里，确认无误后再彻底删除", Theme.FontSmall, Theme.Sub);
            sub.Location = new Point(34, 56);
            sub.Size = new Size(700, 22);

            CardPanel sum = new CardPanel();
            sum.Radius = 12;
            sum.FillColor = Theme.Card;
            sum.BorderColor = Theme.BorderSoft;
            sum.Location = new Point(34, 92);
            sum.Size = new Size(500, 82);

            _qSummary = MakeLabel("暂无隔离文件", Theme.FontSemibold, Theme.Text);
            _qSummary.BackColor = Theme.Card;
            _qSummary.Location = new Point(18, 16);
            _qSummary.Size = new Size(460, 24);
            sum.Controls.Add(_qSummary);

            Label qs = MakeLabel("还原后文件会回到原位置；如目标已存在，则跳过该文件。", Theme.FontTiny, Theme.Muted);
            qs.BackColor = Theme.Card;
            qs.Location = new Point(18, 44);
            qs.Size = new Size(460, 20);
            sum.Controls.Add(qs);

            _qClear = new AccentButton();
            _qClear.Variant = ButtonVariant.Ghost;
            _qClear.Text = "清空隔离区";
            _qClear.Size = new Size(120, 32);
            _qClear.Location = new Point(1020, 112);
            _qClear.Click += delegate { ClearQuarantine(); };
            _qClear.Enabled = false;
            _quarantinePage.Controls.Add(_qClear);

            _qHost = new Panel();
            _qHost.Location = new Point(34, 192);
            _qHost.Size = new Size(1150, 500);
            _qHost.BackColor = Theme.Bg;

            _qScroll = new ScrollPanel();
            _qScroll.Dock = DockStyle.Fill;
            _qEmpty = new EmptyState();
            _qEmpty.Dock = DockStyle.Fill;
            _qEmpty.Title = "隔离区是空的";
            _qEmpty.Subtitle = "清理的捆绑组件会先出现在这里。";
            _qEmpty.Visible = false;
            _qHost.Controls.Add(_qScroll);
            _qHost.Controls.Add(_qEmpty);
            _qScroll.Resize += delegate { LayoutQuarantineCards(); };

            _quarantinePage.Controls.Add(title);
            _quarantinePage.Controls.Add(sub);
            _quarantinePage.Controls.Add(sum);
            _quarantinePage.Controls.Add(_qHost);
            _quarantinePage.Resize += delegate
            {
                int w = _quarantinePage.ClientSize.Width;
                int h = _quarantinePage.ClientSize.Height;
                _qHost.Size = new Size(w - 68, h - 208);
                _qClear.Location = new Point(w - 34 - _qClear.Width, 112);
                sum.Size = new Size(Math.Min(600, w - 68), 82);
                _qSummary.Size = new Size(sum.Width - 36, 24);
                qs.Size = new Size(sum.Width - 36, 20);
            };
        }

        private void RefreshQuarantine()
        {
            if (_qScroll == null) return;
            foreach (Control c in _qScroll.Controls) c.Dispose();
            _qScroll.Controls.Clear();
            _qCards.Clear();
            List<Manifest> list = Quarantine.ListSessions();
            long total = 0;
            int items = 0;
            foreach (Manifest m in list)
            {
                total += m.TotalBytes;
                items += m.ItemCount;
                QuarantineCard card = new QuarantineCard();
                card.SetManifest(m);
                card.RestoreRequested += delegate { RestoreSession(card.Data); };
                card.DeleteRequested += delegate { DeleteSession(card.Data); };
                _qScroll.Controls.Add(card);
                _qCards.Add(card);
            }
            _qSummary.Text = list.Count == 0 ? "暂无隔离文件" :
                list.Count + " 次清理 · " + items + " 个项目 · " + Fmt.Bytes(total);
            _qClear.Enabled = list.Count > 0;
            _qEmpty.Visible = list.Count == 0;
            if (list.Count == 0) _qEmpty.BringToFront();
            LayoutQuarantineCards();
        }

        private void LayoutQuarantineCards()
        {
            int width = Math.Max(400, _qScroll.ClientSize.Width - 24);
            int y = 4;
            foreach (QuarantineCard c in _qCards)
            {
                c.Left = 12;
                c.Width = width;
                c.Top = y;
                y += c.Height + 10;
            }
            _qScroll.AutoScrollMinSize = new Size(0, y + 8);
        }

        private async void RestoreSession(Manifest m)
        {
            if (m == null || _busy) return;
            MessageDialog d = new MessageDialog("还原这次清理？", "文件将回到原来的位置",
                "将还原 " + m.ItemCount + " 个项目（" + Fmt.Bytes(m.TotalBytes) + "）。\r\n" +
                "如果目标位置已经存在文件，会跳过冲突项，不会覆盖。", "开始还原", false);
            if (d.ShowDialog(this) != DialogResult.OK) return;

            _busy = true;
            _loading.Start("正在还原…");
            try
            {
                RestoreReport r = await Task.Run(delegate { return Quarantine.Restore(m); });
                _loading.Stop();
                _busy = false;
                string msg = "已恢复 " + r.RestoredFiles + " 个文件、" + r.RestoredRegistry + " 项注册表。";
                if (r.Errors > 0) msg += "\r\n" + r.Errors + " 项未完成，详情见日志。";
                InfoDialog info = new InfoDialog("还原完成", "文件已回到原位置", msg);
                info.ShowDialog(this);
                RefreshQuarantine();
                StartScan();
            }
            catch (Exception ex)
            {
                _loading.Stop();
                _busy = false;
                InfoDialog info = new InfoDialog("还原失败", "操作没有完成", ex.Message);
                info.ShowDialog(this);
            }
        }

        private void DeleteSession(Manifest m)
        {
            if (m == null || _busy) return;
            MessageDialog d = new MessageDialog("彻底删除这次备份？", "删除后无法恢复",
                "将永久删除 " + m.ItemCount + " 个项目（" + Fmt.Bytes(m.TotalBytes) + "）的隔离文件。\r\n" +
                "已还原的文件不受影响。", "彻底删除", true);
            if (d.ShowDialog(this) != DialogResult.OK) return;
            UseWaitCursor = true;
            try
            {
                Quarantine.Delete(m);
            }
            finally { UseWaitCursor = false; }
            RefreshQuarantine();
        }

        private void ClearQuarantine()
        {
            List<Manifest> list = Quarantine.ListSessions();
            if (list.Count == 0) return;
            long total = 0;
            foreach (Manifest m in list) total += m.TotalBytes;
            MessageDialog d = new MessageDialog("清空隔离区？", "删除后无法恢复",
                "将永久删除 " + list.Count + " 次清理的记录，释放 " + Fmt.Bytes(total) + "。", "全部删除", true);
            if (d.ShowDialog(this) != DialogResult.OK) return;
            UseWaitCursor = true;
            try
            {
                foreach (Manifest m in list) Quarantine.Delete(m);
            }
            finally { UseWaitCursor = false; }
            RefreshQuarantine();
        }

        // ---------------- rules ----------------

        private void BuildRulesPage()
        {
            _rulesPage = new Panel();
            _rulesPage.Dock = DockStyle.Fill;
            _rulesPage.BackColor = Theme.Bg;

            Label title = MakeLabel("规则库", Theme.FontPageTitle, Theme.Text);
            title.Location = new Point(34, 16);
            title.Size = new Size(360, 40);
            Label sub = MakeLabel("内置规则全部在本地运行，覆盖常见的国产软件捆绑组件", Theme.FontSmall, Theme.Sub);
            sub.Location = new Point(34, 56);
            sub.Size = new Size(760, 22);

            _rulesScrollHost = new Panel();
            _rulesScrollHost.Location = new Point(34, 96);
            _rulesScrollHost.BackColor = Theme.Bg;
            _rulesScroll = new ScrollPanel();
            _rulesScroll.Dock = DockStyle.Fill;
            _rulesScrollHost.Controls.Add(_rulesScroll);

            _rulesPage.Controls.Add(title);
            _rulesPage.Controls.Add(sub);
            _rulesPage.Controls.Add(_rulesScrollHost);
            _rulesPage.Resize += delegate
            {
                _rulesScrollHost.Size = new Size(_rulesPage.ClientSize.Width - 68,
                    _rulesPage.ClientSize.Height - 116);
                LayoutRules();
            };

            BuildRuleCards();
        }

        private void BuildRuleCards()
        {
            AddRuleCard("百度网盘", "主功能：上传 / 下载 / 同步",
                new string[]
                {
                    "智能看图 · 381 MB · 推荐清理",
                    "视频播放组件 · 32 MB · 谨慎",
                    "AI 识别引擎 · 61 MB · 深度",
                    "语音识别 SDK · 19 MB · 深度",
                    "内置浏览器内核 · 836 MB · 深度",
                    "“智能看图”文件关联 · 推荐清理"
                });
            AddRuleCard("夸克", "主功能：网页浏览 / 下载",
                new string[]
                {
                    "夸克看图 / 媒体容器 · 9 MB · 推荐清理",
                    "网盘桌面组件 · 13 MB · 推荐清理",
                    "网络加速器（含驱动） · 61 MB · 谨慎",
                    "默认看图/媒体关联 · 推荐清理",
                    "旧版本残留（自动识别） · 推荐清理"
                });
            AddRuleCard("迅雷", "主功能：下载",
                new string[]
                {
                    "迅雷影音 / 视频播放器（XMP，约 214 MB） · 推荐清理 · 需管理员",
                    "迅雷影音播放插件 XmpPlugin · 推荐清理 · 需管理员",
                    "迅雷影音文件类型注册（xmp.*，107 项） · 推荐清理 · 需管理员",
                    "迅雷影音接管的默认打开方式 · 推荐清理",
                    "迅雷视频解码器 codecs（约 82 MB） · 谨慎 · 需管理员",
                    "迅雷目录里的 360 浏览器组件 se.exe · 谨慎 · 需管理员",
                    "迅雷浏览器 / 游戏盒子等附加程序 · 谨慎"
                });
            AddRuleCard("通用检测", "适用于未列入清单的软件",
                new string[]
                {
                    "已知主程序的 components / module 目录扫描",
                    "独立安装的看图、压缩、播放器类伴随软件",
                    "指向伴随组件的开机自启项",
                    "被第三方接管的图片/视频默认关联"
                });
        }

        private void AddRuleCard(string vendor, string desc, string[] items)
        {
            CardPanel card = new CardPanel();
            card.Radius = 12;
            card.FillColor = Theme.Card;
            card.BorderColor = Theme.BorderSoft;
            card.Height = 62 + items.Length * 24 + 12;
            card.Width = 800;

            Label t = MakeLabel(vendor, Theme.FontSection, Theme.Text);
            t.BackColor = Theme.Card;
            t.Location = new Point(18, 12);
            t.Size = new Size(360, 26);
            card.Controls.Add(t);

            Label d = MakeLabel(desc, Theme.FontTiny, Theme.Muted);
            d.BackColor = Theme.Card;
            d.Location = new Point(18, 38);
            d.Size = new Size(card.Width - 40, 18);
            card.Controls.Add(d);

            int y = 62;
            foreach (string item in items)
            {
                Label l = MakeLabel("•  " + item, Theme.FontSmall, Theme.Sub);
                l.BackColor = Theme.Card;
                l.Location = new Point(20, y);
                l.Size = new Size(card.Width - 40, 22);
                if (item.Contains("推荐")) l.ForeColor = Theme.Accent;
                else if (item.Contains("谨慎")) l.ForeColor = Theme.Warn;
                else if (item.Contains("深度")) l.ForeColor = Theme.Danger;
                card.Controls.Add(l);
                y += 24;
            }
            _rulesScroll.Controls.Add(card);
            _ruleCards.Add(card);
        }

        private void LayoutRules()
        {
            if (_rulesScroll == null) return;
            int width = Math.Max(500, _rulesScroll.ClientSize.Width - 24);
            int y = 4;
            foreach (CardPanel c in _ruleCards)
            {
                c.Left = 12;
                c.Width = width;
                c.Top = y;
                y += c.Height + 10;
                foreach (Control child in c.Controls)
                {
                    Label l = child as Label;
                    if (l != null && l.Top >= 38) l.Width = c.Width - 40;
                }
            }
            _rulesScroll.AutoScrollMinSize = new Size(0, y + 8);
        }

        // ---------------- about ----------------

        private void BuildAboutPage()
        {
            _aboutPage = new Panel();
            _aboutPage.Dock = DockStyle.Fill;
            _aboutPage.BackColor = Theme.Bg;

            Label title = MakeLabel("关于净界", Theme.FontPageTitle, Theme.Text);
            title.Location = new Point(34, 16);
            title.Size = new Size(360, 40);
            Label sub = MakeLabel("只留下软件该有的样子。", Theme.FontSmall, Theme.Sub);
            sub.Location = new Point(34, 56);
            sub.Size = new Size(600, 22);

            Panel logo = new Panel();
            logo.BackColor = Theme.Bg;
            logo.Location = new Point(34, 100);
            logo.Size = new Size(84, 84);
            logo.Paint += delegate(object s, PaintEventArgs e)
            {
                TitleBar.DrawLogo(e.Graphics, new Rectangle(0, 0, 84, 84));
            };

            Label name = MakeLabel(AppInfo.Name, new Font("Microsoft YaHei UI", 17f, FontStyle.Bold), Theme.Text);
            name.Location = new Point(136, 104);
            name.Size = new Size(420, 32);
            Label ver = MakeLabel("版本 v" + AppInfo.Version + "  ·  作者 " + AppInfo.Author +
                                  "  ·  本地运行，不上传任何数据", Theme.FontSmall, Theme.Muted);
            ver.Location = new Point(138, 138);
            ver.Size = new Size(600, 20);

            Label intro = MakeLabel("专门清理软件捆绑的“牛皮癣”组件：看图、播放器、桌面悬浮窗、\n" +
                                    "AI 引擎、旧版本残留，以及被悄悄接管的文件关联。",
                Theme.FontBody, Theme.Sub);
            intro.Location = new Point(138, 166);
            intro.Size = new Size(700, 48);

            CardPanel safety = new CardPanel();
            safety.Radius = 12;
            safety.FillColor = Theme.Card;
            safety.BorderColor = Theme.BorderSoft;
            safety.Location = new Point(34, 246);
            safety.Size = new Size(760, 224);

            Label sh = MakeLabel("安全承诺", Theme.FontSection, Theme.Text);
            sh.BackColor = Theme.Card;
            sh.Location = new Point(20, 14);
            sh.Size = new Size(300, 28);
            safety.Controls.Add(sh);

            string[] lines = new string[]
            {
                "① 只清理规则命中的伴随组件，不碰主程序与个人文件",
                "② 所有删除项先移入隔离区，支持一键还原",
                "③ 修改注册表前自动导出备份，关联可恢复",
                "④ 清理前显示风险等级，深度项目默认不勾选",
                "⑤ 全部逻辑在本地运行，不联网、不上传",
                "⑥ 系统级项目（Program Files / HKLM）会通过 UAC 请求管理员权限"
            };
            int y = 52;
            foreach (string line in lines)
            {
                Label l = MakeLabel(line, Theme.FontSmall, Theme.Sub);
                l.BackColor = Theme.Card;
                l.Location = new Point(22, y);
                l.Size = new Size(710, 24);
                safety.Controls.Add(l);
                y += 27;
            }

            CardPanel license = new CardPanel();
            license.Radius = 12;
            license.FillColor = Theme.Card;
            license.BorderColor = Theme.BorderSoft;
            license.Location = new Point(34, 484);
            license.Size = new Size(760, 116);

            Label lh = MakeLabel("版权与授权", Theme.FontSection, Theme.Text);
            lh.BackColor = Theme.Card;
            lh.Location = new Point(20, 12);
            lh.Size = new Size(300, 28);
            license.Controls.Add(lh);

            string[] licenseLines = new string[]
            {
                AppInfo.Copyright,
                AppInfo.LicenseLine2,
                AppInfo.LicenseLine3,
                AppInfo.LicenseLine4
            };
            int ly = 42;
            foreach (string line in licenseLines)
            {
                Label l = MakeLabel(line, Theme.FontTiny, Theme.Sub);
                l.BackColor = Theme.Card;
                l.Location = new Point(22, ly);
                l.Size = new Size(716, 20);
                license.Controls.Add(l);
                ly += 19;
            }

            _aboutLog = MakeLabel("日志目录：" + Paths.LogRoot, Theme.FontTiny, Theme.Muted);
            _aboutLog.Location = new Point(34, 614);
            _aboutLog.Size = new Size(760, 20);

            AccentButton openLog = new AccentButton();
            openLog.Variant = ButtonVariant.Ghost;
            openLog.Text = "打开日志文件夹";
            openLog.Size = new Size(140, 34);
            openLog.Location = new Point(34, 638);
            openLog.Click += delegate
            {
                try { Process.Start("explorer.exe", "\"" + Paths.LogRoot + "\""); } catch { }
            };

            Label foot = MakeLabel("清理深度项目可能影响软件的部分附加功能，请按需选择。\n" +
                                   "如果软件更新后组件重新出现，重新扫描即可。",
                Theme.FontTiny, Theme.Muted);
            foot.Location = new Point(34, 682);
            foot.Size = new Size(760, 42);

            _aboutPage.Controls.Add(title);
            _aboutPage.Controls.Add(sub);
            _aboutPage.Controls.Add(logo);
            _aboutPage.Controls.Add(name);
            _aboutPage.Controls.Add(ver);
            _aboutPage.Controls.Add(intro);
            _aboutPage.Controls.Add(safety);
            _aboutPage.Controls.Add(license);
            _aboutPage.Controls.Add(_aboutLog);
            _aboutPage.Controls.Add(openLog);
            _aboutPage.Controls.Add(foot);
        }

        private void LayoutAbout()
        {
            if (_aboutLog == null) return;
            _aboutLog.Text = "日志目录：" + Paths.LogRoot;
        }

        private void LayoutAll()
        {
            LayoutSidebar();
            LayoutCleanPage();
            LayoutRules();
            LayoutAbout();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Normal)
                MaximizedBounds = Screen.FromControl(this).WorkingArea;
            LayoutAll();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F5) { StartScan(); e.Handled = true; }
            else if (e.KeyCode == Keys.F6) { CleanSelected(); e.Handled = true; }
            else if (e.KeyCode == Keys.F7) { ShowPage(1); e.Handled = true; }
            else if (e.KeyCode == Keys.F8) { ShowPage(2); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x84 && WindowState == FormWindowState.Normal)
            {
                Point p = new Point((short)(m.LParam.ToInt32() & 0xFFFF),
                                    (short)((m.LParam.ToInt32() >> 16) & 0xFFFF));
                p = PointToClient(p);
                int g = 6;
                bool left = p.X <= g;
                bool right = p.X >= ClientSize.Width - g;
                bool top = p.Y <= g;
                bool bottom = p.Y >= ClientSize.Height - g;
                if (top && left) { m.Result = (IntPtr)13; return; }
                if (top && right) { m.Result = (IntPtr)14; return; }
                if (bottom && left) { m.Result = (IntPtr)16; return; }
                if (bottom && right) { m.Result = (IntPtr)17; return; }
                if (left) { m.Result = (IntPtr)10; return; }
                if (right) { m.Result = (IntPtr)11; return; }
                if (top) { m.Result = (IntPtr)12; return; }
                if (bottom) { m.Result = (IntPtr)15; return; }
            }
            base.WndProc(ref m);
        }
    }
}

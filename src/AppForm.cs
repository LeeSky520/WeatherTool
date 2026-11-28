using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WeatherTool
{
    public sealed class AppForm : Form
    {
        readonly Color Ink = Color.FromArgb(24, 46, 57), Muted = Color.FromArgb(101, 119, 128), Teal = Color.FromArgb(21, 126, 115), TealDark = Color.FromArgb(16, 86, 88), Border = Color.FromArgb(220, 231, 235);
        readonly Font TitleFont = new Font("Microsoft YaHei UI", 22, FontStyle.Bold), SectionFont = new Font("Microsoft YaHei UI", 11, FontStyle.Bold), BodyFont = new Font("Microsoft YaHei UI", 9F);
        readonly TextBox searchBox = new TextBox(); readonly ComboBox countryBox = new ComboBox(); readonly Button searchButton = new Button(); readonly ListBox searchResults = new ListBox(); readonly Button addButton = new Button(); readonly DataGridView cityGrid = new DataGridView(); readonly Button queryButton = new Button(); readonly Button clearButton = new Button(); readonly Button compareButton = new Button(); readonly Button txtButton = new Button(); readonly Button xlsxButton = new Button(); readonly Button htmlButton = new Button(); readonly Label statusLabel = new Label(); readonly FlowLayoutPanel chipPanel = new FlowLayoutPanel(); readonly TabControl tabs = new TabControl(); readonly RichTextBox summaryBox = new RichTextBox(); readonly DataGridView currentGrid = new DataGridView(); readonly DataGridView dailyGrid = new DataGridView(); readonly DataGridView hourlyGrid = new DataGridView(); readonly ComboBox compareA = new ComboBox(); readonly ComboBox compareB = new ComboBox(); readonly Label compareInfo = new Label(); readonly DataGridView compareGrid = new DataGridView(); readonly DataGridView detailsGrid = new DataGridView(); readonly ListBox logBox = new ListBox(); readonly ProgressBar progress = new ProgressBar(); readonly CancellationTokenSource cancellation = new CancellationTokenSource(); readonly WeatherApi api = new WeatherApi();
        List<CityEntry> entries = new List<CityEntry>(); bool busy;
        SplitContainer sidebarSplit, workspaceSplit, toolbarSplit;
        Label workspaceStatsLabel;
        LayoutSettings layoutSettings;

        public AppForm()
        {
            layoutSettings = LayoutSettings.Load();
            AutoScaleMode = AutoScaleMode.Dpi; AutoScaleDimensions = new SizeF(96F, 96F);
            Text = "Weather Tool · UAPI"; StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(1150, 740);
            Size = new Size(layoutSettings.WindowWidth, layoutSettings.WindowHeight);
            BackColor = Color.FromArgb(246, 248, 250); Font = BodyFont; DoubleBuffered = true;
            BuildUi(); BindEvents(); LoadState();
        }

        void BuildUi()
        {
            var root = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Padding = new Padding(18, 14, 18, 12), BackColor = BackColor };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 94));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(root);

            root.Controls.Add(BuildHeader(), 0, 0);

            // 主分隔容器：左侧搜索栏 | 右侧主区域
            sidebarSplit = new SplitContainer
            {
                Name = "sidebarSplit",
                Dock = DockStyle.Fill,
                Orientation = Orientation.Vertical,
                SplitterWidth = 8,
                BackColor = Border,
                TabStop = false,
                FixedPanel = FixedPanel.Panel1
            };
            sidebarSplit.Panel1.BackColor = BackColor;
            sidebarSplit.Panel2.BackColor = BackColor;
            sidebarSplit.Panel1.Controls.Add(BuildSidebar());
            sidebarSplit.Panel2.Controls.Add(BuildMain());

            root.Controls.Add(sidebarSplit, 0, 1);
        }

        Control BuildHeader()
        {
            var head = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 0, 0, 10) };
            head.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            head.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            head.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

            var titlePanel = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2, ColumnCount = 1, Margin = Padding.Empty };
            titlePanel.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
            titlePanel.RowStyles.Add(new RowStyle(SizeType.Percent, 38));
            titlePanel.Controls.Add(new Label { Text = "Weather Tool", AutoSize = false, Dock = DockStyle.Fill, Font = TitleFont, ForeColor = Ink, Margin = Padding.Empty, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            titlePanel.Controls.Add(new Label { Text = "城市天气 · 空气质量 · 气象预警 · 对比与导出", AutoSize = false, Dock = DockStyle.Fill, ForeColor = Muted, Margin = Padding.Empty, TextAlign = ContentAlignment.MiddleLeft }, 0, 1);
            head.Controls.Add(titlePanel, 0, 0);

            var sourcePanel = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, RowCount = 1, ColumnCount = 2, Margin = Padding.Empty };
            sourcePanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            sourcePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            sourcePanel.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            sourcePanel.Controls.Add(new Label
            {
                Name = "sourceLabel",
                Text = "UAPI 天气服务\r\n当前 / 最多 7 天 / 24 小时",
                AutoSize = true,
                Anchor = AnchorStyles.Right,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Teal,
                Margin = new Padding(0, 0, 12, 0),
                Padding = new Padding(2, 6, 2, 6)
            }, 0, 0);

            var settings = new Button
            {
                Name = "apiSettingsButton",
                Text = "API 设置",
                Anchor = AnchorStyles.Right,
                Margin = new Padding(0, 8, 0, 8),
                MinimumSize = new Size(110, 44),
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(16, 8, 16, 8),
                TextAlign = ContentAlignment.MiddleCenter,
                UseMnemonic = false
            };
            StyleButton(settings, false);
            settings.Click += delegate { using (var dialog = new ApiSettings()) if (dialog.ShowDialog(this) == DialogResult.OK) statusLabel.Text = "API Key 已加密保存"; };
            sourcePanel.Controls.Add(settings, 1, 0);
            head.Controls.Add(sourcePanel, 1, 0);

            return head;
        }

        Control BuildSidebar()
        {
            var side = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(15) };
            side.Paint += PaintCard;
            var l = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 8, ColumnCount = 1 };
            l.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            l.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            l.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            l.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            l.RowStyles.Add(new RowStyle(SizeType.Absolute, 25));
            l.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            l.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
            l.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            l.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            side.Controls.Add(l);

            l.Controls.Add(new Label { Text = "添加城市", Font = SectionFont, ForeColor = Ink, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);

            var sr = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
            sr.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            sr.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
            searchBox.Dock = DockStyle.Fill;
            searchBox.Font = new Font("Microsoft YaHei UI", 10);
            searchBox.Text = "北京";
            sr.Controls.Add(searchBox, 0, 0);
            searchButton.Text = "搜索";
            searchButton.Dock = DockStyle.Fill;
            StyleButton(searchButton, true);
            searchButton.Padding = new Padding(8, 4, 8, 4);
            searchButton.AutoSize = false;
            sr.Controls.Add(searchButton, 1, 0);
            l.Controls.Add(sr, 0, 1);

            var country = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
            country.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 80));
            country.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            country.Controls.Add(new Label { Text = "国家筛选", ForeColor = Muted, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            countryBox.Dock = DockStyle.Fill;
            countryBox.DropDownStyle = ComboBoxStyle.DropDown;
            countryBox.Items.Add("全部国家（全球）");
            countryBox.Items.Add("CN");
            countryBox.Items.Add("JP");
            countryBox.Items.Add("US");
            countryBox.SelectedIndex = 0;
            country.Controls.Add(countryBox, 1, 0);
            l.Controls.Add(country, 0, 2);

            l.Controls.Add(new Label { Text = "检索结果（国外城市也可输入英文名）", ForeColor = Muted, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 3);
            searchResults.Dock = DockStyle.Fill;
            searchResults.BorderStyle = BorderStyle.FixedSingle;
            searchResults.BackColor = Color.FromArgb(251, 253, 253);
            l.Controls.Add(searchResults, 0, 4);
            addButton.Text = "+ 添加到工作区";
            addButton.Dock = DockStyle.Fill;
            StyleButton(addButton, false);
            l.Controls.Add(addButton, 0, 5);
            l.Controls.Add(new Label { Text = "提示：输入北京可能出现多个同名结果，请依据国家 / 地区 / 坐标选择。", Dock = DockStyle.Fill, ForeColor = Muted, Font = new Font("Microsoft YaHei UI", 8F) }, 0, 6);
            statusLabel.Text = "就绪";
            statusLabel.ForeColor = Teal;
            statusLabel.Dock = DockStyle.Fill;
            statusLabel.TextAlign = ContentAlignment.MiddleLeft;
            l.Controls.Add(statusLabel, 0, 7);
            return side;
        }

        Control BuildMain()
        {
            var p = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 0, 0, 0) };

            // 上：城市工作区（高度可拖动）；下：工具栏 + 详情区
            workspaceSplit = new SplitContainer
            {
                Name = "workspaceSplit",
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterWidth = 8,
                BackColor = Border,
                TabStop = false
            };
            workspaceSplit.Panel1.BackColor = BackColor;
            workspaceSplit.Panel2.BackColor = BackColor;
            workspaceSplit.Panel1.Controls.Add(BuildWorkspace());

            // 工具栏 + 详情区也可拖动
            toolbarSplit = new SplitContainer
            {
                Name = "toolbarSplit",
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterWidth = 6,
                BackColor = Border,
                TabStop = false
            };
            toolbarSplit.Panel1.BackColor = BackColor;
            toolbarSplit.Panel2.BackColor = BackColor;
            toolbarSplit.Panel1.Controls.Add(BuildToolbar());
            toolbarSplit.Panel2.Controls.Add(BuildDetails());

            workspaceSplit.Panel2.Controls.Add(toolbarSplit);
            p.Controls.Add(workspaceSplit);
            return p;
        }

        Control BuildWorkspace()
        {
            var b = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(18, 14, 18, 12) };
            b.Paint += PaintCard;
            var l = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 4 };
            l.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            l.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            l.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            l.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            l.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            b.Controls.Add(l);

            // 标题行 - 添加统计信息
            var titleRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
            titleRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            titleRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            titleRow.Controls.Add(new Label { Text = "城市工作区", Font = SectionFont, ForeColor = Ink, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, AutoSize = true }, 0, 0);
            workspaceStatsLabel = new Label { Text = "", ForeColor = Muted, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Microsoft YaHei UI", 8.5F), Padding = new Padding(12, 0, 0, 0) };
            titleRow.Controls.Add(workspaceStatsLabel, 1, 0);
            l.Controls.Add(titleRow, 0, 0);

            var workHint = new Label { Text = "勾选需要查询或导出的城市 · 支持批量查询 · 最多可保存 100 个城市", ForeColor = Muted, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Microsoft YaHei UI", 8.5F) };
            l.Controls.Add(workHint, 0, 1);

            ConfigureGrid(cityGrid, false);
            cityGrid.ColumnHeadersHeight = 36;
            cityGrid.RowTemplate.Height = 34;
            cityGrid.ScrollBars = ScrollBars.Both;
            cityGrid.Columns.Add(new DataGridViewCheckBoxColumn { Name = "pick", HeaderText = "选择", Width = 50, MinimumWidth = 50 });
            cityGrid.Columns.Add("city", "城市 / 国家");
            cityGrid.Columns.Add("region", "地区 / 坐标");
            cityGrid.Columns.Add("time", "城市时区");
            cityGrid.Columns.Add("state", "状态");
            cityGrid.Columns.Add("weather", "天气");
            cityGrid.Columns.Add("temp", "温度");
            cityGrid.Columns.Add("when", "更新时间（接口）");

            cityGrid.Columns[0].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            cityGrid.Columns[0].Width = 50;

            // 优化列宽设置
            cityGrid.Columns["city"].Width = 180;
            cityGrid.Columns["city"].MinimumWidth = 140;
            cityGrid.Columns["region"].Width = 200;
            cityGrid.Columns["region"].MinimumWidth = 160;
            cityGrid.Columns["time"].Width = 140;
            cityGrid.Columns["time"].MinimumWidth = 120;
            cityGrid.Columns["state"].Width = 100;
            cityGrid.Columns["state"].MinimumWidth = 85;
            cityGrid.Columns["weather"].Width = 90;
            cityGrid.Columns["weather"].MinimumWidth = 70;
            cityGrid.Columns["temp"].Width = 75;
            cityGrid.Columns["temp"].MinimumWidth = 65;
            cityGrid.Columns["when"].Width = 180;
            cityGrid.Columns["when"].MinimumWidth = 150;

            foreach (DataGridViewColumn col in cityGrid.Columns)
            {
                if (col.Name != "pick")
                {
                    col.ReadOnly = true;
                    col.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                }
            }

            cityGrid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            l.Controls.Add(cityGrid, 0, 2);

            chipPanel.Dock = DockStyle.Fill;
            chipPanel.AutoScroll = true;
            chipPanel.WrapContents = true;
            chipPanel.FlowDirection = FlowDirection.LeftToRight;
            chipPanel.Padding = new Padding(2, 6, 2, 2);
            l.Controls.Add(chipPanel, 0, 3);
            return b;
        }

        Control BuildToolbar()
        {
            var p = new Panel { Dock = DockStyle.Fill, BackColor = Color.FromArgb(246, 248, 250) };
            var f = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, AutoScroll = true, Padding = new Padding(0, 12, 0, 8) };
            p.Controls.Add(f);

            queryButton.Text = "查询选中城市";
            clearButton.Text = "清空工作区";
            compareButton.Text = "对比两个城市";
            txtButton.Text = "导出 TXT";
            xlsxButton.Text = "导出 Excel";
            htmlButton.Text = "输出 HTML 报告";

            StyleButton(queryButton, true);
            foreach (var x in new[] { clearButton, compareButton, txtButton, xlsxButton, htmlButton })
                StyleButton(x, false);

            progress.Width = 120;
            progress.Height = 28;
            progress.Style = ProgressBarStyle.Marquee;
            progress.Visible = false;

            foreach (Control x in new Control[] { queryButton, clearButton, compareButton, txtButton, xlsxButton, htmlButton, progress })
            {
                x.Margin = new Padding(0, 0, 10, 8);
                f.Controls.Add(x);
            }
            return p;
        }

        Control BuildDetails()
        {
            var p = new Panel { Dock = DockStyle.Fill };
            var l = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2 };
            l.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            l.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            l.Controls.Add(BuildTabs(), 0, 0);
            l.Controls.Add(new Label { Text = "天气与行政区：UAPI · 额度以账户为准 · 更新时间按接口原文显示 · 报告为离线快照", ForeColor = Muted, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Microsoft YaHei UI", 8F), Padding = new Padding(4, 0, 0, 0) }, 0, 1);
            p.Controls.Add(l);
            return p;
        }

        Control BuildTabs()
        {
            tabs.Dock = DockStyle.Fill;
            tabs.Padding = new System.Drawing.Point(14, 6);
            tabs.TabPages.Add(Overview());
            tabs.TabPages.Add(Forecasts());
            tabs.TabPages.Add(Comparison());
            tabs.TabPages.Add(Details());
            tabs.TabPages.Add(Logs());
            return tabs;
        }

        TabPage NewTab(string s) { var p = new TabPage(s); p.BackColor = Color.White; p.Padding = new Padding(12); return p; }

        TabPage Overview()
        {
            var t = NewTab("概览");
            var l = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2 };
            l.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
            l.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
            summaryBox.Dock = DockStyle.Fill;
            summaryBox.ReadOnly = true;
            summaryBox.BorderStyle = BorderStyle.None;
            summaryBox.BackColor = Color.White;
            summaryBox.Font = new Font("Microsoft YaHei UI", 10);
            l.Controls.Add(summaryBox, 0, 0);
            ConfigureGrid(currentGrid, true);
            l.Controls.Add(currentGrid, 0, 1);
            t.Controls.Add(l);
            return t;
        }

        TabPage Forecasts()
        {
            var t = NewTab("未来预报");
            var l = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 2 };
            l.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            l.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            ConfigureGrid(dailyGrid, true);
            ConfigureGrid(hourlyGrid, true);
            l.Controls.Add(dailyGrid, 0, 0);
            l.Controls.Add(hourlyGrid, 0, 1);
            t.Controls.Add(l);
            return t;
        }

        TabPage Comparison()
        {
            var t = NewTab("双城市对比");
            var l = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3 };
            l.RowStyles.Add(new RowStyle(SizeType.Absolute, 56));
            l.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
            l.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var f = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 10, 0, 0), WrapContents = true };
            compareA.Width = compareB.Width = 280;
            compareA.DropDownStyle = compareB.DropDownStyle = ComboBoxStyle.DropDownList;
            f.Controls.Add(new Label { Text = "城市 A", AutoSize = true, Padding = new Padding(0, 9, 8, 0) });
            f.Controls.Add(compareA);
            f.Controls.Add(new Label { Text = "城市 B", AutoSize = true, Padding = new Padding(18, 9, 8, 0) });
            f.Controls.Add(compareB);
            var btn = new Button { Text = "刷新对比", AutoSize = true, Margin = new Padding(12, 0, 0, 0) };
            StyleButton(btn, true);
            btn.Click += delegate { CompareSelected(); };
            f.Controls.Add(btn);
            l.Controls.Add(f, 0, 0);

            compareInfo.Text = "选择两个城市后刷新。跨时区会显示当地时间，并在报告中按 UTC 对齐逐小时温度。";
            compareInfo.Dock = DockStyle.Fill;
            compareInfo.ForeColor = Muted;
            compareInfo.Padding = new Padding(0, 6, 0, 0);
            l.Controls.Add(compareInfo, 0, 1);

            ConfigureGrid(compareGrid, true);
            l.Controls.Add(compareGrid, 0, 2);
            t.Controls.Add(l);
            return t;
        }

        TabPage Details()
        {
            var t = NewTab("空气 / 预警 / 生活指数");
            ConfigureGrid(detailsGrid, true);
            detailsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            t.Controls.Add(detailsGrid);
            return t;
        }

        TabPage Logs()
        {
            var t = NewTab("日志 / 说明");
            logBox.Dock = DockStyle.Fill;
            logBox.BorderStyle = BorderStyle.None;
            t.Controls.Add(logBox);
            return t;
        }

        void ConfigureGrid(DataGridView g, bool readOnly)
        {
            g.Dock = DockStyle.Fill;
            g.BackgroundColor = Color.White;
            g.BorderStyle = BorderStyle.None;
            g.GridColor = Border;
            g.RowHeadersVisible = false;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.ReadOnly = readOnly;
            g.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.MultiSelect = false;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersDefaultCellStyle.BackColor = TealDark;
            g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            g.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold);
            g.ColumnHeadersHeight = 34;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            g.DefaultCellStyle.Font = new Font("Microsoft YaHei UI", 8.5F);
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(219, 241, 237);
            g.DefaultCellStyle.SelectionForeColor = Ink;
            g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(247, 250, 250);
            g.RowTemplate.Height = 32;
            g.DefaultCellStyle.Padding = new Padding(4, 3, 4, 3);
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.ScrollBars = ScrollBars.Both;
        }

        void StyleButton(Button b, bool primary)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = primary ? Teal : Color.White;
            b.ForeColor = primary ? Color.White : TealDark;
            b.Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold);
            b.Padding = new Padding(14, 7, 14, 7);
            b.AutoSize = true;
            b.Cursor = Cursors.Hand;
            b.MinimumSize = new Size(80, 32);
        }

        void PaintCard(object sender, PaintEventArgs e)
        {
            var p = (Control)sender;
            using (var path = new GraphicsPath())
            {
                int radius = 12;
                path.AddArc(0, 0, radius, radius, 180, 90);
                path.AddArc(p.Width - radius, 0, radius, radius, 270, 90);
                path.AddArc(p.Width - radius, p.Height - radius, radius, radius, 0, 90);
                path.AddArc(0, p.Height - radius, radius, radius, 90, 90);
                path.CloseFigure();
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(Border, 1.5f))
                    e.Graphics.DrawPath(pen, path);
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            // 应用保存的布局设置
            try
            {
                // 设置 sidebarSplit 的最小尺寸和距离
                sidebarSplit.Panel1MinSize = 250;
                sidebarSplit.Panel2MinSize = 600;
                if (sidebarSplit.Width > sidebarSplit.Panel1MinSize + sidebarSplit.Panel2MinSize + sidebarSplit.SplitterWidth)
                {
                    int distance = Math.Max(sidebarSplit.Panel1MinSize, Math.Min(layoutSettings.SidebarDistance, sidebarSplit.Width - sidebarSplit.Panel2MinSize - sidebarSplit.SplitterWidth));
                    sidebarSplit.SplitterDistance = distance;
                }

                // 设置 workspaceSplit 的最小尺寸和距离
                workspaceSplit.Panel1MinSize = 225;
                workspaceSplit.Panel2MinSize = 280;
                if (workspaceSplit.Height > workspaceSplit.Panel1MinSize + workspaceSplit.Panel2MinSize + workspaceSplit.SplitterWidth)
                {
                    int distance = Math.Max(workspaceSplit.Panel1MinSize, Math.Min(layoutSettings.WorkspaceDistance, workspaceSplit.Height - workspaceSplit.Panel2MinSize - workspaceSplit.SplitterWidth));
                    workspaceSplit.SplitterDistance = distance;
                }

                // 设置 toolbarSplit 的最小尺寸和距离
                toolbarSplit.Panel1MinSize = 50;
                toolbarSplit.Panel2MinSize = 200;
                if (toolbarSplit.Height > toolbarSplit.Panel1MinSize + toolbarSplit.Panel2MinSize + toolbarSplit.SplitterWidth)
                {
                    int distance = Math.Max(toolbarSplit.Panel1MinSize, Math.Min(layoutSettings.ToolbarDistance, toolbarSplit.Height - toolbarSplit.Panel2MinSize - toolbarSplit.SplitterWidth));
                    toolbarSplit.SplitterDistance = distance;
                }
            }
            catch { }
        }

        void BindEvents()
        {
            searchButton.Click += async delegate { await SearchCities(); };
            searchBox.KeyDown += async delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; await SearchCities(); } };
            addButton.Click += delegate { AddSelectedCity(); };
            searchResults.DoubleClick += delegate { AddSelectedCity(); };
            countryBox.SelectedIndexChanged += delegate { };
            queryButton.Click += async delegate { await QuerySelected(); };
            clearButton.Click += delegate { ClearWorkspace(); };
            compareButton.Click += delegate { tabs.SelectedIndex = 2; CompareSelected(); };
            txtButton.Click += delegate { ExportText(); };
            xlsxButton.Click += delegate { ExportExcel(); };
            htmlButton.Click += delegate { ExportHtml(); };
            cityGrid.CellValueChanged += delegate(object s, DataGridViewCellEventArgs e) { if (e.RowIndex >= 0 && e.ColumnIndex == 0) { entries[e.RowIndex].Checked = Convert.ToBoolean(cityGrid.Rows[e.RowIndex].Cells[0].Value); RefreshChips(); UpdateWorkspaceStats(); } };
            cityGrid.CurrentCellDirtyStateChanged += delegate { if (cityGrid.IsCurrentCellDirty) cityGrid.CommitEdit(DataGridViewDataErrorContexts.Commit); };
            cityGrid.SelectionChanged += delegate { if (cityGrid.SelectedRows.Count > 0 && cityGrid.SelectedRows[0].Index < entries.Count) ShowReport(entries[cityGrid.SelectedRows[0].Index].Report); };
        }

        void LoadState()
        {
            entries = Store.Load();
            RefreshCityGrid();
            foreach (var e in entries)
                if (e.Report != null)
                    Log("已恢复缓存：" + e.City.Label + "（历史数据，请联网重新查询）");
            if (entries.Count == 0)
            {
                searchBox.Text = "北京";
                Log("欢迎使用 Weather Tool。检索城市，选择准确地区，添加后查询。");
            }
            else
            {
                var first = entries.FirstOrDefault(x => x.Report != null);
                if (first != null)
                    ShowReport(first.Report);
            }
            UpdateWorkspaceStats();
        }

        void UpdateWorkspaceStats()
        {
            int total = entries.Count;
            int queried = entries.Count(e => e.Report != null);
            int selected = entries.Count(e => e.Checked);
            workspaceStatsLabel.Text = string.Format("共 {0} 个城市 · 已查询 {1} 个 · 已选中 {2} 个", total, queried, selected);
        }

        string CountryCode() { string s = countryBox.Text.Trim(); return s.Length == 2 && s.All(char.IsLetter) ? s.ToUpperInvariant() : ""; }

        async Task SearchCities()
        {
            if (busy) return;
            SetBusy(true);
            searchResults.Items.Clear();
            statusLabel.Text = "正在检索城市...";
            try
            {
                string original = searchBox.Text.Trim();
                string corrected = WeatherApi.NormalizeSearchName(original, CountryCode());
                var found = await api.Search(corrected, CountryCode(), cancellation.Token);
                foreach (var c in found)
                    searchResults.Items.Add(c);
                if (original != corrected)
                {
                    searchBox.Text = corrected;
                    Log("JP 城市名称纠正：" + original + " → " + corrected + "（Osaka）");
                    statusLabel.Text = "已纠正为「" + corrected + "」，找到 " + found.Count + " 个结果";
                }
                else
                    statusLabel.Text = found.Count == 0 ? "未找到：请检查拼写或尝试英文名" : "找到 " + found.Count + " 个结果，请选择准确地区";
                if (found.Count > 0)
                    searchResults.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                statusLabel.Text = "检索失败";
                Log("城市检索失败：" + ex.Message);
                MessageBox.Show(ex.Message, "城市检索失败", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                SetBusy(false);
            }
        }

        void AddSelectedCity()
        {
            var c = searchResults.SelectedItem as City;
            if (c == null)
            {
                MessageBox.Show("请先从检索结果中选择一个城市。", "提示");
                return;
            }
            if (entries.Any(e => e.City.Id == c.Id))
            {
                statusLabel.Text = "该城市已在工作区";
                return;
            }
            if (entries.Count >= 100)
            {
                MessageBox.Show("最多支持 100 个城市。", "提示");
                return;
            }
            entries.Add(new CityEntry { City = c, Checked = entries.Count < 2 });
            Store.Save(entries);
            RefreshCityGrid();
            Log("已添加：" + c.Label);
            statusLabel.Text = "已添加 " + c.Name;
            UpdateWorkspaceStats();
        }

        async Task QuerySelected()
        {
            var selected = entries.Where(e => e.Checked).ToList();
            if (selected.Count == 0)
                selected = entries.ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show("请先添加城市。", "提示");
                return;
            }
            SetBusy(true);
            progress.Visible = true;
            int done = 0;
            statusLabel.Text = "正在查询 " + selected.Count + " 个城市...";
            try
            {
                foreach (var e in selected)
                {
                    cancellation.Token.ThrowIfCancellationRequested();
                    try
                    {
                        e.Report = await api.Forecast(e.City, cancellation.Token);
                        e.Error = "";
                        Log("查询成功：" + e.City.Label + " / " + e.Report.Current.Time);
                    }
                    catch (OperationCanceledException)
                    {
                        throw;
                    }
                    catch (Exception ex)
                    {
                        if (e.Report != null)
                            e.Report.Cached = true;
                        e.Error = ex.Message;
                        Log("查询失败：" + e.City.Label + " / " + ex.Message);
                    }
                    statusLabel.Text = "正在查询 " + (++done) + "/" + selected.Count + "...";
                }
                Store.Save(entries);
                RefreshCityGrid();
                var first = selected.FirstOrDefault(x => x.Report != null);
                if (first != null)
                    ShowReport(first.Report);
                statusLabel.Text = "查询完成：" + done + " 个城市";
                UpdateWorkspaceStats();
            }
            catch (OperationCanceledException)
            {
                statusLabel.Text = "查询已取消";
            }
            finally
            {
                progress.Visible = false;
                SetBusy(false);
            }
        }

        void RefreshCityGrid()
        {
            cityGrid.Rows.Clear();
            compareA.Items.Clear();
            compareB.Items.Clear();
            foreach (var e in entries)
            {
                string state = e.Error.Length > 0 ? "失败：" + e.Error : e.Report == null ? "待查询" : e.Report.Cached ? "历史缓存" : "已更新";
                int row = cityGrid.Rows.Add(e.Checked, e.City.Label, e.City.Region + " / " + Fmt.Coordinates(e.City), e.City.Timezone, state, e.Report == null ? "—" : Fmt.Weather(e.Report.Current), e.Report == null ? "—" : Fmt.Value(e.Report.Current.Get("temperature_2m"), "°C"), e.Report == null ? "—" : e.Report.Current.Time);
                cityGrid.Rows[row].Tag = e;
                compareA.Items.Add(e.City.Label);
                compareB.Items.Add(e.City.Label);
            }
            if (compareA.Items.Count > 0)
                compareA.SelectedIndex = 0;
            if (compareB.Items.Count > 1)
                compareB.SelectedIndex = 1;
            else if (compareB.Items.Count > 0)
                compareB.SelectedIndex = 0;
            RefreshChips();
        }

        void RefreshChips()
        {
            chipPanel.Controls.Clear();
            foreach (var e in entries)
            {
                var chip = new Label
                {
                    Text = (e.Checked ? "● " : "○ ") + e.City.Name,
                    AutoSize = true,
                    Padding = new Padding(10, 6, 10, 6),
                    Margin = new Padding(0, 3, 8, 3),
                    BackColor = e.Report == null ? Color.FromArgb(240, 245, 246) : e.Report.Cached ? Color.FromArgb(255, 245, 220) : Color.FromArgb(224, 244, 238),
                    ForeColor = Ink,
                    Cursor = Cursors.Hand,
                    Tag = e,
                    Font = new Font("Microsoft YaHei UI", 8.5F)
                };
                chip.Click += delegate(object s, EventArgs a)
                {
                    var x = (CityEntry)((Control)s).Tag;
                    x.Checked = !x.Checked;
                    RefreshCityGrid();
                    UpdateWorkspaceStats();
                };
                chipPanel.Controls.Add(chip);
            }
        }

        void ShowReport(Report r)
        {
            if (r == null)
            {
                summaryBox.Text = "尚未查询天气。\r\n\r\n左侧输入城市并检索，选择准确地区添加到工作区，然后点击\"查询选中城市\"。";
                currentGrid.Columns.Clear();
                dailyGrid.Columns.Clear();
                hourlyGrid.Columns.Clear();
                detailsGrid.Columns.Clear();
                return;
            }
            BindDetails(r);
            summaryBox.Text = BuildSummary(r);
            BindCurrent(r);
            BindDaily(r);
            BindHourly(r);
            tabs.SelectedIndex = 0;
        }

        string BuildSummary(Report r)
        {
            var s = new System.Text.StringBuilder();
            s.AppendLine(r.City.Label);
            s.AppendLine(new string('─', 70));
            s.AppendLine("当前：" + Fmt.Weather(r.Current) + "   温度：" + Fmt.Value(r.Current.Get("temperature_2m"), "°C") + "   体感：" + Fmt.Value(r.Current.Get("apparent_temperature"), "°C"));
            s.AppendLine("湿度：" + Fmt.Value(r.Current.Get("relative_humidity_2m"), "%") + "   风：" + Fmt.Wind(r.Current) + "   风速：" + Fmt.Value(r.Current.Get("wind_speed_10m"), "km/h"));
            s.AppendLine("天气更新时间（接口原文）：" + r.Current.Time + "（" + r.Timezone + "）");
            s.AppendLine("数据来源：" + r.Source + "；接口地区：" + r.ApiCity + " " + r.ApiDistrict + "；adcode：" + r.City.Adcode);
            s.AppendLine("查询时间：" + r.RetrievedText + "   数据状态：" + r.Freshness);
            s.AppendLine();
            s.AppendLine("简要提示：" + Fmt.Advice(r));
            s.AppendLine();
            s.AppendLine("说明：UAPI 更新时间按原文展示，不代表本机查询时刻；与官方平台可能有站点/时间差异。预报仅供参考。");
            return s.ToString();
        }

        void BindCurrent(Report r)
        {
            currentGrid.Columns.Clear();
            currentGrid.Rows.Clear();
            currentGrid.Columns.Add("metric", "当前指标");
            currentGrid.Columns.Add("value", "数值");
            currentGrid.Columns.Add("note", "解释");
            foreach (var m in Fields.Current)
                currentGrid.Rows.Add(Fields.Label(m), Fmt.Num(r.Current.Get(m.Key)), m.Key == "weather_code" ? Fmt.Weather(r.Current.Get(m.Key)) : m.Key == "wind_direction_10m" ? Fmt.Direction(r.Current.Get(m.Key)) : "映射指标：" + m.Key);
            foreach (var pair in r.Current.Texts)
                currentGrid.Rows.Add(pair.Key, pair.Value, "UAPI 原文");
        }

        void BindDetails(Report r)
        {
            detailsGrid.Columns.Clear();
            detailsGrid.Columns.Add("group", "模块 / 日期");
            detailsGrid.Columns.Add("name", "接口字段");
            detailsGrid.Columns.Add("value", "实际返回值（不补造）");
            detailsGrid.Columns[2].FillWeight = 240;
            foreach (var row in r.Details ?? new List<DetailRow>())
                detailsGrid.Rows.Add(row.Group, row.Name, row.Value);
        }

        void BindDaily(Report r)
        {
            dailyGrid.Columns.Clear();
            dailyGrid.Rows.Clear();
            dailyGrid.Columns.Add("date", "当地日期");
            dailyGrid.Columns.Add("weather", "天气");
            foreach (var m in Fields.Daily)
                dailyGrid.Columns.Add(m.Key, Fields.Label(m));
            dailyGrid.Columns.Add("sunrise", "日出");
            dailyGrid.Columns.Add("sunset", "日落");
            dailyGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            foreach (var p in r.Daily)
                dailyGrid.Rows.Add(new object[] { p.Time, Fmt.Weather(p) }.Concat(Fields.Daily.Select(m => (object)Fmt.Num(p.Get(m.Key)))).Concat(new object[] { p.Sunrise, p.Sunset }).ToArray());
        }

        void BindHourly(Report r)
        {
            hourlyGrid.Columns.Clear();
            hourlyGrid.Rows.Clear();
            hourlyGrid.Columns.Add("time", "当地时间");
            hourlyGrid.Columns.Add("utc", "UTC 时间");
            hourlyGrid.Columns.Add("weather", "天气");
            foreach (var m in Fields.Hourly)
                hourlyGrid.Columns.Add(m.Key, Fields.Label(m));
            hourlyGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            foreach (var p in r.Hourly)
                hourlyGrid.Rows.Add(new object[] { p.Time, Fmt.UtcPoint(r, p), Fmt.Weather(p) }.Concat(Fields.Hourly.Select(m => (object)Fmt.Num(p.Get(m.Key)))).ToArray());
        }

        void CompareSelected()
        {
            var a = entries.FirstOrDefault(e => e.City.Label == compareA.Text);
            var b = entries.FirstOrDefault(e => e.City.Label == compareB.Text);
            if (a == null || b == null || a.Report == null || b.Report == null)
            {
                compareInfo.Text = "两个城市都必须先完成联网查询；历史缓存会明确标注为非实时。";
                return;
            }
            compareGrid.Columns.Clear();
            compareGrid.Rows.Clear();
            compareGrid.Columns.Add("metric", "指标");
            compareGrid.Columns.Add("a", a.City.Name + "（当地）");
            compareGrid.Columns.Add("b", b.City.Name + "（当地）");
            compareGrid.Columns.Add("diff", "B - A");
            compareGrid.Rows.Add("数据时间", a.Report.Current.Time + " / " + a.Report.Timezone, b.Report.Current.Time + " / " + b.Report.Timezone, "可能不同");
            compareGrid.Rows.Add("天气", Fmt.Weather(a.Report.Current), Fmt.Weather(b.Report.Current), "—");
            compareGrid.Rows.Add("风向 / 风力", Fmt.Wind(a.Report.Current), Fmt.Wind(b.Report.Current), "不作数值差");
            compareGrid.Rows.Add("空气质量等级", a.Report.Current.Text("aqi_category"), b.Report.Current.Text("aqi_category"), "—");
            foreach (var m in Fields.Current.Where(m => m.Key != "weather_code" && m.Key != "is_day"))
            {
                double? av = a.Report.Current.Get(m.Key), bv = b.Report.Current.Get(m.Key);
                compareGrid.Rows.Add(Fields.Label(m), Fmt.Num(av), Fmt.Num(bv), m.Key == "wind_direction_10m" ? "角度不作算术差" : Fmt.Num(av.HasValue && bv.HasValue ? bv - av : null));
            }
            compareInfo.Text = "A：" + a.Report.Freshness + "，" + a.Report.Current.Time + "（" + a.Report.Timezone + "） | B：" + b.Report.Freshness + "，" + b.Report.Current.Time + "（" + b.Report.Timezone + "）。逐小时对比请看导出 Excel / HTML 报告。";
        }

        List<Report> ExportReports()
        {
            var picked = entries.Where(e => e.Checked && e.Report != null).Select(e => e.Report).ToList();
            return picked.Count > 0 ? picked : entries.Where(e => e.Report != null).Select(e => e.Report).ToList();
        }

        Report[] ExportPair()
        {
            var rs = ExportReports();
            if (rs.Count != 2)
                return new Report[] { null, null };
            return new[] { rs[0], rs[1] };
        }

        void ExportText()
        {
            var rs = ExportReports();
            if (rs.Count == 0)
            {
                MessageBox.Show("没有可导出的天气数据，请先查询。", "提示");
                return;
            }
            using (var d = new SaveFileDialog { Filter = "TXT 文件 (*.txt)|*.txt", FileName = "WeatherTool_天气报告_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".txt" })
                if (d.ShowDialog() == DialogResult.OK)
                {
                    var p = ExportPair();
                    Exporter.SaveText(d.FileName, rs, p[0], p[1]);
                    Log("已导出 TXT：" + d.FileName);
                }
        }

        void ExportExcel()
        {
            var rs = ExportReports();
            if (rs.Count == 0)
            {
                MessageBox.Show("没有可导出的天气数据，请先查询。", "提示");
                return;
            }
            using (var d = new SaveFileDialog { Filter = "Excel 工作簿 (*.xlsx)|*.xlsx", FileName = "WeatherTool_天气报告_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".xlsx" })
                if (d.ShowDialog() == DialogResult.OK)
                {
                    var p = ExportPair();
                    Xlsx.Save(d.FileName, rs, p[0], p[1]);
                    Log("已导出 Excel：" + d.FileName);
                }
        }

        void ExportHtml()
        {
            var rs = ExportReports();
            if (rs.Count == 0)
            {
                MessageBox.Show("没有可输出的天气数据，请先查询。", "提示");
                return;
            }
            using (var d = new SaveFileDialog { Filter = "HTML 报告 (*.html)|*.html", FileName = "WeatherTool_天气报告_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".html" })
                if (d.ShowDialog() == DialogResult.OK)
                {
                    var p = ExportPair();
                    Exporter.SaveHtml(d.FileName, rs, p[0], p[1]);
                    Log("已输出 HTML：" + d.FileName);
                    if (MessageBox.Show("HTML 报告已生成，是否立即打开？", "完成", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(d.FileName) { UseShellExecute = true });
                }
        }

        void ClearWorkspace()
        {
            if (MessageBox.Show("清空工作区并删除本地缓存？", "确认", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            entries.Clear();
            Store.Save(entries);
            RefreshCityGrid();
            ShowReport(null);
            Log("已清空工作区");
            UpdateWorkspaceStats();
        }

        void Log(string text)
        {
            logBox.Items.Insert(0, DateTime.Now.ToString("HH:mm:ss") + "  " + text);
        }

        void SetBusy(bool value)
        {
            busy = value;
            UseWaitCursor = value;
            searchButton.Enabled = addButton.Enabled = queryButton.Enabled = !value;
            clearButton.Enabled = !value;
            cityGrid.Enabled = !value;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // 保存当前布局
            try
            {
                layoutSettings.WindowWidth = Width;
                layoutSettings.WindowHeight = Height;
                layoutSettings.SidebarDistance = sidebarSplit.SplitterDistance;
                layoutSettings.WorkspaceDistance = workspaceSplit.SplitterDistance;
                layoutSettings.ToolbarDistance = toolbarSplit.SplitterDistance;
                layoutSettings.Save();
            }
            catch { }

            cancellation.Cancel();
            api.Dispose();
            base.OnFormClosing(e);
        }
    }
}

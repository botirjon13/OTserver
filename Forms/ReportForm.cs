using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using SantexnikaSRM.Models;
using SantexnikaSRM.Services;
using SantexnikaSRM.Utils;

namespace SantexnikaSRM.Forms
{
    public class ReportForm : Form
    {
        private readonly AppUser _currentUser;
        private readonly ReportService _service = new ReportService();
        private readonly SaleService _saleService = new SaleService();
        private readonly ExpenseService _expenseService = new ExpenseService();
        private readonly DateTimePicker _dtFrom = new DateTimePicker();
        private readonly DateTimePicker _dtTo = new DateTimePicker();
        private readonly Label _lblSales = new Label();
        private readonly Label _lblProfit = new Label();
        private readonly Label _lblExpenses = new Label();
        private readonly Label _lblNetProfit = new Label();
        private readonly Label _lblProfitDetail = new Label();
        private readonly Label _lblExpenseDetail = new Label();
        private readonly Label _lblNetDetail = new Label();
        private readonly Label _lblPeriod = new Label();
        private readonly Label _lblWarning = new Label();
        private ToolStripDropDown? _datePopup;

        private static readonly Color Ink = Color.FromArgb(25, 39, 64);
        private static readonly Color Muted = Color.FromArgb(91, 109, 133);
        private static readonly Color Purple = Color.FromArgb(93, 95, 239);
        private static readonly Color Green = Color.FromArgb(22, 128, 92);

        public ReportForm(AppUser currentUser)
        {
            _currentUser = currentUser;
            AuthorizationService.Require(AuthorizationService.CanViewReports(_currentUser),
                "Hisobot bo'limi faqat admin uchun.");
            InitializeComponent();
            FormFx.EnsureFitsScreen(this);
            Shown += (_, __) => LoadReportToScreen();
            FormClosed += (_, __) => _datePopup?.Dispose();
        }

        private void InitializeComponent()
        {
            Text = "Hisobot";
            Size = new Size(1200, 800);
            MinimumSize = new Size(760, 620);
            BackColor = Color.FromArgb(245, 247, 250);
            Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 9);
            DoubleBuffered = true;

            Panel canvas = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = BackColor };
            Panel content = new Panel { BackColor = BackColor };
            canvas.Controls.Add(content);
            Controls.Add(canvas);

            Label title = NewLabel("Hisobot", 22, FontStyle.Bold, Ink);
            Label subtitle = NewLabel("Moliyaviy tahlil va Excel eksporti", 9, FontStyle.Regular, Muted);
            Panel filter = BuildFilterCard();
            Label resultsTitle = NewLabel("Moliyaviy natijalar", 11, FontStyle.Bold, Ink);
            ConfigureValueLabel(_lblPeriod, 9, Muted);
            _lblPeriod.TextAlign = ContentAlignment.MiddleRight;
            Panel sales = BuildMetricCard("Jami sotuv", _lblSales, Purple);
            Panel profit = BuildMetricCard("Jami foyda", _lblProfit, Green);
            Panel expenses = BuildMetricCard("Jami xarajat", _lblExpenses, Ink);
            Panel net = BuildNetCard();
            Label footer = NewLabel("Barcha summalar O'zbekiston so'mida (UZS) ko'rsatilgan.", 8, FontStyle.Regular, Muted);

            content.Controls.AddRange(new Control[] { title, subtitle, filter, resultsTitle, _lblPeriod, sales, profit, expenses, net, footer });
            void LayoutContent()
            {
                int width = Math.Max(700, canvas.ClientSize.Width - 56);
                content.SetBounds(28, 20, width, 730);
                canvas.AutoScrollMinSize = new Size(content.Right + 28, content.Bottom + 16);
                title.SetBounds(0, 0, width, 38);
                subtitle.SetBounds(0, 42, width, 22);
                filter.SetBounds(0, 86, width, 144);
                resultsTitle.SetBounds(0, 250, width / 2, 26);
                _lblPeriod.SetBounds(width / 2, 250, width - width / 2, 26);
                int gap = 16;
                int metricWidth = (width - 2 * gap) / 3;
                sales.SetBounds(0, 290, metricWidth, 112);
                profit.SetBounds(metricWidth + gap, 290, metricWidth, 112);
                expenses.SetBounds(2 * (metricWidth + gap), 290, width - 2 * (metricWidth + gap), 112);
                net.SetBounds(0, 426, width, 256);
                footer.SetBounds(24, 705, Math.Max(1, width - 48), 22);
            }
            canvas.Resize += (_, __) => LayoutContent();
            LayoutContent();
        }

        private Panel BuildFilterCard()
        {
            Panel card = NewCard();
            Label title = NewLabel("Hisobot davri", 11, FontStyle.Bold, Ink);
            Label icon = NewLabel("\uE823", 15, FontStyle.Regular, Purple);
            icon.Font = UiTheme.IconFont(15);
            Label from = NewLabel("Boshlanish sanasi", 8.5f, FontStyle.Regular, Muted);
            Label to = NewLabel("Tugash sanasi", 8.5f, FontStyle.Regular, Muted);
            Panel divider = new Panel { BackColor = Color.FromArgb(225, 231, 239) };
            ConfigureDate(_dtFrom);
            ConfigureDate(_dtTo);
            Panel fromDate = CreateDateInput(_dtFrom, "Boshlanish sanasi");
            Panel toDate = CreateDateInput(_dtTo, "Tugash sanasi");
            Button load = NewButton("Ko'rish", Purple, Color.White);
            Button export = NewButton("Excel eksport", Color.White, Green);
            load.Click += (_, __) => LoadReportToScreen();
            export.Click += (_, __) => ExportReportToExcel();
            card.Controls.AddRange(new Control[] { icon, title, divider, from, to, fromDate, toDate, load, export });
            void LayoutCard()
            {
                int w = card.ClientSize.Width;
                icon.SetBounds(20, 16, 25, 26);
                title.SetBounds(52, 16, w - 72, 26);
                divider.SetBounds(20, 50, Math.Max(1, w - 40), 1);
                int buttonWidth = w < 850 ? 100 : 132;
                int exportWidth = w < 850 ? 140 : 183;
                int available = Math.Max(200, w - 40 - buttonWidth - exportWidth - 48);
                int fieldWidth = available / 2;
                int second = 20 + fieldWidth + 12;
                from.SetBounds(20, 64, fieldWidth, 20);
                to.SetBounds(second, 64, fieldWidth, 20);
                fromDate.SetBounds(20, 89, fieldWidth, 40);
                toDate.SetBounds(second, 89, fieldWidth, 40);
                load.SetBounds(second + fieldWidth + 24, 89, buttonWidth, 40);
                export.SetBounds(second + fieldWidth + buttonWidth + 36, 89, exportWidth, 40);
            }
            card.Resize += (_, __) => LayoutCard();
            LayoutCard();
            return card;
        }

        private static void ConfigureDate(DateTimePicker picker)
        {
            picker.Format = DateTimePickerFormat.Custom;
            picker.CustomFormat = "dd.MM.yyyy";
            picker.Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 10);
            picker.CalendarMonthBackground = Color.White;
        }

        private Panel CreateDateInput(DateTimePicker picker, string accessibleName)
        {
            Panel wrap = new Panel { BackColor = Color.White, Cursor = Cursors.Hand };
            wrap.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using GraphicsPath path = RoundedRect(new Rectangle(1, 1, Math.Max(1, wrap.Width - 2), Math.Max(1, wrap.Height - 2)), 6);
                using Pen border = new Pen(Color.FromArgb(227, 232, 239));
                e.Graphics.DrawPath(border, path);
            };
            TextBox display = new TextBox
            {
                ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Color.White,
                ForeColor = Ink, Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Bold),
                Cursor = Cursors.Hand, AccessibleName = accessibleName
            };
            Label icon = new Label
            {
                Text = "\uE787", Font = UiTheme.IconFont(14), ForeColor = Muted,
                BackColor = Color.White, TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand
            };
            picker.ValueChanged += (_, __) => display.Text = picker.Value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
            display.Text = picker.Value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
            display.Click += (_, __) => ShowDatePopup(wrap, picker);
            display.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space || e.KeyCode == Keys.Down)
                {
                    ShowDatePopup(wrap, picker);
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };
            icon.Click += (_, __) => ShowDatePopup(wrap, picker);
            wrap.Click += (_, __) => ShowDatePopup(wrap, picker);
            wrap.Controls.Add(display);
            wrap.Controls.Add(icon);
            picker.Visible = false;
            wrap.Controls.Add(picker);
            wrap.Resize += (_, __) =>
            {
                display.SetBounds(14, 11, Math.Max(1, wrap.Width - 55), 22);
                icon.SetBounds(Math.Max(0, wrap.Width - 36), 5, 28, 30);
            };
            return wrap;
        }

        private void ShowDatePopup(Control anchor, DateTimePicker picker)
        {
            _datePopup?.Close();
            _datePopup?.Dispose();
            MonthCalendar calendar = new MonthCalendar { MaxSelectionCount = 1 };
            calendar.SetDate(picker.Value.Date);
            ToolStripControlHost host = new ToolStripControlHost(calendar)
            {
                Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, Size = calendar.Size
            };
            ToolStripDropDown popup = new ToolStripDropDown { Padding = Padding.Empty, Margin = Padding.Empty, AutoClose = true };
            _datePopup = popup;
            popup.Items.Add(host);
            calendar.DateSelected += (_, e) =>
            {
                picker.Value = e.Start.Date;
                popup.Close();
            };
            Point location = anchor.PointToScreen(new Point(0, anchor.Height + 2));
            Rectangle screen = Screen.FromControl(this).WorkingArea;
            location.X = Math.Max(screen.Left, Math.Min(location.X, screen.Right - calendar.Width));
            if (location.Y + calendar.Height > screen.Bottom)
                location.Y = Math.Max(screen.Top, anchor.PointToScreen(Point.Empty).Y - calendar.Height - 2);
            popup.Show(location);
        }

        private static Panel BuildMetricCard(string title, Label value, Color color)
        {
            Panel card = NewCard();
            Label caption = NewLabel(title, 9, FontStyle.Regular, Muted);
            Label hint = NewLabel("Tanlangan davr", 8, FontStyle.Regular, Muted);
            ConfigureValueLabel(value, 20, color);
            card.Controls.AddRange(new Control[] { caption, value, hint });
            card.Resize += (_, __) =>
            {
                int width = Math.Max(1, card.ClientSize.Width - 40);
                caption.SetBounds(20, 16, width, 22);
                value.SetBounds(20, 42, width, 36);
                hint.SetBounds(20, 86, width, 18);
            };
            return card;
        }

        private Panel BuildNetCard()
        {
            Panel card = NewCard();
            Label title = NewLabel("Sof foyda", 11, FontStyle.Bold, Ink);
            ConfigureValueLabel(_lblNetProfit, 25, Ink);
            Label hint = NewLabel("Davr bo'yicha yakuniy natija", 9, FontStyle.Regular, Muted);
            Panel divider = new Panel { BackColor = Color.FromArgb(225, 231, 239) };
            Label detailTitle = NewLabel("Hisoblash tartibi", 10, FontStyle.Bold, Ink);
            Label profitTitle = NewLabel("Jami foyda", 9, FontStyle.Regular, Muted);
            Label expenseTitle = NewLabel("− Jami xarajat", 9, FontStyle.Regular, Muted);
            Label netTitle = NewLabel("Sof foyda", 9, FontStyle.Bold, Ink);
            ConfigureValueLabel(_lblProfitDetail, 9, Green);
            ConfigureValueLabel(_lblExpenseDetail, 9, Ink);
            ConfigureValueLabel(_lblNetDetail, 9, Ink);
            _lblProfitDetail.TextAlign = _lblExpenseDetail.TextAlign = _lblNetDetail.TextAlign = ContentAlignment.MiddleRight;
            Panel line = new Panel { BackColor = Color.FromArgb(225, 231, 239) };
            Panel warning = NewRoundedPanel(Color.FromArgb(242, 245, 249), 6);
            _lblWarning.Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 8.5f);
            _lblWarning.ForeColor = Muted;
            _lblWarning.TextAlign = ContentAlignment.MiddleLeft;
            warning.Controls.Add(_lblWarning);
            card.Controls.AddRange(new Control[] { title, _lblNetProfit, hint, divider, detailTitle, profitTitle,
                expenseTitle, netTitle, _lblProfitDetail, _lblExpenseDetail, _lblNetDetail, line, warning });
            card.Resize += (_, __) =>
            {
                int w = card.ClientSize.Width;
                int leftWidth = Math.Max(220, w / 3);
                int detailLeft = leftWidth + 26;
                int detailWidth = Math.Max(1, w - detailLeft - 24);
                title.SetBounds(24, 22, leftWidth - 40, 24);
                _lblNetProfit.SetBounds(24, 58, leftWidth - 40, 45);
                hint.SetBounds(24, 112, leftWidth - 40, 24);
                divider.SetBounds(leftWidth, 24, 2, 138);
                detailTitle.SetBounds(detailLeft, 22, detailWidth, 24);
                profitTitle.SetBounds(detailLeft, 56, detailWidth / 2, 24);
                expenseTitle.SetBounds(detailLeft, 90, detailWidth / 2, 24);
                netTitle.SetBounds(detailLeft, 138, detailWidth / 2, 24);
                _lblProfitDetail.SetBounds(detailLeft + detailWidth / 2, 56, detailWidth - detailWidth / 2, 24);
                _lblExpenseDetail.SetBounds(detailLeft + detailWidth / 2, 90, detailWidth - detailWidth / 2, 24);
                _lblNetDetail.SetBounds(detailLeft + detailWidth / 2, 138, detailWidth - detailWidth / 2, 24);
                line.SetBounds(detailLeft, 124, detailWidth, 1);
                warning.SetBounds(20, 194, Math.Max(1, w - 40), 42);
                _lblWarning.SetBounds(16, 0, Math.Max(1, warning.Width - 32), 42);
            };
            return card;
        }

        private void LoadReportToScreen()
        {
            try
            {
                var result = _service.GetMonthlyReport(_dtFrom.Value.Date, _dtTo.Value.Date, _currentUser);
                RenderResult(result.totalSales, result.totalProfit, result.totalExpenses, result.netProfit);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Hisobot yuklashda xato: {ex.Message}", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RenderResult(double totalSales, double totalProfit, double totalExpenses, double netProfit)
        {
            _lblSales.Text = $"{totalSales:N0} so'm";
            _lblProfit.Text = _lblProfitDetail.Text = $"{totalProfit:N0} so'm";
            _lblExpenses.Text = _lblExpenseDetail.Text = $"{totalExpenses:N0} so'm";
            _lblNetProfit.Text = _lblNetDetail.Text = $"{netProfit:N0} so'm";
            Color netColor = netProfit < 0 ? Color.FromArgb(202, 44, 58) : Ink;
            _lblNetProfit.ForeColor = _lblNetDetail.ForeColor = netColor;
            _lblWarning.Text = netProfit < 0
                ? $"Tanlangan davrda zarar: {Math.Abs(netProfit):N0} so'm."
                : $"Tanlangan davrda sof foyda {netProfit:N0} so'm.";
            _lblPeriod.Text = $"{_dtFrom.Value:dd.MM.yyyy} — {_dtTo.Value:dd.MM.yyyy}";
        }

        private void ExportReportToExcel()
        {
            try
            {
                DateTime startDate = _dtFrom.Value.Date;
                DateTime endDate = _dtTo.Value.Date.AddDays(1).AddSeconds(-1);
                var result = _service.GetMonthlyReport(startDate, _dtTo.Value.Date, _currentUser);
                double usdRate = _saleService.GetCurrentRate();
                var sales = _saleService.GetSaleReportRows(startDate, endDate, usdRate, _currentUser);
                var expenses = _expenseService.GetByDateRange(startDate, endDate, _currentUser);
                using SaveFileDialog dialog = new SaveFileDialog
                {
                    Filter = "Excel Workbook (*.xlsx)|*.xlsx",
                    FileName = $"hisobot_{startDate:yyyyMMdd}_{_dtTo.Value.Date:yyyyMMdd}.xlsx"
                };
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                ExcelExportHelper.ExportReport(sales, expenses, usdRate, dialog.FileName,
                    result.totalSales, result.totalProfit, result.totalExpenses, result.netProfit);
                MessageBox.Show("Hisobot Excel fayliga eksport qilindi.", "Tayyor", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Eksport xatosi: {ex.Message}", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Label NewLabel(string text, float size, FontStyle style, Color color)
        {
            return new Label { Text = text, AutoSize = false, Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), size, style),
                ForeColor = color, BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft };
        }

        private static void ConfigureValueLabel(Label label, float size, Color color)
        {
            label.AutoSize = false;
            label.Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), size, FontStyle.Bold);
            label.ForeColor = color;
            label.BackColor = Color.Transparent;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.AutoEllipsis = true;
        }

        private static Panel NewCard()
        {
            Panel card = NewRoundedPanel(Color.White, 8);
            card.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using GraphicsPath path = RoundedRect(new Rectangle(0, 0, Math.Max(1, card.Width - 1), Math.Max(1, card.Height - 1)), 8);
                using Pen border = new Pen(Color.FromArgb(227, 232, 239));
                e.Graphics.DrawPath(border, path);
            };
            return card;
        }

        private static Panel NewRoundedPanel(Color background, int radius)
        {
            Panel card = new Panel { BackColor = background };
            card.Resize += (_, __) =>
            {
                if (card.Width <= 0 || card.Height <= 0) return;
                using GraphicsPath path = RoundedRect(new Rectangle(0, 0, card.Width, card.Height), radius);
                Region? old = card.Region;
                card.Region = new Region(path);
                old?.Dispose();
            };
            return card;
        }

        private static Button NewButton(string text, Color background, Color foreground)
        {
            Button button = new Button
            {
                Text = text, BackColor = background, ForeColor = foreground, FlatStyle = FlatStyle.Flat,
                Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Bold), Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 0;
            if (background == Color.White)
            {
                button.FlatAppearance.BorderSize = 1;
                button.FlatAppearance.BorderColor = Color.FromArgb(227, 232, 239);
            }
            button.Resize += (_, __) =>
            {
                if (button.Width <= 0 || button.Height <= 0) return;
                using GraphicsPath path = RoundedRect(new Rectangle(0, 0, button.Width, button.Height), 7);
                Region? old = button.Region;
                button.Region = new Region(path);
                old?.Dispose();
            };
            return button;
        }

        private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
            path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
            path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}

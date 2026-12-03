using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using SantexnikaSRM.Models;
using SantexnikaSRM.Services;
using SantexnikaSRM.Utils;

namespace SantexnikaSRM.Forms
{
    public class DebtorsForm : Form
    {
        private readonly AppUser _currentUser;
        private readonly DebtService _debtService = new DebtService();
        private readonly string? _initialStatusFilter;

        private readonly Panel _container = new Panel();
        private readonly Panel _cardOutstanding = new Panel();
        private readonly Panel _cardOverdue = new Panel();
        private readonly Panel _cardStatus = new Panel();
        private readonly Label _lblOutstanding = new Label();
        private readonly Label _lblOverdue = new Label();
        private readonly Label _lblStatusSummary = new Label();
        private readonly Label _lblOverdueCount = new Label();
        private readonly Label _lblRows = new Label();

        private readonly Panel _searchWrap = new Panel();
        private readonly Panel _statusWrap = new Panel();
        private readonly Panel _statusArrowMask = new Panel();
        private readonly TextBox _txtSearch = new TextBox();
        private readonly ComboBox _cmbStatus = new ComboBox();
        private readonly Button _btnRefresh = new Button();
        private readonly Button _btnAddPayment = new Button();
        private readonly Button _btnClose = new Button();

        private readonly Panel _gridWrap = new Panel();
        private readonly DataGridView _grid = new DataGridView();
        private readonly BindingSource _gridSource = new BindingSource();
        private readonly Panel _titleBadge = new Panel();
        private readonly Label _lblTitleIcon = new Label();
        private readonly Label _lblSearchIcon = new Label();
        private static readonly Color InputBorderColor = Color.FromArgb(227, 232, 239);

        private List<Debt> _debts = new List<Debt>();

        public DebtorsForm(AppUser currentUser, string? initialStatusFilter = null)
        {
            _currentUser = currentUser;
            _initialStatusFilter = initialStatusFilter;
            AuthorizationService.Require(
                AuthorizationService.CanManageDebts(_currentUser),
                "Qarzdorlar bo'limiga ruxsat yo'q.");

            InitializeComponent();
            SantexnikaSRM.Utils.FormFx.EnsureFitsScreen(this);
            bool initialApplied = TryApplyInitialStatusFilter();
            if (!initialApplied)
            {
                ReloadData();
            }
        }

        private void InitializeComponent()
        {
            Text = "Qarzdorlar ro'yxati";
            ClientSize = new Size(1280, 800);
            MinimumSize = new Size(980, 640);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.None;
            BackColor = Color.FromArgb(245, 247, 250);
            Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 10, FontStyle.Regular);
            DoubleBuffered = true;

            Panel titleBar = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = Color.FromArgb(235, 239, 245) };
            Label breadcrumb = new Label
            {
                Text = "Qarzdorlar ro'yxati",
                Left = 16,
                Top = 0,
                Width = 500,
                Height = 32,
                ForeColor = Color.FromArgb(75, 91, 113),
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 9, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleLeft
            };
            Button closeTitle = new Button
            {
                Text = "×",
                Dock = DockStyle.Right,
                Width = 42,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.FromArgb(75, 91, 113),
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 15),
                DialogResult = DialogResult.Cancel
            };
            closeTitle.FlatAppearance.BorderSize = 0;
            closeTitle.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 226, 226);
            closeTitle.Click += (s, e) => Close();
            titleBar.Controls.Add(breadcrumb);
            titleBar.Controls.Add(closeTitle);
            Controls.Add(titleBar);
            Controls.Add(_container);

            _titleBadge.BackColor = SantexnikaSRM.Utils.UiTheme.Primary;
            _titleBadge.Size = new Size(52, 52);
            Image? debtorsHeaderIcon = BrandingAssets.TryLoadAssetImage("tile-customers-stat-debtors.png");
            if (debtorsHeaderIcon != null)
            {
                _titleBadge.BackColor = Color.Transparent;
                _titleBadge.Controls.Add(new PictureBox
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.Transparent,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Image = debtorsHeaderIcon
                });
            }
            else
            {
                _lblTitleIcon.Text = "\uEA18";
                _lblTitleIcon.Dock = DockStyle.Fill;
                _lblTitleIcon.TextAlign = ContentAlignment.MiddleCenter;
                _lblTitleIcon.ForeColor = Color.White;
                _lblTitleIcon.Font = new Font("Segoe MDL2 Assets", 22, FontStyle.Regular);
                _titleBadge.Controls.Add(_lblTitleIcon);
            }

            Label lblTitle = new Label
            {
                Text = "Qarzdorlar ro'yxati",
                AutoSize = true,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 24, FontStyle.Bold),
                ForeColor = SantexnikaSRM.Utils.UiTheme.Text
            };
            Label lblSub = new Label
            {
                Text = "Barcha qarzlar va to'lovlar ma'lumoti",
                AutoSize = true,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 12, FontStyle.Regular),
                ForeColor = SantexnikaSRM.Utils.UiTheme.Muted
            };

            InitSummaryCard(_cardOutstanding, "Jami qoldiq", _lblOutstanding, "money", Color.FromArgb(176, 52, 60), Color.FromArgb(160, 44, 52), "tile-debtors-stat-total.png");
            InitSummaryCard(_cardOverdue, "Muddati o'tgan", _lblOverdue, "overdue", Color.FromArgb(184, 110, 20), Color.FromArgb(168, 98, 16), "tile-debtors-stat-overdue.png");
            InitSummaryCard(_cardStatus, "Holat", _lblStatusSummary, "status", Color.FromArgb(0, 104, 145), Color.FromArgb(0, 92, 130), "tile-debtors-stat-status.png");
            _lblOverdueCount.SetBounds(20, 76, 300, 18);
            _lblOverdueCount.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8);
            _lblOverdueCount.ForeColor = Color.FromArgb(101, 116, 138);
            _lblOverdueCount.BackColor = Color.Transparent;
            _cardStatus.Controls.Add(_lblOverdueCount);
            _lblOverdueCount.BringToFront();

            _searchWrap.BackColor = Color.White;
            _searchWrap.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(2, 2, Math.Max(1, _searchWrap.Width - 5), Math.Max(1, _searchWrap.Height - 5));
                using Pen border = new Pen(InputBorderColor, 1.5f) { LineJoin = LineJoin.Round };
                using GraphicsPath path = RoundedRect(bounds, 8);
                e.Graphics.DrawPath(border, path);
            };

            _txtSearch.BorderStyle = BorderStyle.None;
            _txtSearch.BackColor = Color.White;
            _txtSearch.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 10, FontStyle.Regular);
            _txtSearch.PlaceholderText = "Mijoz ismi yoki telefon raqami...";
            _txtSearch.TextChanged += (s, e) => ReloadGrid();
            _lblSearchIcon.Text = "\uE721";
            _lblSearchIcon.AutoSize = false;
            _lblSearchIcon.Width = 28;
            _lblSearchIcon.Height = 28;
            _lblSearchIcon.Left = 10;
            _lblSearchIcon.Top = 10;
            _lblSearchIcon.TextAlign = ContentAlignment.MiddleCenter;
            _lblSearchIcon.Font = new Font("Segoe MDL2 Assets", 16, FontStyle.Regular);
            _lblSearchIcon.ForeColor = Color.FromArgb(140, 156, 182);
            _searchWrap.Controls.Add(_lblSearchIcon);
            _searchWrap.Controls.Add(_txtSearch);

            _cmbStatus.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbStatus.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 10, FontStyle.Regular);
            _cmbStatus.FlatStyle = FlatStyle.Flat;
            _cmbStatus.BackColor = Color.White;
            _cmbStatus.Items.AddRange(new object[] { "All", "Open", "Overdue", "Closed" });
            _cmbStatus.FormattingEnabled = true;
            _cmbStatus.Format += (s, e) =>
            {
                e.Value = e.ListItem?.ToString() switch
                {
                    "All" => "Hammasi",
                    "Open" => "Ochiq",
                    "Overdue" => "Muddati o'tgan",
                    "Closed" => "Yopilgan",
                    _ => e.ListItem
                };
            };
            _cmbStatus.SelectedIndex = 0;
            _cmbStatus.SelectedIndexChanged += (s, e) => ReloadData();
            _statusWrap.BackColor = Color.White;
            _statusWrap.Padding = new Padding(12, 8, 12, 8);
            _statusWrap.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(2, 2, Math.Max(1, _statusWrap.Width - 5), Math.Max(1, _statusWrap.Height - 5));
                using Pen border = new Pen(InputBorderColor, 1.5f) { LineJoin = LineJoin.Round };
                using GraphicsPath path = RoundedRect(bounds, 8);
                e.Graphics.DrawPath(border, path);
            };
            _cmbStatus.Dock = DockStyle.Fill;
            _statusWrap.Controls.Add(_cmbStatus);
            _statusWrap.Click += (s, e) => _cmbStatus.DroppedDown = true;

            StyleActionButton(_btnRefresh, "Yangilash", "\uE72C", Color.FromArgb(0, 112, 156), Color.FromArgb(0, 98, 140));
            _btnRefresh.Click += (s, e) => ReloadData();
            StyleActionButton(_btnAddPayment, "To'lov qo'shish", "\uECC8", Color.FromArgb(22, 128, 92), Color.FromArgb(18, 116, 83));
            _btnAddPayment.Click += AddPayment_Click;
            StyleActionButton(_btnClose, "Yopish", "\uE711", Color.FromArgb(71, 85, 105), Color.FromArgb(62, 75, 94));
            _btnClose.Click += (s, e) => Close();

            _gridWrap.BackColor = Color.White;
            _gridWrap.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using SolidBrush fill = new SolidBrush(Color.White);
                using Pen border = new Pen(SantexnikaSRM.Utils.UiTheme.Border);
                using GraphicsPath path = RoundedRect(new Rectangle(0, 0, _gridWrap.Width - 1, _gridWrap.Height - 1), 8);
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(border, path);
            };

            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.RowHeadersVisible = false;
            _grid.MultiSelect = false;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.AutoGenerateColumns = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.BackgroundColor = Color.White;
            _grid.BorderStyle = BorderStyle.None;
            _grid.EnableHeadersVisualStyles = false;
            _grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            _grid.RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            _grid.GridColor = Color.FromArgb(226, 233, 243);
            _grid.ColumnHeadersHeight = 44;
            _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(238, 242, 247);
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(101, 116, 138);
            _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(238, 242, 247);
            _grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.FromArgb(101, 116, 138);
            _grid.ColumnHeadersDefaultCellStyle.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 10, FontStyle.Bold);
            _grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 2, 8, 2);
            _grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            _grid.DefaultCellStyle.BackColor = Color.White;
            _grid.DefaultCellStyle.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 10, FontStyle.Regular);
            _grid.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            _grid.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
            _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(240, 241, 253);
            _grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(25, 39, 64);
            _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.White;
            _grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = Color.FromArgb(240, 241, 253);
            _grid.RowTemplate.Height = 56;
            _grid.CellDoubleClick += (s, e) => AddPayment_Click(s, EventArgs.Empty);
            _grid.CellFormatting += Grid_CellFormatting;
            _grid.CellPainting += Grid_CellPainting;

            SetGridDoubleBuffered(_grid);
            BuildGridColumns();
            _grid.DataSource = _gridSource;
            _gridWrap.Controls.Add(_grid);

            _lblRows.AutoSize = false;
            _lblRows.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 10, FontStyle.Regular);
            _lblRows.ForeColor = Color.FromArgb(71, 92, 128);
            _lblRows.TextAlign = ContentAlignment.MiddleLeft;
            Label currencyLabel = new Label
            {
                Text = "Summalar UZSda", TextAlign = ContentAlignment.MiddleRight,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9),
                ForeColor = Color.FromArgb(101, 116, 138)
            };

            _container.Controls.Add(_titleBadge);
            _container.Controls.Add(lblTitle);
            _container.Controls.Add(lblSub);
            _container.Controls.Add(_cardOutstanding);
            _container.Controls.Add(_cardOverdue);
            _container.Controls.Add(_cardStatus);
            _container.Controls.Add(_searchWrap);
            _container.Controls.Add(_statusWrap);
            _container.Controls.Add(_btnRefresh);
            _container.Controls.Add(_btnAddPayment);
            _container.Controls.Add(_btnClose);
            _container.Controls.Add(_gridWrap);
            _container.Controls.Add(_lblRows);
            _container.Controls.Add(currencyLabel);

            void ApplyLayout()
            {
                int containerWidth = Math.Max(700, ClientSize.Width - 56);
                int containerHeight = Math.Max(560, ClientSize.Height - 32);
                _container.SetBounds(28, 32, containerWidth, containerHeight);

                _titleBadge.Visible = false;
                _titleBadge.Region = new Region(RoundedRect(new Rectangle(0, 0, _titleBadge.Width, _titleBadge.Height), 8));
                lblTitle.Location = new Point(0, 20);
                lblSub.Location = new Point(0, 55);

                int gap = 17;
                int cardsTop = 100;
                int cardW = (containerWidth - (gap * 2)) / 3;
                _cardOutstanding.SetBounds(0, cardsTop, cardW, 99);
                _cardOverdue.SetBounds(cardW + gap, cardsTop, cardW, 99);
                _cardStatus.SetBounds((cardW + gap) * 2, cardsTop, containerWidth - (cardW + gap) * 2, 99);

                int searchTop = 220;
                int searchWidth = Math.Max(180, containerWidth - 713);
                _searchWrap.SetBounds(0, searchTop, searchWidth, 40);
                _txtSearch.SetBounds(42, 9, _searchWrap.Width - 54, 22);
                _statusWrap.SetBounds(searchWidth + 13, searchTop, 163, 40);
                _btnRefresh.SetBounds(_statusWrap.Right + 13, searchTop, 131, 40);
                _btnAddPayment.SetBounds(_btnRefresh.Right + 13, searchTop, 200, 40);
                _btnClose.SetBounds(_btnAddPayment.Right + 12, searchTop, 167, 40);

                int gridTop = 280;
                int gridH = Math.Max(300, Math.Min(417, containerHeight - gridTop - 71));
                _gridWrap.SetBounds(0, gridTop, containerWidth, gridH);
                _lblRows.SetBounds(0, gridTop + gridH + 22, containerWidth - 120, 32);
                currencyLabel.SetBounds(containerWidth - 130, gridTop + gridH + 22, 130, 32);
                _grid.Padding = Padding.Empty;

                _cardOutstanding.Region = new Region(RoundedRect(new Rectangle(0, 0, _cardOutstanding.Width, _cardOutstanding.Height), 8));
                _cardOverdue.Region = new Region(RoundedRect(new Rectangle(0, 0, _cardOverdue.Width, _cardOverdue.Height), 8));
                _cardStatus.Region = new Region(RoundedRect(new Rectangle(0, 0, _cardStatus.Width, _cardStatus.Height), 8));
                _searchWrap.Region = new Region(RoundedRect(new Rectangle(0, 0, _searchWrap.Width, _searchWrap.Height), 8));
                _statusWrap.Region = new Region(RoundedRect(new Rectangle(0, 0, _statusWrap.Width, _statusWrap.Height), 8));
                _gridWrap.Region = new Region(RoundedRect(new Rectangle(0, 0, _gridWrap.Width, _gridWrap.Height), 8));
            }

            Resize += (s, e) => ApplyLayout();
            Shown += (s, e) => ApplyLayout();
            ApplyLayout();
        }

        private static void InitSummaryCard(Panel card, string title, Label valueLabel, string iconKind, Color c1, Color c2, string? iconImageFile = null)
        {
            Label lblTitle = new Label
            {
                Text = title,
                Left = 20,
                Top = 13,
                AutoSize = true,
                ForeColor = Color.FromArgb(101, 116, 138),
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 11, FontStyle.Regular),
                BackColor = Color.Transparent
            };

            valueLabel.Left = 20;
            valueLabel.Top = 42;
            valueLabel.Width = Math.Max(80, card.Width - 40);
            card.Invalidate();
            valueLabel.Height = 46;
            valueLabel.ForeColor = iconKind switch
            {
                "money" => Color.FromArgb(190, 64, 64),
                "overdue" => Color.FromArgb(205, 130, 32),
                _ => Color.FromArgb(93, 95, 239)
            };
            valueLabel.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 18, FontStyle.Bold);
            valueLabel.BackColor = Color.Transparent;
            valueLabel.AutoEllipsis = true;

            card.Controls.Add(lblTitle);
            card.Controls.Add(valueLabel);
            card.Resize += (s, e) =>
            {
                valueLabel.Width = Math.Max(80, card.Width - 40);
            };
            card.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using SolidBrush fill = new SolidBrush(Color.White);
                using Pen border = new Pen(Color.FromArgb(227, 232, 239));
                using GraphicsPath path = RoundedRect(new Rectangle(0, 0, card.Width - 1, card.Height - 1), 8);
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(border, path);
            };
        }

        private static void DrawCardIcon(Graphics g, string kind, Rectangle rect, Color color)
        {
            using Pen pen = new Pen(color, 2.6f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };

            if (string.Equals(kind, "money", StringComparison.OrdinalIgnoreCase))
            {
                TextRenderer.DrawText(
                    g,
                    "$",
                    new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 33, FontStyle.Bold),
                    rect,
                    color,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                return;
            }

            if (string.Equals(kind, "overdue", StringComparison.OrdinalIgnoreCase))
            {
                Point p1 = new Point(rect.X + 8, rect.Y + 30);
                Point p2 = new Point(rect.X + 18, rect.Y + 20);
                Point p3 = new Point(rect.X + 27, rect.Y + 29);
                Point p4 = new Point(rect.X + 37, rect.Y + 18);
                g.DrawLines(pen, new[] { p1, p2, p3, p4 });
                g.DrawLine(pen, rect.X + 31, rect.Y + 18, rect.X + 37, rect.Y + 18);
                g.DrawLine(pen, rect.X + 37, rect.Y + 18, rect.X + 37, rect.Y + 24);
                return;
            }

            // status
            Rectangle ring = new Rectangle(rect.X + 4, rect.Y + 4, rect.Width - 8, rect.Height - 8);
            g.DrawEllipse(pen, ring);
            g.DrawLine(pen, rect.X + rect.Width / 2, rect.Y + 13, rect.X + rect.Width / 2, rect.Bottom - 19);
            using SolidBrush statusBrush = new SolidBrush(color);
            g.FillEllipse(statusBrush, rect.X + rect.Width / 2 - 2, rect.Bottom - 14, 4, 4);
        }

        private static void StyleActionButton(Button button, string text, string iconGlyph, Color c1, Color c2)
        {
            button.Text = text;
            button.Tag = iconGlyph;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.Cursor = Cursors.Hand;
            bool primary = string.Equals(text, "To'lov qo'shish", StringComparison.Ordinal);
            button.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 10, FontStyle.Bold);
            button.ForeColor = primary ? Color.White : Color.FromArgb(57, 72, 94);
            button.FlatAppearance.BorderColor = Color.FromArgb(227, 232, 239);
            button.FlatAppearance.BorderSize = primary ? 0 : 1;
            button.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using GraphicsPath path = RoundedRect(button.ClientRectangle, 8);
                if (primary)
                {
                    using SolidBrush brush = new SolidBrush(Color.FromArgb(93, 95, 239));
                    e.Graphics.FillPath(brush, path);
                }
                else
                {
                    using SolidBrush brush = new SolidBrush(Color.White);
                    using Pen border = new Pen(Color.FromArgb(227, 232, 239));
                    e.Graphics.FillPath(brush, path);
                    e.Graphics.DrawPath(border, path);
                }

                string glyph = button.Tag?.ToString() ?? string.Empty;
                Rectangle iconRect = new Rectangle(14, 0, 20, button.Height);
                TextRenderer.DrawText(
                    e.Graphics,
                    glyph,
                    new Font("Segoe MDL2 Assets", 12, FontStyle.Regular),
                    iconRect,
                    primary ? Color.White : Color.FromArgb(93, 95, 239),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

                Rectangle textRect = new Rectangle(34, 0, button.Width - 38, button.Height);
                TextRenderer.DrawText(
                    e.Graphics,
                    button.Text,
                    button.Font,
                    textRect,
                    primary ? Color.White : Color.FromArgb(57, 72, 94),
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            button.Resize += (s, e) =>
                button.Region = new Region(RoundedRect(new Rectangle(0, 0, button.Width, button.Height), 8));
        }

        private bool TryApplyInitialStatusFilter()
        {
            string requested = _initialStatusFilter?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(requested))
            {
                return false;
            }

            for (int i = 0; i < _cmbStatus.Items.Count; i++)
            {
                if (!string.Equals(_cmbStatus.Items[i]?.ToString(), requested, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (_cmbStatus.SelectedIndex == i)
                {
                    return false;
                }

                _cmbStatus.SelectedIndex = i;
                return true;
            }

            return false;
        }

        private void ReloadData()
        {
            _debts = _debtService.GetDebts(_cmbStatus.SelectedItem?.ToString() ?? "All", string.Empty, _currentUser);
            ReloadGrid();

            DebtSummary summary = _debtService.GetSummary(_currentUser);
            _lblOutstanding.Text = $"{summary.OutstandingUZS:N0} UZS";
            _lblOverdue.Text = $"{summary.OverdueUZS:N0} UZS";
            _lblStatusSummary.Text = $"{summary.OpenDebts + summary.OverdueDebts} ta ochiq";
            _lblOverdueCount.Text = $"{summary.OverdueDebts} ta muddati o'tgan";
        }

        private void ReloadGrid()
        {
            string search = _txtSearch.Text.Trim().ToLowerInvariant();
            List<DebtGridRow> filtered = _debts
                .Where(d =>
                    string.IsNullOrWhiteSpace(search) ||
                    d.CustomerFullName.ToLowerInvariant().Contains(search) ||
                    d.CustomerPhone.ToLowerInvariant().Contains(search))
                .Select(d => new DebtGridRow
                {
                    Id = d.Id,
                    Mijoz = d.CustomerFullName,
                    Telefon = string.IsNullOrWhiteSpace(d.CustomerPhone) ? "-" : d.CustomerPhone,
                    SotuvId = $"#{d.SaleId}",
                    Jami = $"{d.TotalAmountUZS:N0}",
                    Tolangan = $"{d.PaidAmountUZS:N0}",
                    Qoldiq = $"{d.RemainingAmountUZS:N0}",
                    Muddat = d.DueDate.ToString("dd.MM.yyyy"),
                    Holat = string.Equals(d.Status, "Closed", StringComparison.OrdinalIgnoreCase)
                        ? "Yopilgan"
                        : string.Equals(d.Status, "Overdue", StringComparison.OrdinalIgnoreCase)
                            ? "Muddati o'tgan"
                            : "Ochiq"
                })
                .ToList();

            int currentRow = _grid.CurrentCell?.RowIndex ?? -1;
            int firstDisplayedRow = _grid.FirstDisplayedScrollingRowIndex >= 0 ? _grid.FirstDisplayedScrollingRowIndex : 0;

            _grid.SuspendLayout();
            _gridSource.DataSource = filtered;
            _grid.ResumeLayout();

            if (_grid.Rows.Count > 0 && currentRow >= 0)
            {
                int targetRow = Math.Min(currentRow, _grid.Rows.Count - 1);
                _grid.CurrentCell = _grid.Rows[targetRow].Cells["Mijoz"];
            }
            if (_grid.Rows.Count > 0 && firstDisplayedRow >= 0 && firstDisplayedRow < _grid.Rows.Count)
            {
                _grid.FirstDisplayedScrollingRowIndex = firstDisplayedRow;
            }

            _lblRows.Text = $"Jami: {filtered.Count} ta qarz ko'rsatilmoqda";
        }

        private void BuildGridColumns()
        {
            _grid.Columns.Clear();
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Id", DataPropertyName = "Id", Visible = false });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Mijoz", HeaderText = "Mijoz", DataPropertyName = "Mijoz", FillWeight = 20 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Telefon", HeaderText = "Telefon", DataPropertyName = "Telefon", FillWeight = 19 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "SotuvId", HeaderText = "Sotuv ID", DataPropertyName = "SotuvId", FillWeight = 10 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Jami", HeaderText = "Jami", DataPropertyName = "Jami", FillWeight = 12 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Tolangan", HeaderText = "To'langan", DataPropertyName = "Tolangan", FillWeight = 12 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Qoldiq", HeaderText = "Qoldiq", DataPropertyName = "Qoldiq", FillWeight = 13 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Muddat", HeaderText = "Muddat", DataPropertyName = "Muddat", FillWeight = 12 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Holat", HeaderText = "Holat", DataPropertyName = "Holat", FillWeight = 10 });

            foreach (DataGridViewColumn column in _grid.Columns)
            {
                column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleLeft;
                column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            }
            _grid.Columns["Jami"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns["Tolangan"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns["Qoldiq"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns["Jami"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns["Tolangan"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns["Qoldiq"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns["SotuvId"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _grid.Columns["SotuvId"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _grid.Columns["Holat"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _grid.Columns["Holat"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
        }

        private void Grid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Graphics == null ||
                _grid.Columns[e.ColumnIndex].Name != "Holat" || e.FormattedValue is not string status)
            {
                return;
            }

            e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.SelectionBackground | DataGridViewPaintParts.Border);
            int width = Math.Min(e.CellBounds.Width - 12, Math.Max(74, TextRenderer.MeasureText(status, _grid.Font).Width + 16));
            if (width > 0)
            {
                Rectangle badge = new Rectangle(e.CellBounds.X + (e.CellBounds.Width - width) / 2,
                    e.CellBounds.Y + (e.CellBounds.Height - 24) / 2, width, 24);
                GraphicsState state = e.Graphics.Save();
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using GraphicsPath path = RoundedRect(new Rectangle(badge.X, badge.Y, badge.Width - 1, badge.Height - 1), 4);
                using SolidBrush fill = new SolidBrush(Color.White);
                e.Graphics.FillPath(fill, path);
                Color textColor = status == "Yopilgan" ? Color.FromArgb(22, 128, 92) :
                    status == "Muddati o'tgan" ? Color.FromArgb(190, 40, 52) : Color.FromArgb(93, 95, 239);
                TextRenderer.DrawText(e.Graphics, status, _grid.Font, badge, textColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
                e.Graphics.Restore(state);
            }
            e.Handled = true;
        }

        private void Grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
            {
                return;
            }

            DataGridViewCellStyle? style = e.CellStyle;
            if (style == null)
            {
                return;
            }

            string col = _grid.Columns[e.ColumnIndex].Name;
            if (col == "Tolangan")
            {
                style.ForeColor = Color.FromArgb(22, 128, 92);
                style.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 11, FontStyle.Bold);
            }
            else if (col == "Qoldiq")
            {
                style.ForeColor = Color.FromArgb(190, 40, 52);
                style.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 11, FontStyle.Bold);
            }
            else if (col == "Holat" && e.Value is string status)
            {
                if (string.Equals(status, "Yopilgan", StringComparison.OrdinalIgnoreCase))
                {
                    style.ForeColor = Color.FromArgb(22, 128, 92);
                }
                else if (string.Equals(status, "Muddati o'tgan", StringComparison.OrdinalIgnoreCase))
                {
                    style.ForeColor = Color.FromArgb(190, 40, 52);
                }
                else
                {
                    style.ForeColor = Color.FromArgb(0, 104, 145);
                }
                style.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 11, FontStyle.Bold);
            }
            if (col == "Tolangan" || col == "Qoldiq" || col == "Holat")
            {
                style.SelectionForeColor = style.ForeColor;
            }
        }

        private static void SetGridDoubleBuffered(DataGridView grid)
        {
            typeof(DataGridView)
                .GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(grid, true, null);
        }

        private void AddPayment_Click(object? sender, EventArgs e)
        {
            if (_grid.CurrentRow == null)
            {
                MessageBox.Show("Qarz yozuvini tanlang.", "Ogohlantirish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            object? idObj = _grid.CurrentRow.Cells["Id"].Value;
            if (idObj == null || !int.TryParse(idObj.ToString(), out int debtId))
            {
                MessageBox.Show("Qarz identifikatori topilmadi.", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Debt? debt = _debts.FirstOrDefault(x => x.Id == debtId);
            if (debt == null)
            {
                MessageBox.Show("Tanlangan qarz topilmadi.", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (debt.RemainingAmountUZS <= 0)
            {
                MessageBox.Show("Ushbu qarz allaqachon yopilgan.", "Ma'lumot", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var paymentForm = new DebtPaymentForm(debt.RemainingAmountUZS);
            if (paymentForm.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            try
            {
                _debtService.AddPayment(debtId, paymentForm.AmountUZS, paymentForm.PaymentType, paymentForm.CommentText, _currentUser);
                ReloadData();
                MessageBox.Show("To'lov saqlandi.", "Tayyor", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Xato", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private sealed class DebtGridRow
        {
            public int Id { get; set; }
            public string Mijoz { get; set; } = string.Empty;
            public string Telefon { get; set; } = string.Empty;
            public string SotuvId { get; set; } = string.Empty;
            public string Jami { get; set; } = string.Empty;
            public string Tolangan { get; set; } = string.Empty;
            public string Qoldiq { get; set; } = string.Empty;
            public string Muddat { get; set; } = string.Empty;
            public string Holat { get; set; } = string.Empty;
        }
    }
}

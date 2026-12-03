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
    public class CustomersForm : Form
    {
        private readonly AppUser _currentUser;
        private readonly CustomerService _customerService = new CustomerService();
        private readonly Panel _container = new Panel();
        private readonly TextBox _txtSearch = new TextBox();
        private readonly CheckBox _chkOnlyDebtors = new CheckBox();
        private readonly DataGridView _grid = new DataGridView();
        private readonly Label _lblTotalCustomers = new Label();
        private readonly Label _lblDebtorCustomers = new Label();
        private readonly Label _lblOutstanding = new Label();
        private readonly Label _lblCount = new Label();
        private readonly Panel _cardTotal = new Panel();
        private readonly Panel _cardDebtors = new Panel();
        private readonly Panel _cardOutstanding = new Panel();
        private readonly Panel _searchWrap = new Panel();
        private readonly Panel _gridWrap = new Panel();
        private readonly Button _btnDebtors = new Button();
        private readonly Button _btnAdd = new Button();
        private readonly BindingSource _gridSource = new BindingSource();
        private readonly Panel _titleBadge = new Panel();
        private readonly Label _lblTitleIcon = new Label();
        private readonly Label _lblSearchIcon = new Label();
        private static readonly Color InputBorderColor = Color.FromArgb(227, 232, 239);
        private const string EditColumnName = "AmalEdit";
        private const string DeleteColumnName = "AmalDelete";

        public CustomersForm(AppUser currentUser)
        {
            _currentUser = currentUser;
            AuthorizationService.Require(
                AuthorizationService.CanManageDebts(_currentUser),
                "Mijozlar bo'limiga ruxsat yo'q.");

            InitializeComponent();
            SantexnikaSRM.Utils.FormFx.EnsureFitsScreen(this);
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Mijozlar";
            Size = new Size(1368, 816);
            MinimumSize = new Size(980, 640);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = SantexnikaSRM.Utils.UiTheme.Background;
            Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 10, FontStyle.Regular);
            DoubleBuffered = true;

            _container.BackColor = Color.Transparent;
            Controls.Add(_container);

            _titleBadge.BackColor = SantexnikaSRM.Utils.UiTheme.Primary;
            _titleBadge.Size = new Size(52, 52);
            Image? headerIconImage = BrandingAssets.TryLoadAssetImage("tile-customers.png");
            if (headerIconImage != null)
            {
                _titleBadge.BackColor = Color.Transparent;
                _titleBadge.Controls.Add(new PictureBox
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.Transparent,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Image = headerIconImage
                });
            }
            else
            {
                _lblTitleIcon.Text = "\uE716";
                _lblTitleIcon.Dock = DockStyle.Fill;
                _lblTitleIcon.TextAlign = ContentAlignment.MiddleCenter;
                _lblTitleIcon.ForeColor = Color.White;
                _lblTitleIcon.Font = new Font("Segoe MDL2 Assets", 22, FontStyle.Regular);
                _titleBadge.Controls.Add(_lblTitleIcon);
            }

            Label lblTitle = new Label
            {
                Text = "Mijozlar",
                AutoSize = true,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 24, FontStyle.Bold),
                ForeColor = SantexnikaSRM.Utils.UiTheme.Text
            };
            Label lblSubtitle = new Label
            {
                Text = "Barcha mijozlar ro'yxati va ma'lumotlari",
                AutoSize = true,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 11, FontStyle.Regular),
                ForeColor = SantexnikaSRM.Utils.UiTheme.Muted
            };

            InitSummaryCard(_cardTotal, "Jami mijozlar", _lblTotalCustomers, "users", Color.FromArgb(0, 104, 145), Color.FromArgb(0, 92, 130), "tile-customers-stat-total.png");
            InitSummaryCard(_cardDebtors, "Qarzdorlar", _lblDebtorCustomers, "warning", Color.FromArgb(176, 52, 60), Color.FromArgb(160, 44, 52), "tile-customers-stat-debtors.png");
            InitSummaryCard(_cardOutstanding, "Umumiy qoldiq", _lblOutstanding, "money", Color.FromArgb(22, 128, 92), Color.FromArgb(18, 116, 83), "tile-customers-stat-balance.png");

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
            _txtSearch.PlaceholderText = "Mijoz ismi yoki telefon raqamini kiriting...";
            _txtSearch.TextChanged += (s, e) => LoadGrid();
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

            _chkOnlyDebtors.Text = "Faqat qarzdorlar";
            _chkOnlyDebtors.AutoSize = true;
            _chkOnlyDebtors.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Regular);
            _chkOnlyDebtors.CheckedChanged += (s, e) => LoadGrid();

            StyleActionButton(_btnDebtors, "Qarzdorlar oynasi", "\uEA18", Color.FromArgb(71, 85, 105), Color.FromArgb(62, 75, 94));
            _btnDebtors.Click += (s, e) =>
            {
                using var debtorsForm = new DebtorsForm(_currentUser);
                debtorsForm.ShowDialog(this);
                LoadData();
            };

            StyleActionButton(_btnAdd, "Qo'shish", "\uECC8", Color.FromArgb(0, 112, 156), Color.FromArgb(0, 98, 140));
            _btnAdd.Click += AddCustomer_Click;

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
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.MultiSelect = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.BorderStyle = BorderStyle.None;
            _grid.BackgroundColor = Color.White;
            _grid.EnableHeadersVisualStyles = false;
            _grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            _grid.RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            _grid.GridColor = Color.FromArgb(226, 233, 243);
            _grid.ColumnHeadersHeight = 44;
            _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(238, 242, 247);
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(101, 116, 138);
            _grid.ColumnHeadersDefaultCellStyle.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 10, FontStyle.Bold);
            _grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(238, 242, 247);
            _grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.FromArgb(101, 116, 138);
            _grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 2, 8, 2);
            _grid.DefaultCellStyle.BackColor = Color.White;
            _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(240, 241, 253);
            _grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(34, 44, 68);
            _grid.DefaultCellStyle.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 10, FontStyle.Regular);
            _grid.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            _grid.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
            _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.White;
            _grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = Color.FromArgb(240, 241, 253);
            _grid.RowTemplate.Height = 56;
            _grid.AutoGenerateColumns = false;
            _grid.CellContentClick += Grid_CellContentClick;
            _grid.CellPainting += Grid_CellPainting;
            _grid.CellFormatting += Grid_CellFormatting;
            SetGridDoubleBuffered(_grid);
            BuildGridColumns();
            _grid.DataSource = _gridSource;
            _gridWrap.Controls.Add(_grid);

            _lblCount.AutoSize = false;
            _lblCount.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 10, FontStyle.Regular);
            _lblCount.ForeColor = Color.FromArgb(71, 92, 128);
            _lblCount.TextAlign = ContentAlignment.MiddleLeft;
            _lblCount.Padding = new Padding(18, 0, 0, 0);
            _lblCount.Paint += (s, e) =>
            {
                using Pen line = new Pen(Color.FromArgb(227, 232, 239));
                e.Graphics.DrawLine(line, 0, 0, _lblCount.Width, 0);
            };
            _grid.Dock = DockStyle.None;
            _gridWrap.Controls.Add(_lblCount);

            _container.Controls.Add(_titleBadge);
            _container.Controls.Add(lblTitle);
            _container.Controls.Add(lblSubtitle);
            _container.Controls.Add(_cardTotal);
            _container.Controls.Add(_cardDebtors);
            _container.Controls.Add(_cardOutstanding);
            _container.Controls.Add(_searchWrap);
            _container.Controls.Add(_chkOnlyDebtors);
            _container.Controls.Add(_btnDebtors);
            _container.Controls.Add(_btnAdd);
            _container.Controls.Add(_gridWrap);

            void ApplyLayout()
            {
                int containerWidth = Math.Max(700, ClientSize.Width - 56);
                int containerHeight = Math.Max(560, ClientSize.Height);
                _container.SetBounds(28, 0, containerWidth, containerHeight);

                _titleBadge.Visible = false;
                _titleBadge.Region = new Region(RoundedRect(new Rectangle(0, 0, _titleBadge.Width, _titleBadge.Height), 8));
                lblTitle.Location = new Point(0, 18);
                lblSubtitle.Location = new Point(0, 57);

                const int gap = 17;
                int cardTop = 94;
                int cardW = (containerWidth - gap * 2) / 3;
                _cardTotal.SetBounds(0, cardTop, cardW, 103);
                _cardDebtors.SetBounds(cardW + gap, cardTop, cardW, 103);
                _cardOutstanding.SetBounds((cardW + gap) * 2, cardTop, containerWidth - (cardW + gap) * 2, 103);

                int searchTop = 218;
                int addWidth = 146;
                int debtWidth = 223;
                int checkWidth = 156;
                int searchWidth = containerWidth - addWidth - debtWidth - checkWidth - 57;
                _searchWrap.SetBounds(0, searchTop, searchWidth, 40);
                _txtSearch.SetBounds(42, 9, _searchWrap.Width - 54, 22);

                int checkLeft = searchWidth + 16;
                _chkOnlyDebtors.SetBounds(checkLeft, searchTop + 10, checkWidth, 22);
                _btnDebtors.SetBounds(checkLeft + checkWidth + 14, searchTop, debtWidth, 40);
                _btnAdd.SetBounds(containerWidth - addWidth, searchTop, addWidth, 40);

                int gridTop = 278;
                int gridHeight = Math.Max(200, containerHeight - gridTop - 28);
                _gridWrap.SetBounds(0, gridTop, containerWidth, gridHeight);
                _grid.SetBounds(0, 0, _gridWrap.Width, _gridWrap.Height - 44);
                _lblCount.SetBounds(0, _gridWrap.Height - 44, _gridWrap.Width, 44);
                _grid.Padding = Padding.Empty;

                _cardTotal.Region = new Region(RoundedRect(new Rectangle(0, 0, _cardTotal.Width, _cardTotal.Height), 8));
                _cardDebtors.Region = new Region(RoundedRect(new Rectangle(0, 0, _cardDebtors.Width, _cardDebtors.Height), 8));
                _cardOutstanding.Region = new Region(RoundedRect(new Rectangle(0, 0, _cardOutstanding.Width, _cardOutstanding.Height), 8));
                _searchWrap.Region = new Region(RoundedRect(new Rectangle(0, 0, _searchWrap.Width, _searchWrap.Height), 8));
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
                Top = 14,
                AutoSize = true,
                ForeColor = Color.FromArgb(101, 116, 138),
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 11, FontStyle.Regular),
                BackColor = Color.Transparent
            };

            valueLabel.Left = 20;
            valueLabel.Top = 43;
            valueLabel.Width = Math.Max(80, card.Width - 40);
            valueLabel.Height = 46;
            valueLabel.ForeColor = iconKind switch
            {
                "warning" => Color.FromArgb(190, 64, 64),
                "money" => Color.FromArgb(25, 137, 95),
                _ => Color.FromArgb(93, 95, 239)
            };
            valueLabel.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 21, FontStyle.Bold);
            valueLabel.BackColor = Color.Transparent;
            valueLabel.AutoEllipsis = true;

            card.Controls.Add(lblTitle);
            card.Controls.Add(valueLabel);
            card.Resize += (s, e) =>
            {
                valueLabel.Width = Math.Max(80, card.Width - 40);
                card.Invalidate();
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

            if (string.Equals(kind, "warning", StringComparison.OrdinalIgnoreCase))
            {
                Rectangle ring = new Rectangle(rect.X + 4, rect.Y + 4, rect.Width - 8, rect.Height - 8);
                g.DrawEllipse(pen, ring);
                Rectangle dot = new Rectangle(rect.X + rect.Width / 2 - 2, rect.Bottom - 14, 4, 4);
                using SolidBrush dotBrush = new SolidBrush(color);
                g.FillEllipse(dotBrush, dot);
                g.DrawLine(pen, rect.X + rect.Width / 2, rect.Y + 13, rect.X + rect.Width / 2, rect.Bottom - 19);
                return;
            }

            // users
            g.DrawEllipse(pen, rect.X + 6, rect.Y + 7, 13, 13);
            g.DrawArc(pen, rect.X + 2, rect.Y + 20, 22, 16, 16, 148);
            g.DrawEllipse(pen, rect.X + 23, rect.Y + 10, 11, 11);
            g.DrawArc(pen, rect.X + 19, rect.Y + 21, 18, 14, 14, 146);
        }

        private static void StyleActionButton(Button button, string text, string iconGlyph, Color c1, Color c2)
        {
            button.Text = text;
            button.Tag = iconGlyph;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.Cursor = Cursors.Hand;
            bool primary = text == "Qo'shish";
            button.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Bold);
            button.ForeColor = primary ? Color.White : Color.FromArgb(25, 39, 64);
            button.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using SolidBrush brush = new SolidBrush(primary ? Color.FromArgb(93, 95, 239) : Color.White);
                using GraphicsPath path = RoundedRect(new Rectangle(0, 0, button.Width - 1, button.Height - 1), 6);
                e.Graphics.FillPath(brush, path);
                if (!primary)
                {
                    using Pen border = new Pen(Color.FromArgb(227, 232, 239));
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
                    button.ForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            button.Resize += (s, e) => button.Region = new Region(RoundedRect(new Rectangle(0, 0, button.Width, button.Height), 8));
        }

        private void AddCustomer_Click(object? sender, EventArgs e)
        {
            if (!ShowCustomerEditor(null))
            {
                return;
            }

            LoadData();
        }

        private bool ShowCustomerEditor(int? customerId)
        {
            using Form f = new Form
            {
                Text = customerId.HasValue ? "Mijozni tahrirlash" : "Yangi mijoz",
                ClientSize = new Size(520, 560),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.None,
                BackColor = Color.White,
                ShowInTaskbar = false
            };

            Panel titleBar = new Panel { Dock = DockStyle.Top, Height = 32, BackColor = Color.FromArgb(235, 239, 245) };
            Label breadcrumb = new Label
            {
                Text = customerId.HasValue ? "Mijozni tahrirlash" : "Yangi mijoz",
                Left = 14,
                Top = 0,
                Width = 450,
                Height = 32,
                ForeColor = Color.FromArgb(75, 91, 113),
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 9, FontStyle.Regular),
                TextAlign = ContentAlignment.MiddleLeft
            };
            Button closeButton = new Button
            {
                Text = "×",
                Dock = DockStyle.Right,
                Width = 40,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.FromArgb(75, 91, 113),
                BackColor = Color.Transparent,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 15, FontStyle.Regular),
                DialogResult = DialogResult.Cancel
            };
            closeButton.FlatAppearance.BorderSize = 0;
            closeButton.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 226, 226);
            closeButton.Click += (s, e) => f.Close();
            titleBar.Controls.Add(breadcrumb);
            titleBar.Controls.Add(closeButton);

            Panel formIcon = new Panel
            {
                Left = 28,
                Top = 56,
                Width = 40,
                Height = 40,
                BackColor = Color.FromArgb(240, 241, 253)
            };
            using (GraphicsPath iconPath = RoundedRect(new Rectangle(0, 0, 40, 40), 8))
            {
                formIcon.Region = new Region(iconPath);
            }
            Label iconGlyph = new Label
            {
                Text = "\uE77B",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe MDL2 Assets", 18, FontStyle.Regular),
                ForeColor = Color.FromArgb(93, 95, 239),
                TextAlign = ContentAlignment.MiddleCenter
            };
            formIcon.Controls.Add(iconGlyph);
            Label title = new Label
            {
                Text = customerId.HasValue ? "Mijozni tahrirlash" : "Yangi mijoz",
                Left = 82,
                Top = 56,
                Width = 390,
                Height = 30,
                ForeColor = Color.FromArgb(25, 39, 64),
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 17, FontStyle.Bold)
            };
            Label subtitle = new Label
            {
                Text = "Mijoz ma'lumotlarini kiriting.",
                Left = 82,
                Top = 84,
                Width = 390,
                Height = 22,
                ForeColor = Color.FromArgb(101, 116, 138),
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 10, FontStyle.Regular)
            };
            Label nameLabel = new Label
            {
                Text = "F.I.Sh.",
                Left = 28,
                Top = 132,
                AutoSize = true,
                Height = 20,
                ForeColor = Color.FromArgb(57, 72, 94),
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 10, FontStyle.Bold)
            };
            Label requiredMarker = new Label
            {
                Text = "*",
                AutoSize = true,
                ForeColor = Color.FromArgb(190, 64, 64),
                Font = nameLabel.Font,
                Top = 132
            };
            nameLabel.SizeChanged += (s, e) => requiredMarker.Left = nameLabel.Right + 2;
            Label phoneLabel = new Label
            {
                Text = "Telefon",
                Left = 28,
                Top = 216,
                Width = 300,
                Height = 20,
                ForeColor = Color.FromArgb(57, 72, 94),
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 10, FontStyle.Bold)
            };
            Label noteLabel = new Label
            {
                Text = "Izoh",
                Left = 28,
                Top = 300,
                Width = 300,
                Height = 20,
                ForeColor = Color.FromArgb(57, 72, 94),
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 10, FontStyle.Bold)
            };
            TextBox txtName = new TextBox { BorderStyle = BorderStyle.None, BackColor = Color.White, Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 10), Dock = DockStyle.Fill, PlaceholderText = "To'liq ismni kiriting" };
            TextBox txtPhone = new TextBox { BorderStyle = BorderStyle.None, BackColor = Color.White, Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 10), Dock = DockStyle.Fill, PlaceholderText = "+998 XX XXX XX XX" };
            TextBox txtNote = new TextBox { BorderStyle = BorderStyle.None, BackColor = Color.White, Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 10), Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.None, PlaceholderText = "Qo'shimcha ma'lumot" };

            Panel nameWrap = CreateEditorInput(txtName, 28, 158, 464, 42);
            Panel phoneWrap = CreateEditorInput(txtPhone, 28, 242, 464, 42);
            Panel noteWrap = CreateEditorInput(txtNote, 28, 326, 464, 96);

            if (customerId.HasValue)
            {
                Customer? existing = _customerService.GetById(customerId.Value);
                if (existing != null)
                {
                    txtName.Text = existing.FullName;
                    txtPhone.Text = existing.Phone;
                    txtNote.Text = existing.Note;
                }
            }

            Panel footerLine = new Panel { Left = 0, Top = 474, Width = 520, Height = 1, BackColor = Color.FromArgb(227, 232, 239) };
            Label requiredLabel = new Label
            {
                Text = "* Majburiy maydon", Left = 28, Top = 438, Width = 200, Height = 20,
                ForeColor = Color.FromArgb(101, 116, 138),
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9)
            };
            Button btnCancel = new Button
            {
                Text = "Bekor",
                Left = 228,
                Top = 494,
                Width = 111,
                Height = 40,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(57, 72, 94),
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 10, FontStyle.Regular),
                DialogResult = DialogResult.Cancel
            };
            btnCancel.FlatAppearance.BorderColor = Color.FromArgb(227, 232, 239);
            btnCancel.FlatAppearance.BorderSize = 1;
            btnCancel.FlatAppearance.MouseOverBackColor = Color.FromArgb(245, 247, 250);
            using (GraphicsPath cancelPath = RoundedRect(new Rectangle(0, 0, btnCancel.Width, btnCancel.Height), 6))
            {
                btnCancel.Region = new Region(cancelPath);
            }
            Button btnSave = new Button
            {
                Text = customerId.HasValue ? "Yangilash" : "Saqlash",
                Left = 352,
                Top = 494,
                Width = 140,
                Height = 40,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(93, 95, 239),
                ForeColor = Color.White,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 9, FontStyle.Bold)
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.FlatAppearance.MouseOverBackColor = Color.FromArgb(77, 79, 220);
            using (GraphicsPath savePath = RoundedRect(new Rectangle(0, 0, btnSave.Width, btnSave.Height), 6))
            {
                btnSave.Region = new Region(savePath);
            }
            btnSave.Click += (s, args) =>
            {
                if (string.IsNullOrWhiteSpace(txtName.Text))
                {
                    MessageBox.Show("Mijoz nomini kiriting.", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                try
                {
                    if (customerId.HasValue)
                    {
                        _customerService.UpdateCustomer(customerId.Value, txtName.Text, txtPhone.Text, txtNote.Text);
                    }
                    else
                    {
                        _customerService.FindOrCreate(txtName.Text, txtPhone.Text, txtNote.Text);
                    }

                    f.DialogResult = DialogResult.OK;
                    f.Close();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Xato", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            f.Controls.AddRange(new Control[]
            {
                titleBar, formIcon, title, subtitle, nameLabel, requiredMarker, nameWrap, phoneLabel,
                phoneWrap, noteLabel, noteWrap, requiredLabel, footerLine, btnCancel, btnSave
            });
            Color frameColor = Color.FromArgb(166, 180, 199);
            Panel topFrame = new Panel { BackColor = frameColor, TabStop = false };
            Panel bottomFrame = new Panel { BackColor = frameColor, TabStop = false };
            Panel leftFrame = new Panel { BackColor = frameColor, TabStop = false };
            Panel rightFrame = new Panel { BackColor = frameColor, TabStop = false };
            void LayoutFrame()
            {
                topFrame.SetBounds(0, 0, f.ClientSize.Width, 2);
                bottomFrame.SetBounds(0, f.ClientSize.Height - 2, f.ClientSize.Width, 2);
                leftFrame.SetBounds(0, 0, 2, f.ClientSize.Height);
                rightFrame.SetBounds(f.ClientSize.Width - 2, 0, 2, f.ClientSize.Height);
            }
            f.Controls.AddRange(new Control[] { topFrame, bottomFrame, leftFrame, rightFrame });
            topFrame.BringToFront();
            bottomFrame.BringToFront();
            leftFrame.BringToFront();
            rightFrame.BringToFront();
            f.ClientSizeChanged += (s, e) => LayoutFrame();
            LayoutFrame();
            requiredMarker.Left = nameLabel.Right + 2;
            f.AcceptButton = btnSave;
            f.CancelButton = btnCancel;
            f.Shown += (s, e) => txtName.Focus();

            return f.ShowDialog(this) == DialogResult.OK;
        }

        private static Panel CreateEditorInput(Control input, int left, int top, int width, int height)
        {
            Panel wrap = new Panel
            {
                Left = left,
                Top = top,
                Width = width,
                Height = height,
                BackColor = Color.White,
                Padding = new Padding(12, 10, 12, 8)
            };
            wrap.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using Pen border = new Pen(input.Focused ? Color.FromArgb(93, 95, 239) : Color.FromArgb(227, 232, 239));
                using GraphicsPath path = RoundedRect(new Rectangle(0, 0, wrap.Width - 1, wrap.Height - 1), 6);
                e.Graphics.DrawPath(border, path);
            };
            input.GotFocus += (s, e) => wrap.Invalidate();
            input.LostFocus += (s, e) => wrap.Invalidate();
            wrap.Controls.Add(input);
            input.BringToFront();
            return wrap;
        }

        private void LoadData()
        {
            int totalCustomers = _customerService.GetTotalCustomerCount();
            int debtorCustomers = _customerService.GetDebtorCustomerCount();
            double outstanding = _customerService.GetOverview(string.Empty, true).Sum(x => x.OutstandingUZS);

            _lblTotalCustomers.Text = totalCustomers.ToString("N0");
            _lblDebtorCustomers.Text = debtorCustomers.ToString("N0");
            _lblOutstanding.Text = $"{outstanding:N0} so'm";
            LoadGrid();
        }

        private void LoadGrid()
        {
            var rows = _customerService.GetOverview(_txtSearch.Text, _chkOnlyDebtors.Checked)
                .Select(x => new CustomerGridRow
                {
                    Id = x.Id,
                    Mijoz = x.FullName,
                    Telefon = string.IsNullOrWhiteSpace(x.Phone) ? "-" : x.Phone,
                    SavdoSoni = x.SalesCount.ToString(),
                    QarzlarSoni = x.OpenDebtCount.ToString(),
                    QoldiqUZS = $"{x.OutstandingUZS:N0} so'm",
                    HasOutstanding = x.OutstandingUZS > 0
                })
                .ToList();

            int currentRow = _grid.CurrentCell?.RowIndex ?? -1;
            int firstDisplayedRow = _grid.FirstDisplayedScrollingRowIndex >= 0 ? _grid.FirstDisplayedScrollingRowIndex : 0;

            _grid.SuspendLayout();
            _gridSource.DataSource = rows;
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

            _lblCount.Text = $"Jami: {rows.Count} ta mijoz ko'rsatilmoqda";
        }

        private void BuildGridColumns()
        {
            _grid.Columns.Clear();

            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Id", DataPropertyName = "Id", Visible = false });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Mijoz", HeaderText = "Mijoz", DataPropertyName = "Mijoz", FillWeight = 36, MinimumWidth = 120 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Telefon", HeaderText = "Telefon", DataPropertyName = "Telefon", FillWeight = 21, MinimumWidth = 130 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "SavdoSoni", HeaderText = "Savdo soni", DataPropertyName = "SavdoSoni", FillWeight = 11, MinimumWidth = 105 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "QarzlarSoni", HeaderText = "Qarzlar soni", DataPropertyName = "QarzlarSoni", FillWeight = 12, MinimumWidth = 115 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "QoldiqUZS", HeaderText = "Qoldiq (UZS)", DataPropertyName = "QoldiqUZS", FillWeight = 20, MinimumWidth = 135 });

            var editCol = new DataGridViewButtonColumn
            {
                Name = EditColumnName,
                HeaderText = "Amallar",
                Text = "\uE70F",
                UseColumnTextForButtonValue = true,
                FlatStyle = FlatStyle.Flat,
                Width = 80,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None
            };
            editCol.DefaultCellStyle.ForeColor = Color.FromArgb(0, 112, 156);
            editCol.DefaultCellStyle.SelectionForeColor = Color.FromArgb(0, 92, 130);
            editCol.DefaultCellStyle.Font = new Font("Segoe MDL2 Assets", 13, FontStyle.Regular);
            editCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _grid.Columns.Add(editCol);

            var delCol = new DataGridViewButtonColumn
            {
                Name = DeleteColumnName,
                HeaderText = " ",
                Text = "\uE74D",
                UseColumnTextForButtonValue = true,
                FlatStyle = FlatStyle.Flat,
                Width = 48,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None
            };
            delCol.DefaultCellStyle.ForeColor = Color.FromArgb(201, 35, 64);
            delCol.DefaultCellStyle.SelectionForeColor = Color.FromArgb(167, 22, 48);
            delCol.DefaultCellStyle.Font = new Font("Segoe MDL2 Assets", 13, FontStyle.Regular);
            delCol.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _grid.Columns.Add(delCol);

            foreach (DataGridViewColumn column in _grid.Columns)
            {
                column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleLeft;
                column.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            }
            _grid.Columns["SavdoSoni"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _grid.Columns["QarzlarSoni"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _grid.Columns["QoldiqUZS"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns["SavdoSoni"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _grid.Columns["QarzlarSoni"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _grid.Columns["QoldiqUZS"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.Columns[EditColumnName].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _grid.Columns[EditColumnName].HeaderCell.Style.Padding = Padding.Empty;
            _grid.Columns[DeleteColumnName].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
        }

        private void Grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && _grid.Columns[e.ColumnIndex].Name == "QoldiqUZS"
                && _grid.Rows[e.RowIndex].DataBoundItem is CustomerGridRow row && row.HasOutstanding && e.CellStyle != null)
            {
                e.CellStyle.ForeColor = Color.FromArgb(190, 64, 64);
                e.CellStyle.SelectionForeColor = Color.FromArgb(190, 64, 64);
            }
        }

        private void Grid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || e.Graphics == null) return;
            string name = _grid.Columns[e.ColumnIndex].Name;
            if (name != EditColumnName && name != DeleteColumnName) return;

            e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.SelectionBackground | DataGridViewPaintParts.Border);
            bool edit = name == EditColumnName;
            Rectangle icon = new Rectangle(e.CellBounds.X + (e.CellBounds.Width - 32) / 2, e.CellBounds.Y + (e.CellBounds.Height - 32) / 2, 32, 32);
            GraphicsState state = e.Graphics.Save();
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using GraphicsPath path = RoundedRect(new Rectangle(icon.X, icon.Y, 31, 31), 5);
            using SolidBrush fill = new SolidBrush(edit ? Color.White : Color.FromArgb(255, 241, 240));
            using Pen border = new Pen(Color.FromArgb(227, 232, 239));
            e.Graphics.FillPath(fill, path);
            if (edit) e.Graphics.DrawPath(border, path);
            using Font glyphFont = new Font("Segoe MDL2 Assets", 12);
            TextRenderer.DrawText(e.Graphics, edit ? "\uE70F" : "\uE74D", glyphFont, icon,
                edit ? Color.FromArgb(101, 116, 138) : Color.FromArgb(201, 60, 60),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            e.Graphics.Restore(state);
            e.Handled = true;
        }

        private static void SetGridDoubleBuffered(DataGridView grid)
        {
            typeof(DataGridView)
                .GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(grid, true, null);
        }

        private void Grid_CellContentClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || _grid.Columns[e.ColumnIndex] == null)
            {
                return;
            }

            string columnName = _grid.Columns[e.ColumnIndex].Name;
            if (columnName != EditColumnName && columnName != DeleteColumnName)
            {
                return;
            }

            object? idObj = _grid.Rows[e.RowIndex].Cells["Id"].Value;
            if (idObj == null || !int.TryParse(idObj.ToString(), out int customerId))
            {
                MessageBox.Show("Mijoz identifikatori topilmadi.", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (columnName == EditColumnName)
            {
                if (ShowCustomerEditor(customerId))
                {
                    LoadData();
                }
                return;
            }

            if (MessageBox.Show("Mijozni o'chirishni tasdiqlaysizmi?", "Tasdiq", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            try
            {
                _customerService.DeleteCustomer(customerId);
                LoadData();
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

        private sealed class CustomerGridRow
        {
            public int Id { get; set; }
            public string Mijoz { get; set; } = string.Empty;
            public string Telefon { get; set; } = string.Empty;
            public string SavdoSoni { get; set; } = "0";
            public string QarzlarSoni { get; set; } = "0";
            public string QoldiqUZS { get; set; } = "0 so'm";
            public bool HasOutstanding { get; set; }
        }
    }
}

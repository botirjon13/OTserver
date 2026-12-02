using System;
using System.Collections.Generic;
using System.Configuration;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using SantexnikaSRM.Data;
using SantexnikaSRM.Models;
using SantexnikaSRM.Services;
using SantexnikaSRM.Utils;

namespace SantexnikaSRM.Forms
{
    public class ProductForm : Form
    {
        private readonly ProductService _service = new ProductService();
        private readonly DatabaseHelper _dbHelper = new DatabaseHelper();
        private readonly AppUser _currentUser;
        private readonly bool _canManageProducts;
        private readonly string? _initialQuickFilter;

        private readonly DataGridView _grid = new DataGridView();
        private readonly TextBox _txtSearch = new TextBox();
        private readonly ComboBox _cmbQuickFilter = new ComboBox();
        private readonly Panel _filterWrap = new Panel();
        private readonly Panel _quickFilterArrowMask = new Panel();
        private readonly TextBox _txtName = new TextBox();
        private readonly TextBox _txtPriceUsd = new TextBox();
        private readonly ComboBox _cmbPriceCurrency = new ComboBox();
        private readonly Button _btnCurrencyToggle = new Button();
        private readonly TextBox _txtQty = new TextBox();
        private readonly TextBox _txtPriceUzs = new TextBox();
        private readonly Panel _nameBox = new Panel();
        private readonly Panel _currencyBox = new Panel();
        private readonly Panel _priceUsdBox = new Panel();
        private readonly Panel _qtyBox = new Panel();
        private readonly Panel _priceUzsBox = new Panel();
        private readonly Panel _imageBox = new Panel();
        private readonly Label _lblRate = new Label();
        private readonly Label _lblStatProducts = new Label();
        private readonly Label _lblStatQty = new Label();
        private readonly Label _lblStatValue = new Label();
        private readonly Label _lblFooter = new Label();
        private readonly Label _lblVisibleRange = new Label();
        private readonly Label _lblNewProductTitle = new Label();
        private readonly Label _lblImageSelection = new Label();
        private readonly Label _lblName = new Label();
        private readonly Label _lblCurrency = new Label();
        private readonly Label _lblPriceUsd = new Label();
        private readonly Label _lblQty = new Label();
        private readonly Label _lblPriceUzs = new Label();
        private readonly Panel _rateBadge = new Panel();
        private readonly PictureBox _picNewProductImage = new PictureBox();
        private readonly Button _btnSelectImage = new Button();
        private readonly Button _btnClearImage = new Button();
        private readonly Button _btnAddProduct = new Button();
        private readonly ToolTip _gridActionToolTip = new ToolTip();

        private readonly Panel _cardProducts = new Panel();
        private readonly Panel _cardQty = new Panel();
        private readonly Panel _cardValue = new Panel();
        private readonly List<Panel> _statCards = new List<Panel>();
        private readonly BindingSource _gridSource = new BindingSource();
        private readonly System.Windows.Forms.Timer _revealTimer = new System.Windows.Forms.Timer();
        private int _revealIndex;

        private List<Product> _allProducts = new List<Product>();
        private double _usdRate;
        private bool _priceSyncInProgress;
        private bool _initialQuickFilterApplied;
        private string _pendingNewProductImagePath = string.Empty;
        private const string EditColumnName = "EditAction";
        private const string RemoveColumnName = "RemoveAction";
        private static readonly Color GridSelectionBackColor = Color.FromArgb(223, 229, 255);
        private static Image? _gridProductImagePlaceholder;
        private string _sortColumn = "MahsulotNomi";
        private bool _sortAscending = true;

        public ProductForm(AppUser currentUser, string? initialQuickFilter = null)
        {
            _currentUser = currentUser;
            _initialQuickFilter = initialQuickFilter;
            AuthorizationService.Require(
                AuthorizationService.CanViewProducts(_currentUser),
                "Sizda ombor bo'limini ko'rish huquqi yo'q.");

            _canManageProducts = AuthorizationService.CanManageProducts(_currentUser);
            InitializeComponent();
            SantexnikaSRM.Utils.FormFx.EnsureFitsScreen(this);
            LoadData();
        }

        private void InitializeComponent()
        {
            Text = "Omborxonadagi Tovarlar";
            Size = new Size(900, 640);
            MinimumSize = new Size(900, 620);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = SantexnikaSRM.Utils.UiTheme.Background;
            DoubleBuffered = true;
            Font = UiTheme.BodyFont;

            Panel topArea = new Panel
            {
                Dock = DockStyle.Top,
                Height = 344,
                Padding = new Padding(18, 8, 18, 8),
                BackColor = UiTheme.Background
            };

            Panel header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 58,
                BackColor = UiTheme.Background
            };

            Label lblTitle = new Label
            {
                Text = "Omborxonadagi tovarlar",
                AutoSize = true,
                Left = 0,
                Top = 0,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 20, FontStyle.Bold),
                ForeColor = SantexnikaSRM.Utils.UiTheme.Text
            };

            Label lblSub = new Label
            {
                Text = "Mahsulotlar ro'yxati va inventarizatsiya",
                AutoSize = true,
                Left = 2,
                Top = 36,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9.5f, FontStyle.Regular),
                ForeColor = SantexnikaSRM.Utils.UiTheme.Muted
            };

            _rateBadge.Width = 224;
            _rateBadge.Height = 36;
            _rateBadge.Top = 8;
            _rateBadge.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _rateBadge.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(1, 1, Math.Max(1, _rateBadge.Width - 3), Math.Max(1, _rateBadge.Height - 3));
                using SolidBrush brush = new SolidBrush(UiTheme.Card);
                using Pen border = new Pen(UiTheme.Border, 1f);
                using GraphicsPath path = RoundedRect(bounds, 8);
                using Font rateIconFont = new Font(UiTheme.ResolveFontFamily("Segoe UI Semibold"), 13, FontStyle.Bold);
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(border, path);
                TextRenderer.DrawText(
                    e.Graphics,
                    "$",
                    rateIconFont,
                    new Rectangle(12, 0, 20, _rateBadge.Height),
                    UiTheme.Muted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };

            _lblRate.AutoSize = true;
            _lblRate.Left = 40;
            _lblRate.Top = 9;
            _lblRate.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9.5f, FontStyle.Regular);
            _lblRate.ForeColor = UiTheme.Text;
            _lblRate.BackColor = Color.Transparent;
            _rateBadge.Controls.Add(_lblRate);

            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSub);
            header.Controls.Add(_rateBadge);

            Panel stats = new Panel
            {
                Dock = DockStyle.Top,
                Height = 90,
                Top = 58,
                BackColor = UiTheme.Background
            };

            BuildStatCard(_cardProducts, "Jami tovarlar", _lblStatProducts, Color.FromArgb(93, 95, 239), "products");
            BuildStatCard(_cardQty, "Jami miqdor", _lblStatQty, Color.FromArgb(29, 43, 66), "quantity");
            BuildStatCard(_cardValue, "Umumiy qiymat", _lblStatValue, Color.FromArgb(25, 137, 101), "value");

            _statCards.Add(_cardProducts);
            _statCards.Add(_cardQty);
            _statCards.Add(_cardValue);
            foreach (var card in _statCards)
            {
                stats.Controls.Add(card);
            }

            Panel inputs = new Panel
            {
                Dock = DockStyle.Top,
                Height = 120,
                Padding = new Padding(14, 10, 14, 10),
                BackColor = UiTheme.Card
            };
            inputs.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(0, 0, Math.Max(1, inputs.Width - 1), Math.Max(1, inputs.Height - 1));
                using GraphicsPath path = RoundedRect(bounds, 8);
                using Pen border = new Pen(UiTheme.Border, 1f);
                e.Graphics.DrawPath(border, path);
            };
            inputs.Resize += (_, __) =>
            {
                inputs.Region = new Region(RoundedRect(new Rectangle(0, 0, Math.Max(1, inputs.Width), Math.Max(1, inputs.Height)), 8));
            };

            PrepareInputContainer(_nameBox, _txtName, "Nomini kiriting");
            PrepareInputContainer(_currencyBox, _cmbPriceCurrency);
            PrepareInputContainer(_priceUsdBox, _txtPriceUsd, "0,00");
            PrepareInputContainer(_qtyBox, _txtQty, "0");
            PrepareInputContainer(_priceUzsBox, _txtPriceUzs, "0");
            ConfigureProductFieldLabel(_lblNewProductTitle, "Yangi tovar qo'shish", 13, FontStyle.Bold);
            ConfigureProductFieldLabel(_lblName, "Mahsulot nomi", 9.5f, FontStyle.Regular);
            ConfigureProductFieldLabel(_lblCurrency, "Valyuta", 9.5f, FontStyle.Regular);
            ConfigureProductFieldLabel(_lblPriceUsd, "Narx (USD)", 9.5f, FontStyle.Regular);
            ConfigureProductFieldLabel(_lblQty, "Soni", 9.5f, FontStyle.Regular);
            ConfigureProductFieldLabel(_lblPriceUzs, "Narx (UZS)", 9.5f, FontStyle.Regular);
            _lblNewProductTitle.ForeColor = UiTheme.Text;
            _lblImageSelection.Text = "Rasm tanlanmagan";
            _lblImageSelection.AutoSize = false;
            _lblImageSelection.AutoEllipsis = true;
            _lblImageSelection.TextAlign = ContentAlignment.MiddleLeft;
            _lblImageSelection.Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Regular);
            _lblImageSelection.ForeColor = UiTheme.Muted;
            _lblImageSelection.BackColor = Color.Transparent;
            _imageBox.BackColor = Color.Transparent;

            _cmbPriceCurrency.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbPriceCurrency.FlatStyle = FlatStyle.Flat;
            _cmbPriceCurrency.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 11, FontStyle.Regular);
            _cmbPriceCurrency.BackColor = Color.White;
            _cmbPriceCurrency.ForeColor = UiTheme.Text;
            _cmbPriceCurrency.Items.AddRange(new object[] { "USD", "UZS" });
            _cmbPriceCurrency.SelectedIndex = 0;
            _cmbPriceCurrency.Visible = false;
            _btnCurrencyToggle.FlatStyle = FlatStyle.Flat;
            _btnCurrencyToggle.FlatAppearance.BorderSize = 0;
            _btnCurrencyToggle.FlatAppearance.MouseOverBackColor = Color.White;
            _btnCurrencyToggle.FlatAppearance.MouseDownBackColor = Color.White;
            _btnCurrencyToggle.UseVisualStyleBackColor = false;
            _btnCurrencyToggle.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 10.5f, FontStyle.Bold);
            _btnCurrencyToggle.Cursor = Cursors.Hand;
            _btnCurrencyToggle.Text = string.Empty;
            _btnCurrencyToggle.AccessibleName = "Narx valyutasi";
            _btnCurrencyToggle.Paint += (s, e) =>
            {
                string currency = _cmbPriceCurrency.SelectedItem?.ToString() ?? "USD";
                Rectangle textBounds = new Rectangle(0, 0, Math.Max(1, _btnCurrencyToggle.Width - 16), _btnCurrencyToggle.Height);
                TextRenderer.DrawText(
                    e.Graphics,
                    currency,
                    _btnCurrencyToggle.Font,
                    textBounds,
                    _btnCurrencyToggle.ForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                DrawChevronDown(
                    e.Graphics,
                    new Rectangle(_btnCurrencyToggle.Width - 18, 0, 12, _btnCurrencyToggle.Height),
                    UiTheme.Muted);
            };
            _btnCurrencyToggle.Click += (s, e) =>
            {
                string current = _cmbPriceCurrency.SelectedItem?.ToString() ?? "USD";
                _cmbPriceCurrency.SelectedItem = current == "USD" ? "UZS" : "USD";
            };
            _currencyBox.Controls.Add(_btnCurrencyToggle);

            _picNewProductImage.BackColor = Color.White;
            _picNewProductImage.BorderStyle = BorderStyle.None;
            _picNewProductImage.SizeMode = PictureBoxSizeMode.Zoom;
            _picNewProductImage.SetBounds(0, 0, 32, 32);
            SetNewProductImagePreview(null);

            _btnSelectImage.Text = "Rasm yuklash";
            _btnSelectImage.Width = 132;
            _btnSelectImage.Height = 32;
            _btnSelectImage.Enabled = _canManageProducts;
            _btnSelectImage.FlatStyle = FlatStyle.Flat;
            _btnSelectImage.FlatAppearance.BorderSize = 1;
            _btnSelectImage.FlatAppearance.BorderColor = UiTheme.Border;
            _btnSelectImage.FlatAppearance.MouseOverBackColor = Color.FromArgb(245, 247, 250);
            _btnSelectImage.BackColor = Color.White;
            _btnSelectImage.ForeColor = UiTheme.Text;
            _btnSelectImage.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9.5f, FontStyle.Regular);
            _btnSelectImage.Image = CreateLineIconImage("upload", Color.FromArgb(72, 103, 153), 16);
            _btnSelectImage.ImageAlign = ContentAlignment.MiddleLeft;
            _btnSelectImage.TextImageRelation = TextImageRelation.ImageBeforeText;
            _btnSelectImage.Padding = new Padding(8, 0, 8, 0);
            _btnSelectImage.Click += (_, __) => SelectNewProductImage();

            _btnClearImage.Text = "Olib tashlash";
            _btnClearImage.Width = 140;
            _btnClearImage.Height = 32;
            _btnClearImage.Enabled = _canManageProducts;
            _btnClearImage.FlatStyle = FlatStyle.Flat;
            _btnClearImage.FlatAppearance.BorderSize = 1;
            _btnClearImage.FlatAppearance.BorderColor = UiTheme.Border;
            _btnClearImage.FlatAppearance.BorderColor = Color.FromArgb(246, 214, 214);
            _btnClearImage.FlatAppearance.MouseOverBackColor = Color.FromArgb(255, 242, 242);
            _btnClearImage.BackColor = Color.FromArgb(255, 250, 250);
            _btnClearImage.ForeColor = Color.FromArgb(174, 62, 62);
            _btnClearImage.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9.5f, FontStyle.Regular);
            _btnClearImage.Image = CreateLineIconImage("imageRemove", Color.FromArgb(196, 74, 74), 16);
            _btnClearImage.ImageAlign = ContentAlignment.MiddleLeft;
            _btnClearImage.TextImageRelation = TextImageRelation.ImageBeforeText;
            _btnClearImage.Padding = new Padding(8, 0, 8, 0);
            _btnClearImage.Click += (_, __) =>
            {
                _pendingNewProductImagePath = string.Empty;
                SetNewProductImagePreview(null);
            };

            _imageBox.Controls.Add(_picNewProductImage);
            _imageBox.Controls.Add(_lblImageSelection);
            _imageBox.Controls.Add(_btnSelectImage);
            _imageBox.Controls.Add(_btnClearImage);

            inputs.Controls.Add(_lblNewProductTitle);
            inputs.Controls.Add(_lblName);
            inputs.Controls.Add(_lblCurrency);
            inputs.Controls.Add(_lblPriceUsd);
            inputs.Controls.Add(_lblQty);
            inputs.Controls.Add(_lblPriceUzs);
            inputs.Controls.Add(_nameBox);
            inputs.Controls.Add(_currencyBox);
            inputs.Controls.Add(_priceUsdBox);
            inputs.Controls.Add(_qtyBox);
            inputs.Controls.Add(_priceUzsBox);
            inputs.Controls.Add(_imageBox);
            _btnAddProduct.Text = "Qo'shish";
            _btnAddProduct.Height = 40;
            _btnAddProduct.FlatStyle = FlatStyle.Flat;
            _btnAddProduct.FlatAppearance.BorderSize = 0;
            _btnAddProduct.FlatAppearance.MouseOverBackColor = Color.FromArgb(78, 80, 225);
            _btnAddProduct.FlatAppearance.MouseDownBackColor = Color.FromArgb(69, 71, 209);
            _btnAddProduct.BackColor = Color.FromArgb(93, 95, 239);
            _btnAddProduct.ForeColor = Color.White;
            _btnAddProduct.Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 9.5f, FontStyle.Regular);
            _btnAddProduct.Cursor = Cursors.Hand;
            _btnAddProduct.Image = CreateLineIconImage("add", Color.White, 16);
            _btnAddProduct.ImageAlign = ContentAlignment.MiddleLeft;
            _btnAddProduct.TextImageRelation = TextImageRelation.ImageBeforeText;
            _btnAddProduct.Padding = new Padding(12, 0, 12, 0);
            _btnAddProduct.Resize += (_, __) =>
            {
                _btnAddProduct.Region = new Region(RoundedRect(
                    new Rectangle(0, 0, Math.Max(1, _btnAddProduct.Width), Math.Max(1, _btnAddProduct.Height)),
                    6));
            };
            _btnAddProduct.Enabled = _canManageProducts;
            _btnAddProduct.Click += AddProduct_Click;
            inputs.Controls.Add(_btnAddProduct);

            Panel searchRow = new Panel
            {
                Dock = DockStyle.Top,
                Height = 60,
                Padding = new Padding(0, 8, 0, 0),
                BackColor = UiTheme.Background
            };

            Panel searchWrap = new Panel
            {
                Height = 44,
                BackColor = Color.White
            };
            searchWrap.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(1, 1, Math.Max(1, searchWrap.Width - 3), Math.Max(1, searchWrap.Height - 3));
                using SolidBrush brush = new SolidBrush(Color.White);
                using Pen border = new Pen(UiTheme.Border, 1f);
                using GraphicsPath path = RoundedRect(bounds, 8);
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(border, path);
            };
            searchWrap.Resize += (s, e) =>
            {
                searchWrap.Region = new Region(RoundedRect(new Rectangle(0, 0, Math.Max(1, searchWrap.Width), Math.Max(1, searchWrap.Height)), 8));
            };

            Control searchIcon = new Label
            {
                Text = "\uE721",
                Font = UiTheme.IconFont(16),
                Width = 26,
                Height = 26,
                Left = 12,
                Top = 9,
                ForeColor = UiTheme.Muted,
                BackColor = Color.Transparent
            };

            _txtSearch.BorderStyle = BorderStyle.None;
            _txtSearch.Left = 44;
            _txtSearch.Top = 11;
            _txtSearch.Width = 600;
            _txtSearch.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 10, FontStyle.Regular);
            _txtSearch.PlaceholderText = "Mahsulot nomi bo'yicha qidirish...";
            _txtSearch.BackColor = Color.White;
            _txtSearch.ForeColor = UiTheme.Text;

            Button btnExport = CreateActionButton("Excel eksport", Color.White);
            btnExport.Enabled = _canManageProducts;
            btnExport.ForeColor = UiTheme.Text;
            btnExport.FlatAppearance.BorderSize = 1;
            btnExport.FlatAppearance.BorderColor = UiTheme.Border;
            btnExport.FlatAppearance.MouseOverBackColor = Color.FromArgb(245, 247, 250);
            btnExport.Image = BrandingAssets.TryLoadAssetImage("excel-export-icon.png");
            btnExport.ImageAlign = ContentAlignment.MiddleLeft;
            btnExport.TextImageRelation = TextImageRelation.ImageBeforeText;
            btnExport.Padding = new Padding(12, 0, 12, 0);
            btnExport.Resize += (_, __) =>
            {
                btnExport.Region = new Region(RoundedRect(new Rectangle(0, 0, Math.Max(1, btnExport.Width), Math.Max(1, btnExport.Height)), 6));
            };
            btnExport.Click += Export_Click;

            _filterWrap.Height = 48;
            _filterWrap.BackColor = Color.White;
            _filterWrap.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(1, 1, Math.Max(1, _filterWrap.Width - 3), Math.Max(1, _filterWrap.Height - 3));
                using SolidBrush brush = new SolidBrush(Color.White);
                using Pen border = new Pen(UiTheme.Border, 1f);
                using GraphicsPath path = RoundedRect(bounds, 8);
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(border, path);
            };
            _filterWrap.Resize += (s, e) =>
            {
                _filterWrap.Region = new Region(RoundedRect(new Rectangle(0, 0, Math.Max(1, _filterWrap.Width), Math.Max(1, _filterWrap.Height)), 8));
            };

            _cmbQuickFilter.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbQuickFilter.FlatStyle = FlatStyle.Flat;
            _cmbQuickFilter.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 11, FontStyle.Regular);
            _cmbQuickFilter.BackColor = Color.White;
            _cmbQuickFilter.ForeColor = UiTheme.Text;
            _cmbQuickFilter.DrawMode = DrawMode.OwnerDrawFixed;
            _cmbQuickFilter.ItemHeight = 24;
            _cmbQuickFilter.DrawItem += QuickFilter_DrawItem;
            _cmbQuickFilter.Items.AddRange(new object[]
            {
                "Hammasi",
                "Kam qolgan",
                "Suratsizlar",
                "Narxi yuqori",
                "Narxi past"
            });
            _cmbQuickFilter.SelectedIndex = 0;
            _cmbQuickFilter.SelectedIndexChanged += (s, e) => ApplySearchAndBind();
            _quickFilterArrowMask.BackColor = Color.White;
            _quickFilterArrowMask.Cursor = Cursors.Hand;
            _quickFilterArrowMask.Paint += (s, e) =>
                DrawChevronDown(e.Graphics, _quickFilterArrowMask.ClientRectangle, UiTheme.Muted);
            _quickFilterArrowMask.Click += (s, e) =>
            {
                _cmbQuickFilter.Focus();
                _cmbQuickFilter.DroppedDown = true;
            };
            _filterWrap.Controls.Add(_cmbQuickFilter);
            _filterWrap.Controls.Add(_quickFilterArrowMask);

            searchWrap.Controls.Add(searchIcon);
            searchWrap.Controls.Add(_txtSearch);
            searchRow.Controls.Add(searchWrap);
            searchRow.Controls.Add(_filterWrap);
            searchRow.Controls.Add(btnExport);

            Panel gridCard = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = Padding.Empty,
                BackColor = Color.White
            };

            Panel gridHolder = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(1),
                BackColor = Color.White
            };
            gridHolder.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(1, 1, Math.Max(1, gridHolder.Width - 3), Math.Max(1, gridHolder.Height - 3));
                using GraphicsPath path = RoundedRect(bounds, 8);
                using Pen border = new Pen(SantexnikaSRM.Utils.UiTheme.Border, 1f);
                gridHolder.Region = new Region(path);
                e.Graphics.DrawPath(border, path);
            };

            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.RowHeadersVisible = false;
            _grid.AutoGenerateColumns = false;
            _grid.EnableHeadersVisualStyles = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.BackgroundColor = Color.White;
            _grid.BorderStyle = BorderStyle.None;
            _grid.ScrollBars = ScrollBars.Vertical;
            _grid.GridColor = Color.FromArgb(226, 233, 243);
            _grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            _grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(237, 242, 248);
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(91, 109, 133);
            _grid.ColumnHeadersDefaultCellStyle.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Regular);
            _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(237, 242, 248);
            _grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.FromArgb(91, 109, 133);
            _grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            _grid.ColumnHeadersHeight = 42;
            _grid.DefaultCellStyle.BackColor = Color.White;
            _grid.DefaultCellStyle.ForeColor = Color.FromArgb(29, 43, 66);
            _grid.DefaultCellStyle.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 10, FontStyle.Regular);
            _grid.DefaultCellStyle.SelectionBackColor = GridSelectionBackColor;
            _grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(29, 43, 66);
            _grid.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 253);
            _grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = GridSelectionBackColor;
            _grid.RowTemplate.Height = 44;
            _grid.ColumnHeaderMouseClick += Grid_ColumnHeaderMouseClick;
            _grid.CellContentClick += Grid_CellContentClick;
            _grid.CellPainting += Grid_CellPainting;
            _grid.CellFormatting += Grid_CellFormatting;
            _grid.DataBindingComplete += (_, __) =>
            {
                if (_grid.IsHandleCreated)
                {
                    _grid.BeginInvoke(new Action(UpdateVisibleRange));
                }
            };
            _grid.Scroll += (_, __) => UpdateVisibleRange();
            _grid.Resize += (_, __) => UpdateVisibleRange();
            _grid.CellMouseEnter += Grid_CellMouseEnter;
            _grid.CellMouseLeave += (_, __) => _gridActionToolTip.SetToolTip(_grid, string.Empty);
            _grid.MouseWheel += Grid_MouseWheel;
            ConfigureGridColumns();

            Panel gridFooter = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 44,
                BackColor = Color.White
            };
            gridFooter.Paint += (_, e) =>
            {
                using Pen border = new Pen(UiTheme.Border, 1f);
                e.Graphics.DrawLine(border, 0, 0, gridFooter.Width, 0);
            };

            _lblFooter.Dock = DockStyle.Left;
            _lblFooter.Width = 380;
            _lblFooter.Height = 44;
            _lblFooter.TextAlign = ContentAlignment.MiddleLeft;
            _lblFooter.Padding = new Padding(16, 0, 0, 0);
            _lblFooter.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Regular);
            _lblFooter.ForeColor = UiTheme.Muted;
            _lblFooter.BackColor = Color.White;

            _lblVisibleRange.Dock = DockStyle.Right;
            _lblVisibleRange.Width = 240;
            _lblVisibleRange.Height = 44;
            _lblVisibleRange.TextAlign = ContentAlignment.MiddleRight;
            _lblVisibleRange.Padding = new Padding(0, 0, 16, 0);
            _lblVisibleRange.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Regular);
            _lblVisibleRange.ForeColor = UiTheme.Muted;
            _lblVisibleRange.BackColor = Color.White;

            gridFooter.Controls.Add(_lblVisibleRange);
            gridFooter.Controls.Add(_lblFooter);
            gridHolder.Controls.Add(_grid);
            gridCard.Controls.Add(gridHolder);
            gridCard.Controls.Add(gridFooter);

            topArea.Controls.Add(searchRow);
            topArea.Controls.Add(inputs);
            topArea.Controls.Add(stats);
            topArea.Controls.Add(header);

            Controls.Add(gridCard);
            Controls.Add(topArea);

            Resize += (s, e) =>
            {
                _rateBadge.Left = Math.Max(0, header.ClientSize.Width - _rateBadge.Width);
                LayoutTopBlocks();
                UpdateVisibleRange();
                topArea.Invalidate(true);
                gridCard.Invalidate(true);
            };
            Shown += (_, __) => BeginInvoke(new Action(UpdateVisibleRange));
            FormClosed += (_, __) => _gridActionToolTip.Dispose();

            _txtPriceUsd.TextChanged += (s, e) =>
            {
                if (_priceSyncInProgress)
                {
                    return;
                }

                if (string.Equals(_cmbPriceCurrency.SelectedItem?.ToString(), "USD", StringComparison.Ordinal))
                {
                    SyncPriceFieldsFromUsd();
                }
            };

            _txtPriceUzs.TextChanged += (s, e) =>
            {
                if (_priceSyncInProgress)
                {
                    return;
                }

                if (string.Equals(_cmbPriceCurrency.SelectedItem?.ToString(), "UZS", StringComparison.Ordinal))
                {
                    SyncPriceFieldsFromUzs();
                }
            };
            _cmbPriceCurrency.SelectedIndexChanged += (s, e) => ApplyCurrencyInputMode();

            _txtSearch.TextChanged += (s, e) => ApplySearchAndBind();
            _revealTimer.Interval = 85;
            _revealTimer.Tick += RevealTimer_Tick;

            ApplyCurrencyInputMode();
            LayoutTopBlocks();
        }

        private void BuildStatCard(Panel panel, string caption, Label valueLabel, Color accent, string icon)
        {
            panel.Width = 380;
            panel.Height = 78;
            panel.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(0, 0, Math.Max(1, panel.Width - 1), Math.Max(1, panel.Height - 1));
                using SolidBrush fill = new SolidBrush(UiTheme.Card);
                using Pen border = new Pen(UiTheme.Border, 1f);
                using GraphicsPath path = RoundedRect(bounds, 8);
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(border, path);
                DrawLineIcon(e.Graphics, icon, new Rectangle(panel.Width - 38, 15, 24, 24), accent);
            };

            Label lblCap = new Label
            {
                Text = caption,
                AutoSize = true,
                Left = 14,
                Top = 11,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Regular),
                ForeColor = UiTheme.Muted,
                BackColor = Color.Transparent
            };

            valueLabel.AutoSize = true;
            valueLabel.Left = 14;
            valueLabel.Top = 34;
            valueLabel.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 19, FontStyle.Bold);
            valueLabel.ForeColor = accent;
            valueLabel.BackColor = Color.Transparent;

            panel.Controls.Add(lblCap);
            panel.Controls.Add(valueLabel);
        }

        private static void DrawLineIcon(Graphics graphics, string icon, Rectangle bounds, Color color)
        {
            GraphicsState state = graphics.Save();
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.TranslateTransform(bounds.Left, bounds.Top);
            graphics.ScaleTransform(bounds.Width / 24f, bounds.Height / 24f);
            using Pen pen = new Pen(color, 1.8f)
            {
                LineJoin = LineJoin.Round,
                StartCap = LineCap.Round,
                EndCap = LineCap.Round
            };

            if (icon == "products")
            {
                graphics.DrawLines(pen, new[]
                {
                    new Point(12, 2), new Point(21, 7), new Point(21, 17),
                    new Point(12, 22), new Point(3, 17), new Point(3, 7), new Point(12, 2)
                });
                graphics.DrawLine(pen, 3, 7, 12, 12);
                graphics.DrawLine(pen, 21, 7, 12, 12);
                graphics.DrawLine(pen, 12, 12, 12, 22);
                graphics.DrawLine(pen, 7, 5, 16, 10);
            }
            else if (icon == "quantity")
            {
                graphics.DrawLines(pen, new[]
                {
                    new Point(12, 2), new Point(21, 7), new Point(12, 12), new Point(3, 7), new Point(12, 2)
                });
                graphics.DrawLines(pen, new[] { new Point(3, 11), new Point(12, 16), new Point(21, 11) });
                graphics.DrawLines(pen, new[] { new Point(3, 15), new Point(12, 20), new Point(21, 15) });
                graphics.DrawLine(pen, 12, 12, 12, 16);
            }
            else if (icon == "value")
            {
                using GraphicsPath wallet = RoundedRect(new Rectangle(2, 5, 20, 15), 3);
                graphics.DrawPath(pen, wallet);
                graphics.DrawLine(pen, 3, 9, 21, 9);
                graphics.DrawLine(pen, 15, 10, 22, 10);
                graphics.DrawLine(pen, 15, 10, 15, 17);
                graphics.DrawLine(pen, 15, 17, 22, 17);
                graphics.DrawEllipse(pen, 18, 12, 1.5f, 1.5f);
            }
            else if (icon == "imagePlus")
            {
                using GraphicsPath frame = RoundedRect(new Rectangle(2, 3, 20, 18), 2);
                graphics.DrawPath(pen, frame);
                graphics.DrawEllipse(pen, 6, 7, 3, 3);
                graphics.DrawLines(pen, new[]
                {
                    new Point(4, 18), new Point(10, 12), new Point(14, 16), new Point(17, 13), new Point(20, 17)
                });
                graphics.DrawEllipse(pen, 16, 1, 7, 7);
                graphics.DrawLine(pen, 19.5f, 2.8f, 19.5f, 6.2f);
                graphics.DrawLine(pen, 17.8f, 4.5f, 21.2f, 4.5f);
            }
            else if (icon == "upload")
            {
                graphics.DrawLine(pen, 12, 3, 12, 15);
                graphics.DrawLine(pen, 7, 8, 12, 3);
                graphics.DrawLine(pen, 17, 8, 12, 3);
                graphics.DrawLine(pen, 4, 14, 4, 20);
                graphics.DrawLine(pen, 4, 20, 20, 20);
                graphics.DrawLine(pen, 20, 20, 20, 14);
                graphics.DrawLine(pen, 8, 15, 8, 17);
                graphics.DrawLine(pen, 16, 15, 16, 17);
            }
            else if (icon == "imageRemove")
            {
                using GraphicsPath frame = RoundedRect(new Rectangle(2, 4, 20, 16), 2);
                graphics.DrawPath(pen, frame);
                graphics.DrawEllipse(pen, 6, 8, 3, 3);
                graphics.DrawLines(pen, new[]
                {
                    new Point(4, 17), new Point(10, 12), new Point(13, 15), new Point(16, 12)
                });
                graphics.DrawLine(pen, 17, 3, 22, 8);
                graphics.DrawLine(pen, 22, 3, 17, 8);
            }
            else if (icon == "add")
            {
                graphics.DrawEllipse(pen, 3, 3, 18, 18);
                graphics.DrawLine(pen, 12, 7, 12, 17);
                graphics.DrawLine(pen, 7, 12, 17, 12);
            }
            else if (icon == "export")
            {
                graphics.DrawLines(pen, new[]
                {
                    new Point(13, 2), new Point(13, 7), new Point(5, 7), new Point(5, 22),
                    new Point(16, 22), new Point(16, 18)
                });
                graphics.DrawLine(pen, 13, 2, 18, 7);
                graphics.DrawLine(pen, 13, 2, 13, 7);
                graphics.DrawLine(pen, 13, 7, 18, 7);
                graphics.DrawLine(pen, 8, 11, 12, 11);
                graphics.DrawLine(pen, 8, 14, 12, 14);
                graphics.DrawLine(pen, 8, 17, 11, 17);
                graphics.DrawLine(pen, 19, 11, 19, 19);
                graphics.DrawLine(pen, 16, 16, 19, 19);
                graphics.DrawLine(pen, 22, 16, 19, 19);
            }
            graphics.Restore(state);
        }

        private static Image CreateLineIconImage(string icon, Color color, int size)
        {
            int canvasSize = size + 4;
            Bitmap image = new Bitmap(canvasSize, canvasSize);
            using Graphics graphics = Graphics.FromImage(image);
            graphics.Clear(Color.Transparent);
            DrawLineIcon(graphics, icon, new Rectangle(2, 2, size, size), color);
            return image;
        }

        private static Image CreateProductImagePlaceholder(Color color, int size = 32)
        {
            int imageSize = Math.Max(1, size);
            Bitmap image = new Bitmap(imageSize, imageSize);
            using Graphics graphics = Graphics.FromImage(image);
            graphics.Clear(Color.Transparent);
            Image? placeholder = BrandingAssets.TryLoadAssetImage("product-no-image.png");
            if (placeholder != null)
            {
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.SmoothingMode = SmoothingMode.HighQuality;
                graphics.DrawImage(placeholder, new Rectangle(0, 0, imageSize, imageSize));
            }
            else
            {
                DrawLineIcon(graphics, "imagePlus", new Rectangle(0, 0, imageSize, imageSize), color);
            }

            return image;
        }

        private static Image GetGridProductImagePlaceholder()
        {
            if (_gridProductImagePlaceholder == null)
            {
                Bitmap placeholder = new Bitmap(38, 38);
                using Graphics graphics = Graphics.FromImage(placeholder);
                graphics.Clear(Color.Transparent);
                DrawLineIcon(graphics, "imageRemove", new Rectangle(7, 7, 24, 24), Color.FromArgb(151, 163, 180));
                _gridProductImagePlaceholder = placeholder;
            }

            return _gridProductImagePlaceholder;
        }

        private static void ConfigureProductFieldLabel(Label label, string text, float fontSize, FontStyle style)
        {
            label.Text = text;
            label.AutoSize = false;
            label.Height = 18;
            label.TextAlign = ContentAlignment.MiddleLeft;
            label.Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), fontSize, style);
            label.ForeColor = UiTheme.Muted;
            label.BackColor = Color.Transparent;
        }

        private static void PrepareInputContainer(Panel container, TextBox box, string placeholder)
        {
            container.Height = 40;
            container.Padding = new Padding(12, 8, 12, 8);
            container.BackColor = Color.White;
            container.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(1, 1, Math.Max(1, container.Width - 3), Math.Max(1, container.Height - 3));
                using SolidBrush brush = new SolidBrush(Color.White);
                using Pen border = new Pen(UiTheme.Border, 1f);
                using GraphicsPath path = RoundedRect(bounds, 8);
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(border, path);
            };
            container.Resize += (s, e) =>
            {
                container.Region = new Region(RoundedRect(new Rectangle(0, 0, Math.Max(1, container.Width), Math.Max(1, container.Height)), 8));
            };

            box.BorderStyle = BorderStyle.None;
            box.Dock = DockStyle.Fill;
            box.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 10, FontStyle.Regular);
            box.PlaceholderText = placeholder;
            box.BackColor = Color.White;
            box.ForeColor = UiTheme.Text;
            container.Controls.Add(box);
        }

        private static void PrepareInputContainer(Panel container, ComboBox box)
        {
            container.Height = 40;
            container.Padding = new Padding(8, 6, 8, 6);
            container.BackColor = Color.White;
            container.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(1, 1, Math.Max(1, container.Width - 3), Math.Max(1, container.Height - 3));
                using SolidBrush brush = new SolidBrush(Color.White);
                using Pen border = new Pen(UiTheme.Border, 1f);
                using GraphicsPath path = RoundedRect(bounds, 8);
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(border, path);
            };
            container.Resize += (s, e) =>
            {
                container.Region = new Region(RoundedRect(new Rectangle(0, 0, Math.Max(1, container.Width), Math.Max(1, container.Height)), 8));
            };

            box.Dock = DockStyle.Fill;
            box.FlatStyle = FlatStyle.Flat;
            box.BackColor = Color.White;
            box.ForeColor = UiTheme.Text;
            container.Controls.Add(box);
        }

        private void ApplyCurrencyInputMode()
        {
            bool isUsdInput = !string.Equals(_cmbPriceCurrency.SelectedItem?.ToString(), "UZS", StringComparison.Ordinal);
            UpdateCurrencySelectorVisual();
            _txtPriceUsd.ReadOnly = !isUsdInput;
            _txtPriceUzs.ReadOnly = isUsdInput;

            _txtPriceUsd.BackColor = isUsdInput ? Color.White : Color.FromArgb(247, 249, 252);
            _txtPriceUzs.BackColor = isUsdInput ? Color.FromArgb(247, 249, 252) : Color.White;

            if (isUsdInput)
            {
                SyncPriceFieldsFromUsd();
            }
            else
            {
                SyncPriceFieldsFromUzs();
            }
        }

        private void UpdateCurrencySelectorVisual()
        {
            _btnCurrencyToggle.BackColor = Color.White;
            _btnCurrencyToggle.ForeColor = UiTheme.Text;
            _btnCurrencyToggle.Invalidate();
        }

        private static void DrawChevronDown(Graphics graphics, Rectangle bounds, Color color)
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float centerX = bounds.Left + bounds.Width / 2f;
            float centerY = bounds.Top + bounds.Height / 2f;
            using Pen pen = new Pen(color, 1.6f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };
            graphics.DrawLines(pen, new[]
            {
                new PointF(centerX - 3.5f, centerY - 1.5f),
                new PointF(centerX, centerY + 2f),
                new PointF(centerX + 3.5f, centerY - 1.5f)
            });
        }

        private void SyncPriceFieldsFromUsd()
        {
            _priceSyncInProgress = true;
            if (double.TryParse(_txtPriceUsd.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double usd) && usd > 0)
            {
                _txtPriceUzs.Text = (usd * _usdRate).ToString("N0", CultureInfo.CurrentCulture);
            }
            else
            {
                _txtPriceUzs.Clear();
            }
            _priceSyncInProgress = false;
        }

        private void SyncPriceFieldsFromUzs()
        {
            _priceSyncInProgress = true;
            if (double.TryParse(_txtPriceUzs.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double uzs) && uzs > 0)
            {
                double safeRate = _usdRate > 0 ? _usdRate : 12500;
                _txtPriceUsd.Text = (uzs / safeRate).ToString("N4", CultureInfo.CurrentCulture);
            }
            else
            {
                _txtPriceUsd.Clear();
            }
            _priceSyncInProgress = false;
        }

        private Button CreateActionButton(string text, Color backColor)
        {
            Button button = new Button
            {
                Text = text,
                Height = 44,
                Width = 184,
                FlatStyle = FlatStyle.Flat,
                FlatAppearance = { BorderSize = 1, BorderColor = UiTheme.Border },
                ForeColor = UiTheme.Text,
                Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 9.5f, FontStyle.Regular),
                Cursor = Cursors.Hand,
                BackColor = backColor,
                UseVisualStyleBackColor = false,
                TextAlign = ContentAlignment.MiddleCenter,
                ImageAlign = ContentAlignment.MiddleLeft,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                Padding = new Padding(12, 0, 12, 0)
            };
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(245, 247, 250);
            button.Resize += (_, __) =>
            {
                button.Region = new Region(RoundedRect(new Rectangle(0, 0, Math.Max(1, button.Width), Math.Max(1, button.Height)), 6));
            };
            return button;
        }

        private void LayoutTopBlocks()
        {
            Panel? topArea = Controls.OfType<Panel>().FirstOrDefault(p => p.Dock == DockStyle.Top);
            if (topArea == null)
            {
                return;
            }

            Panel header = topArea.Controls[3] as Panel ?? new Panel();
            Panel stats = topArea.Controls[2] as Panel ?? new Panel();
            Panel inputs = topArea.Controls[1] as Panel ?? new Panel();
            Panel searchRow = topArea.Controls[0] as Panel ?? new Panel();
            _rateBadge.Left = Math.Max(0, header.ClientSize.Width - _rateBadge.Width);

            int fullWidth = stats.ClientSize.Width;
            int gap = 12;
            int cardWidth = Math.Max(180, (fullWidth - gap * 2) / 3);
            _cardProducts.SetBounds(0, 5, cardWidth, 78);
            _cardQty.SetBounds(cardWidth + gap, 5, cardWidth, 78);
            _cardValue.SetBounds((cardWidth + gap) * 2, 5, cardWidth, 78);

            int inputWidth = inputs.ClientSize.Width;
            int fieldLeft = 14;
            int fieldGap = 8;
            int currencyWidth = 86;
            int priceUsdWidth = 140;
            int quantityWidth = 100;
            int priceUzsWidth = 150;
            int addWidth = 130;
            int nameWidth = Math.Max(
                170,
                inputWidth - (fieldLeft * 2) - currencyWidth - priceUsdWidth - quantityWidth - priceUzsWidth - addWidth - (fieldGap * 5));

            _lblNewProductTitle.SetBounds(fieldLeft, 7, 300, 24);
            int imageBoxWidth = 32 + 8 + 140 + 8 + _btnSelectImage.Width + 8 + _btnClearImage.Width;
            _imageBox.SetBounds(Math.Max(fieldLeft, inputWidth - imageBoxWidth - fieldLeft), 6, imageBoxWidth, 32);
            _picNewProductImage.SetBounds(0, 0, 32, 32);
            _lblImageSelection.SetBounds(40, 0, 140, 32);
            _btnSelectImage.SetBounds(188, 0, _btnSelectImage.Width, 32);
            _btnClearImage.SetBounds(188 + _btnSelectImage.Width + 8, 0, _btnClearImage.Width, 32);

            int labelTop = 47;
            int fieldTop = 67;
            int fieldHeight = 40;
            _lblName.SetBounds(fieldLeft, labelTop, nameWidth, 18);
            _nameBox.SetBounds(fieldLeft, fieldTop, nameWidth, fieldHeight);
            fieldLeft += nameWidth + fieldGap;
            _lblCurrency.SetBounds(fieldLeft, labelTop, currencyWidth, 18);
            _currencyBox.SetBounds(fieldLeft, fieldTop, currencyWidth, fieldHeight);
            _btnCurrencyToggle.SetBounds(5, 6, currencyWidth - 10, 28);
            fieldLeft += currencyWidth + fieldGap;
            _lblPriceUsd.SetBounds(fieldLeft, labelTop, priceUsdWidth, 18);
            _priceUsdBox.SetBounds(fieldLeft, fieldTop, priceUsdWidth, fieldHeight);
            fieldLeft += priceUsdWidth + fieldGap;
            _lblQty.SetBounds(fieldLeft, labelTop, quantityWidth, 18);
            _qtyBox.SetBounds(fieldLeft, fieldTop, quantityWidth, fieldHeight);
            fieldLeft += quantityWidth + fieldGap;
            _lblPriceUzs.SetBounds(fieldLeft, labelTop, priceUzsWidth, 18);
            _priceUzsBox.SetBounds(fieldLeft, fieldTop, priceUzsWidth, fieldHeight);
            fieldLeft += priceUzsWidth + fieldGap;
            _btnAddProduct.SetBounds(fieldLeft, fieldTop, addWidth, fieldHeight);

            Panel searchWrap = searchRow.Controls.OfType<Panel>().FirstOrDefault() ?? new Panel();
            Button? btnExport = searchRow.Controls.OfType<Button>().FirstOrDefault();
            int rowWidth = searchRow.ClientSize.Width;

            if (btnExport != null)
            {
                const int searchGap = 12;
                const int filterGap = 12;
                int exportWidth = Math.Min(184, Math.Max(150, rowWidth / 5));
                int filterWidth = Math.Min(220, Math.Max(170, rowWidth / 5));
                int exportLeft = rowWidth - exportWidth;
                int filterLeft = Math.Max(180, exportLeft - filterGap - filterWidth);
                int filterActualWidth = exportLeft - filterGap - filterLeft;

                btnExport.SetBounds(exportLeft, 8, exportWidth, 44);
                _filterWrap.SetBounds(filterLeft, 8, filterActualWidth, 44);
                _cmbQuickFilter.SetBounds(8, 7, Math.Max(90, _filterWrap.Width - 34), 30);
                _quickFilterArrowMask.SetBounds(
                    Math.Max(0, _cmbQuickFilter.Right - 24),
                    _cmbQuickFilter.Top,
                    24,
                    _cmbQuickFilter.Height);
                _quickFilterArrowMask.BringToFront();
                searchWrap.SetBounds(0, 8, Math.Max(180, _filterWrap.Left - searchGap), 44);
            }
            else
            {
                searchWrap.SetBounds(0, 8, rowWidth, 44);
                _filterWrap.SetBounds(0, 10, 0, 0);
                _quickFilterArrowMask.SetBounds(0, 0, 0, 0);
            }

            _txtSearch.Width = Math.Max(100, searchWrap.Width - 54);
        }

        private void ConfigureGridColumns()
        {
            _grid.Columns.Clear();

            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "ProductId",
                DataPropertyName = "ProductId",
                Visible = false
            });

            _grid.Columns.Add(new DataGridViewImageColumn
            {
                Name = "Rasm",
                DataPropertyName = "PreviewImage",
                HeaderText = "Rasm",
                Width = 60,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                ImageLayout = DataGridViewImageCellLayout.Zoom,
                DefaultCellStyle =
                {
                    NullValue = null,
                    Alignment = DataGridViewContentAlignment.MiddleCenter
                },
                HeaderCell = { Style = { Alignment = DataGridViewContentAlignment.MiddleCenter } }
            });

            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "MahsulotNomi",
                DataPropertyName = "MahsulotNomi",
                HeaderText = "Mahsulot nomi",
                FillWeight = 34,
                DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleLeft },
                HeaderCell = { Style = { Alignment = DataGridViewContentAlignment.MiddleLeft } }
            });

            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Soni",
                DataPropertyName = "Soni",
                HeaderText = "Soni",
                FillWeight = 12,
                DefaultCellStyle =
                {
                    Alignment = DataGridViewContentAlignment.MiddleCenter,
                    Format = "#,##0.##",
                    Padding = new Padding(0)
                },
                HeaderCell = { Style = { Alignment = DataGridViewContentAlignment.MiddleCenter, Padding = new Padding(0) } }
            });

            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "NarxiUSD",
                DataPropertyName = "NarxiUSD",
                HeaderText = "Narxi (USD)",
                FillWeight = 20,
                DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter, Padding = new Padding(0) },
                HeaderCell = { Style = { Alignment = DataGridViewContentAlignment.MiddleCenter, Padding = new Padding(0) } }
            });

            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "NarxiUZS",
                DataPropertyName = "NarxiUZS",
                HeaderText = "Narxi (UZS)",
                FillWeight = 24,
                DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter, Padding = new Padding(0) },
                HeaderCell = { Style = { Alignment = DataGridViewContentAlignment.MiddleCenter, Padding = new Padding(0) } }
            });

            _grid.Columns.Add(new DataGridViewButtonColumn
            {
                Name = EditColumnName,
                HeaderText = "Tahrir",
                Text = string.Empty,
                UseColumnTextForButtonValue = true,
                FlatStyle = FlatStyle.Flat,
                Width = 64,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                Visible = _canManageProducts,
                HeaderCell = { Style = { Alignment = DataGridViewContentAlignment.MiddleCenter } }
            });

            _grid.Columns.Add(new DataGridViewButtonColumn
            {
                Name = RemoveColumnName,
                HeaderText = "O'chirish",
                Text = string.Empty,
                UseColumnTextForButtonValue = true,
                FlatStyle = FlatStyle.Flat,
                Width = 76,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                SortMode = DataGridViewColumnSortMode.NotSortable,
                Visible = _canManageProducts,
                HeaderCell = { Style = { Alignment = DataGridViewContentAlignment.MiddleCenter } }
            });

            _grid.DataSource = _gridSource;
            foreach (DataGridViewColumn column in _grid.Columns)
            {
                column.DefaultCellStyle.SelectionBackColor = GridSelectionBackColor;
                column.DefaultCellStyle.SelectionForeColor = Color.FromArgb(29, 43, 66);
            }
        }

        private void Grid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
            {
                return;
            }

            string columnName = _grid.Columns[e.ColumnIndex].Name;
            if (_grid.Rows[e.RowIndex].Selected && e.CellStyle is DataGridViewCellStyle cellStyle)
            {
                cellStyle.SelectionBackColor = GridSelectionBackColor;
                cellStyle.SelectionForeColor = Color.FromArgb(29, 43, 66);
            }

            if (columnName != EditColumnName && columnName != RemoveColumnName)
            {
                return;
            }

            if (e.Graphics is not Graphics graphics)
            {
                return;
            }

            e.Paint(e.CellBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.Border);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle button = new Rectangle(
                e.CellBounds.Left + (e.CellBounds.Width - 32) / 2,
                e.CellBounds.Top + (e.CellBounds.Height - 32) / 2,
                32,
                32);
            using GraphicsPath path = RoundedRect(button, 6);
            using SolidBrush fill = new SolidBrush(
                columnName == EditColumnName
                    ? Color.FromArgb(241, 240, 255)
                    : Color.FromArgb(255, 241, 239));
            graphics.FillPath(fill, path);

            if (columnName == EditColumnName)
            {
                DrawEditActionIcon(graphics, button);
            }
            else
            {
                DrawRemoveActionIcon(graphics, button);
            }

            e.Handled = true;
        }

        private void Grid_CellMouseEnter(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
            {
                return;
            }

            string columnName = _grid.Columns[e.ColumnIndex].Name;
            string? tip = columnName == EditColumnName
                ? "Mahsulotni tahrirlash"
                : columnName == RemoveColumnName
                    ? "Mahsulotni ro'yxatdan yashirish"
                    : null;
            _gridActionToolTip.SetToolTip(_grid, tip ?? string.Empty);
        }

        private static void DrawEditActionIcon(Graphics graphics, Rectangle bounds)
        {
            using Font iconFont = UiTheme.IconFont(16);
            TextRenderer.DrawText(
                graphics,
                "\uE70F",
                iconFont,
                bounds,
                Color.FromArgb(93, 95, 239),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        private static void DrawRemoveActionIcon(Graphics graphics, Rectangle bounds)
        {
            using Font iconFont = UiTheme.IconFont(16);
            TextRenderer.DrawText(
                graphics,
                "\uE74D",
                iconFont,
                bounds,
                Color.FromArgb(222, 75, 75),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        private void AddProduct_Click(object? sender, EventArgs e)
        {
            AuthorizationService.Require(
                AuthorizationService.CanManageProducts(_currentUser),
                "Mahsulot qo'shish uchun admin huquqi kerak.");

            string name = _txtName.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Mahsulot nomini kiriting.", "Ogohlantirish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string currency = string.Equals(_cmbPriceCurrency.SelectedItem?.ToString(), "UZS", StringComparison.Ordinal) ? "UZS" : "USD";
            double enteredPrice;
            if (currency == "USD")
            {
                if (!double.TryParse(_txtPriceUsd.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out enteredPrice) || enteredPrice <= 0)
                {
                    MessageBox.Show("USD narx musbat son bo'lishi kerak.", "Ogohlantirish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }
            else
            {
                if (!double.TryParse(_txtPriceUzs.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out enteredPrice) || enteredPrice <= 0)
                {
                    MessageBox.Show("UZS narx musbat son bo'lishi kerak.", "Ogohlantirish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            if (!double.TryParse(_txtQty.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double qty) || qty <= 0)
            {
                MessageBox.Show("Soni musbat son bo'lishi kerak.", "Ogohlantirish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string savedImagePath = string.Empty;
            try
            {
                if (!string.IsNullOrWhiteSpace(_pendingNewProductImagePath))
                {
                    savedImagePath = ProductImageStore.SaveFromSource(_pendingNewProductImagePath);
                }

                _service.Add(new Product
                {
                    Name = name,
                    PurchaseCurrency = currency,
                    PurchasePrice = enteredPrice,
                    PurchasePriceUZS = currency == "USD" ? enteredPrice * _usdRate : enteredPrice,
                    PurchasePriceUSD = currency == "USD" ? enteredPrice : enteredPrice / (_usdRate > 0 ? _usdRate : 12500),
                    QuantityUSD = qty,
                    ImagePath = savedImagePath
                }, _currentUser);

                _txtName.Clear();
                _txtPriceUsd.Clear();
                _txtQty.Clear();
                _txtPriceUzs.Clear();
                _cmbPriceCurrency.SelectedItem = "USD";
                _pendingNewProductImagePath = string.Empty;
                SetNewProductImagePreview(null);
                LoadData();
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrWhiteSpace(savedImagePath))
                {
                    ProductImageStore.DeleteImage(savedImagePath);
                }
                MessageBox.Show($"Mahsulotni saqlashda xato: {ex.Message}", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SelectNewProductImage()
        {
            using OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = "Rasm fayllari|*.jpg;*.jpeg;*.png;*.bmp;*.webp",
                Title = "Mahsulot rasmi"
            };
            if (ofd.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            _pendingNewProductImagePath = ofd.FileName;
            SetNewProductImagePreview(_pendingNewProductImagePath);
        }

        private void SetNewProductImagePreview(string? sourcePath)
        {
            if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath))
            {
                ReplaceNewProductPreview(CreateProductImagePlaceholder(UiTheme.Muted));
                _lblImageSelection.Text = "Rasm tanlanmagan";
                return;
            }

            try
            {
                using Bitmap loaded = new Bitmap(sourcePath);
                ReplaceNewProductPreview(new Bitmap(loaded));
                _lblImageSelection.Text = "Rasm tanlandi";
            }
            catch
            {
                ReplaceNewProductPreview(CreateProductImagePlaceholder(UiTheme.Muted));
                _lblImageSelection.Text = "Rasmni ochib bo'lmadi";
            }
        }

        private void ReplaceNewProductPreview(Image image)
        {
            Image? previous = _picNewProductImage.Image;
            _picNewProductImage.Image = image;
            if (previous != null && !ReferenceEquals(previous, image))
            {
                previous.Dispose();
            }
        }

        private void Grid_CellContentClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (!_canManageProducts)
            {
                return;
            }

            if (e.RowIndex < 0 || e.ColumnIndex < 0)
            {
                return;
            }

            string actionColumn = _grid.Columns[e.ColumnIndex].Name;
            if (!string.Equals(actionColumn, EditColumnName, StringComparison.Ordinal) &&
                !string.Equals(actionColumn, RemoveColumnName, StringComparison.Ordinal))
            {
                return;
            }

            if (_grid.Rows[e.RowIndex].DataBoundItem is not ProductGridRow row)
            {
                return;
            }

            Product? selected = _allProducts.FirstOrDefault(p => p.Id == row.ProductId);
            if (selected == null)
            {
                MessageBox.Show("Mahsulot topilmadi. Ro'yxatni yangilang.", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (string.Equals(actionColumn, RemoveColumnName, StringComparison.Ordinal))
            {
                TryRemoveProductFromList(selected);
                return;
            }

            if (!TryCollectProductUpdates(
                    selected,
                    out string? newName,
                    out double? newPurchasePrice,
                    out double? newQuantity,
                    out bool updateImagePath,
                    out string? newImagePath,
                    out string? oldImagePathToDelete,
                    out string? newImagePathToRollback))
            {
                return;
            }

            try
            {
                _service.UpdateProduct(selected.Id, newName, newPurchasePrice, newQuantity, _currentUser, updateImagePath, newImagePath);
                if (!string.IsNullOrWhiteSpace(oldImagePathToDelete))
                {
                    ProductImageStore.DeleteImage(oldImagePathToDelete);
                }
                LoadData();
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrWhiteSpace(newImagePathToRollback))
                {
                    ProductImageStore.DeleteImage(newImagePathToRollback);
                }
                MessageBox.Show($"Tahrirlash xatosi: {ex.Message}", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void TryRemoveProductFromList(Product product)
        {
            DialogResult confirm = MessageBox.Show(
                $"\"{product.Name}\" mahsulotini ro'yxatdan yashirishni xohlaysizmi?\n\n" +
                "Bu amal mahsulot qoldig'ini 0 ga tushiradi va u ro'yxatda ko'rinmaydi.",
                "Tasdiqlash",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes)
            {
                return;
            }

            try
            {
                _service.RemoveFromList(product.Id, _currentUser);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"O'chirish xatosi: {ex.Message}", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private bool TryCollectProductUpdates(
            Product product,
            out string? newName,
            out double? newPurchasePrice,
            out double? newQuantity,
            out bool updateImagePath,
            out string? newImagePath,
            out string? oldImagePathToDelete,
            out string? newImagePathToRollback)
        {
            newName = null;
            newPurchasePrice = null;
            newQuantity = null;
            updateImagePath = false;
            newImagePath = null;
            oldImagePathToDelete = null;
            newImagePathToRollback = null;
            string? candidateName = null;
            double? candidatePurchasePrice = null;
            double? candidateQuantity = null;
            bool candidateUpdateImagePath = false;
            string? candidateImagePath = null;
            string? candidateOldImagePathToDelete = null;
            string? candidateNewImagePathToRollback = null;
            string? selectedImageSourcePath = null;
            bool removeImage = false;
            bool imageTouched = false;

            using Form dialog = new Form
            {
                Text = " ",
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false,
                ShowInTaskbar = false,
                ClientSize = new Size(620, 472),
                BackColor = Color.FromArgb(236, 242, 251),
                Font = UiTheme.BodyFont
            };

            Panel header = new Panel
            {
                Left = 16,
                Top = 14,
                Width = 588,
                Height = 72
            };
            header.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var brush = new LinearGradientBrush(header.ClientRectangle, Color.FromArgb(34, 58, 90), Color.FromArgb(28, 50, 80), 0f);
                using GraphicsPath path = RoundedRect(new Rectangle(0, 0, header.Width - 1, header.Height - 1), 8);
                e.Graphics.FillPath(brush, path);
            };
            Label lblTitle = new Label
            {
                Text = "Mahsulotni tahrirlash",
                Left = 18,
                Top = 12,
                Width = 360,
                Height = 26,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 16, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent
            };
            Label lblHint = new Label
            {
                Left = 18,
                Top = 40,
                Width = 550,
                Height = 20,
                Text = "Faqat kerakli maydonni belgilang. Belgilanmagan maydonlar o'zgarmaydi.",
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 10.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(227, 239, 255),
                BackColor = Color.Transparent
            };
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblHint);

            Panel card = new Panel
            {
                Left = 16,
                Top = 94,
                Width = 588,
                Height = 312,
                BackColor = Color.FromArgb(236, 242, 251)
            };
            card.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(1, 1, Math.Max(1, card.Width - 3), Math.Max(1, card.Height - 3));
                using SolidBrush brush = new SolidBrush(Color.White);
                using Pen border = new Pen(SantexnikaSRM.Utils.UiTheme.Border, 1f);
                using GraphicsPath path = RoundedRect(bounds, 8);
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(border, path);
            };

            Label lblName = new Label
            {
                Left = 18,
                Top = 18,
                Width = 96,
                Height = 24,
                Text = "Nomi",
                TextAlign = ContentAlignment.MiddleLeft
            };
            CheckBox chkName = new CheckBox
            {
                Left = 116,
                Top = 16,
                Width = 56,
                Height = 28,
                Text = string.Empty
            };
            TextBox txtName = new TextBox
            {
                Left = 10,
                Top = 8,
                Width = 396,
                Enabled = false,
                Text = product.Name
            };
            Panel wrapName = CreateEditInputWrap(txtName);
            wrapName.SetBounds(186, 12, 384, 36);

            Label lblPrice = new Label
            {
                Left = 18,
                Top = 76,
                Width = 96,
                Height = 24,
                Text = $"Narx {product.PurchaseCurrency}",
                TextAlign = ContentAlignment.MiddleLeft
            };
            CheckBox chkPrice = new CheckBox
            {
                Left = 116,
                Top = 74,
                Width = 56,
                Height = 28,
                Text = string.Empty
            };
            TextBox txtPrice = new TextBox
            {
                Left = 10,
                Top = 8,
                Width = 396,
                Enabled = false,
                Text = product.PurchasePrice.ToString("0.##", CultureInfo.CurrentCulture)
            };
            Panel wrapPrice = CreateEditInputWrap(txtPrice);
            wrapPrice.SetBounds(186, 70, 384, 36);

            Label lblQty = new Label
            {
                Left = 18,
                Top = 134,
                Width = 96,
                Height = 24,
                Text = "Soni",
                TextAlign = ContentAlignment.MiddleLeft
            };
            CheckBox chkQty = new CheckBox
            {
                Left = 116,
                Top = 132,
                Width = 56,
                Height = 28,
                Text = string.Empty
            };
            TextBox txtQty = new TextBox
            {
                Left = 10,
                Top = 8,
                Width = 396,
                Enabled = false,
                Text = product.QuantityUSD.ToString("0.##", CultureInfo.CurrentCulture)
            };
            Panel wrapQty = CreateEditInputWrap(txtQty);
            wrapQty.SetBounds(186, 128, 384, 36);

            Label lblImage = new Label
            {
                Left = 18,
                Top = 188,
                Width = 96,
                Height = 24,
                Text = "Rasm",
                TextAlign = ContentAlignment.MiddleLeft
            };
            CheckBox chkImage = new CheckBox
            {
                Left = 116,
                Top = 186,
                Width = 56,
                Height = 28,
                Text = string.Empty
            };
            PictureBox picImage = new PictureBox
            {
                Left = 186,
                Top = 184,
                Width = 74,
                Height = 74,
                BackColor = Color.FromArgb(247, 250, 255),
                BorderStyle = BorderStyle.FixedSingle,
                SizeMode = PictureBoxSizeMode.Zoom
            };
            Button btnPickImage = new Button
            {
                Text = "Rasm yuklash",
                Left = 272,
                Top = 186,
                Width = 138,
                Height = 32,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0, 112, 156),
                ForeColor = Color.White,
                Enabled = false
            };
            btnPickImage.FlatAppearance.BorderSize = 0;
            Button btnRemoveImage = new Button
            {
                Text = "Rasmni olib tashlash",
                Left = 420,
                Top = 186,
                Width = 150,
                Height = 32,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(133, 149, 173),
                ForeColor = Color.White,
                Enabled = false
            };
            btnRemoveImage.FlatAppearance.BorderSize = 0;

            Image? currentPreview = ProductImageStore.TryLoadPreview(product.ImagePath, picImage.Width - 8, picImage.Height - 8);
            picImage.Image = currentPreview ?? CreateProductImagePlaceholder(UiTheme.Muted, picImage.Width - 8);

            chkImage.CheckedChanged += (_, __) =>
            {
                bool enabled = chkImage.Checked;
                btnPickImage.Enabled = enabled;
                btnRemoveImage.Enabled = enabled;
                if (!enabled)
                {
                    selectedImageSourcePath = null;
                    removeImage = false;
                    imageTouched = false;
                    picImage.Image = ProductImageStore.TryLoadPreview(product.ImagePath, picImage.Width - 8, picImage.Height - 8)
                        ?? CreateProductImagePlaceholder(UiTheme.Muted, picImage.Width - 8);
                }
            };

            btnPickImage.Click += (_, __) =>
            {
                using OpenFileDialog ofd = new OpenFileDialog
                {
                    Filter = "Rasm fayllari|*.jpg;*.jpeg;*.png;*.bmp;*.webp",
                    Title = "Mahsulot rasmi"
                };
                if (ofd.ShowDialog(dialog) != DialogResult.OK)
                {
                    return;
                }

                selectedImageSourcePath = ofd.FileName;
                removeImage = false;
                imageTouched = true;
                try
                {
                    using Bitmap preview = new Bitmap(selectedImageSourcePath);
                    picImage.Image = new Bitmap(preview);
                }
                catch
                {
                    picImage.Image = CreateProductImagePlaceholder(UiTheme.Muted, picImage.Width - 8);
                }
            };

            btnRemoveImage.Click += (_, __) =>
            {
                selectedImageSourcePath = null;
                removeImage = true;
                imageTouched = true;
                picImage.Image = CreateProductImagePlaceholder(UiTheme.Muted, picImage.Width - 8);
            };

            StyleEditInput(txtName);
            StyleEditInput(txtPrice);
            StyleEditInput(txtQty);
            StyleEditSwitch(chkName);
            StyleEditSwitch(chkPrice);
            StyleEditSwitch(chkQty);
            StyleEditSwitch(chkImage);
            StyleEditFieldLabel(lblName);
            StyleEditFieldLabel(lblPrice);
            StyleEditFieldLabel(lblQty);
            StyleEditFieldLabel(lblImage);

            chkName.CheckedChanged += (_, __) => SetEditInputEnabled(txtName, chkName.Checked);
            chkPrice.CheckedChanged += (_, __) => SetEditInputEnabled(txtPrice, chkPrice.Checked);
            chkQty.CheckedChanged += (_, __) => SetEditInputEnabled(txtQty, chkQty.Checked);

            Button btnSave = new Button
            {
                Text = "Saqlash",
                Left = 390,
                Top = 408,
                Width = 102,
                Height = 38,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 11, FontStyle.Bold)
            };
            Button btnCancel = new Button
            {
                Text = "Bekor",
                Left = 502,
                Top = 408,
                Width = 102,
                Height = 38,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 11, FontStyle.Bold),
                DialogResult = DialogResult.Cancel
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnCancel.FlatAppearance.BorderSize = 0;
            AttachGradientButton(btnSave, Color.FromArgb(22, 128, 92), Color.FromArgb(18, 116, 83));
            AttachGradientButton(btnCancel, Color.FromArgb(100, 116, 139), Color.FromArgb(86, 100, 122));
            SetEditInputEnabled(txtName, false);
            SetEditInputEnabled(txtPrice, false);
            SetEditInputEnabled(txtQty, false);

            btnSave.Click += (_, __) =>
            {
                if (!chkName.Checked && !chkPrice.Checked && !chkQty.Checked && !chkImage.Checked)
                {
                    MessageBox.Show("Kamida bitta maydonni belgilang.", "Ogohlantirish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (chkName.Checked)
                {
                    string candidate = txtName.Text.Trim();
                    if (string.IsNullOrWhiteSpace(candidate))
                    {
                        MessageBox.Show("Mahsulot nomi bo'sh bo'lmasligi kerak.", "Ogohlantirish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    if (!string.Equals(candidate, product.Name, StringComparison.Ordinal))
                    {
                        candidateName = candidate;
                    }
                }

                if (chkPrice.Checked)
                {
                    if (!double.TryParse(txtPrice.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double parsedPrice) || parsedPrice <= 0)
                    {
                        MessageBox.Show("Narx musbat son bo'lishi kerak.", "Ogohlantirish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    if (Math.Abs(parsedPrice - product.PurchasePrice) > 0.000001)
                    {
                        candidatePurchasePrice = parsedPrice;
                    }
                }

                if (chkQty.Checked)
                {
                    if (!double.TryParse(txtQty.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double parsedQty) || parsedQty < 0)
                    {
                        MessageBox.Show("Soni manfiy bo'lmasligi kerak.", "Ogohlantirish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    if (Math.Abs(parsedQty - product.QuantityUSD) > 0.000001)
                    {
                        candidateQuantity = parsedQty;
                    }
                }

                if (chkImage.Checked)
                {
                    if (removeImage)
                    {
                        candidateUpdateImagePath = true;
                        candidateImagePath = string.Empty;
                    }
                    else if (!string.IsNullOrWhiteSpace(selectedImageSourcePath))
                    {
                        try
                        {
                            string saved = ProductImageStore.SaveFromSource(selectedImageSourcePath);
                            candidateUpdateImagePath = true;
                            candidateImagePath = saved;
                            candidateNewImagePathToRollback = saved;
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Rasmni saqlashda xato: {ex.Message}", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }
                    else if (imageTouched)
                    {
                        candidateUpdateImagePath = true;
                        candidateImagePath = removeImage ? string.Empty : product.ImagePath;
                    }
                }

                if (candidateName == null && candidatePurchasePrice == null && candidateQuantity == null && !candidateUpdateImagePath)
                {
                    MessageBox.Show("O'zgarish aniqlanmadi.", "Ma'lumot", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                if (candidateUpdateImagePath && !string.IsNullOrWhiteSpace(product.ImagePath) && !string.Equals(product.ImagePath, candidateImagePath ?? string.Empty, StringComparison.OrdinalIgnoreCase))
                {
                    candidateOldImagePathToDelete = product.ImagePath;
                }

                dialog.DialogResult = DialogResult.OK;
                dialog.Close();
            };

            card.Controls.Add(lblName);
            card.Controls.Add(chkName);
            card.Controls.Add(wrapName);
            card.Controls.Add(lblPrice);
            card.Controls.Add(chkPrice);
            card.Controls.Add(wrapPrice);
            card.Controls.Add(lblQty);
            card.Controls.Add(chkQty);
            card.Controls.Add(wrapQty);
            card.Controls.Add(lblImage);
            card.Controls.Add(chkImage);
            card.Controls.Add(picImage);
            card.Controls.Add(btnPickImage);
            card.Controls.Add(btnRemoveImage);

            dialog.Controls.Add(header);
            dialog.Controls.Add(card);
            dialog.Controls.Add(btnSave);
            dialog.Controls.Add(btnCancel);
            dialog.AcceptButton = btnSave;
            dialog.CancelButton = btnCancel;

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return false;
            }

            newName = candidateName;
            newPurchasePrice = candidatePurchasePrice;
            newQuantity = candidateQuantity;
            updateImagePath = candidateUpdateImagePath;
            newImagePath = candidateImagePath;
            oldImagePathToDelete = candidateOldImagePathToDelete;
            newImagePathToRollback = candidateNewImagePathToRollback;
            return true;
        }

        private static void StyleEditInput(TextBox box)
        {
            box.BorderStyle = BorderStyle.None;
            box.BackColor = Color.FromArgb(248, 251, 255);
            box.ForeColor = Color.FromArgb(50, 66, 92);
            box.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 11.5f, FontStyle.Regular);
        }

        private static void SetEditInputEnabled(TextBox box, bool enabled)
        {
            box.Enabled = enabled;
            box.BackColor = enabled ? Color.FromArgb(248, 251, 255) : Color.FromArgb(241, 245, 251);
            box.ForeColor = enabled ? Color.FromArgb(50, 66, 92) : Color.FromArgb(122, 137, 159);
        }

        private static void StyleEditFieldLabel(Label lbl)
        {
            lbl.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 11, FontStyle.Bold);
            lbl.ForeColor = Color.FromArgb(53, 70, 96);
            lbl.BackColor = Color.Transparent;
        }

        private static void StyleEditSwitch(CheckBox cb)
        {
            cb.Appearance = Appearance.Button;
            cb.FlatStyle = FlatStyle.Flat;
            cb.FlatAppearance.BorderSize = 0;
            cb.FlatAppearance.CheckedBackColor = Color.Transparent;
            cb.FlatAppearance.MouseDownBackColor = Color.Transparent;
            cb.FlatAppearance.MouseOverBackColor = Color.Transparent;
            cb.UseVisualStyleBackColor = false;
            cb.BackColor = Color.Transparent;
            cb.Cursor = Cursors.Hand;
            cb.AutoSize = false;

            cb.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(1, 1, Math.Max(1, cb.Width - 3), Math.Max(1, cb.Height - 3));
                Color trackOn = Color.FromArgb(22, 128, 92);
                Color trackOff = Color.FromArgb(164, 182, 209);
                using SolidBrush trackBrush = new SolidBrush(cb.Checked ? trackOn : trackOff);
                using GraphicsPath trackPath = RoundedRect(bounds, cb.Height / 2);
                e.Graphics.FillPath(trackBrush, trackPath);

                int knobSize = Math.Max(10, cb.Height - 8);
                int knobX = cb.Checked ? bounds.Right - knobSize - 2 : bounds.Left + 2;
                Rectangle knob = new Rectangle(knobX, bounds.Top + 2, knobSize, knobSize);
                using SolidBrush knobBrush = new SolidBrush(Color.White);
                e.Graphics.FillEllipse(knobBrush, knob);
                using Pen knobBorder = new Pen(Color.FromArgb(206, 214, 228), 1f);
                e.Graphics.DrawEllipse(knobBorder, knob);
            };

            cb.CheckedChanged += (s, e) => cb.Invalidate();
        }

        private static Panel CreateEditInputWrap(TextBox box)
        {
            Panel wrap = new Panel
            {
                BackColor = Color.FromArgb(248, 251, 255),
                Padding = new Padding(10, 8, 10, 8)
            };
            wrap.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(1, 1, Math.Max(1, wrap.Width - 3), Math.Max(1, wrap.Height - 3));
                Color borderColor = box.Enabled ? Color.FromArgb(150, 170, 198) : Color.FromArgb(183, 197, 218);
                using SolidBrush brush = new SolidBrush(box.Enabled ? Color.FromArgb(248, 251, 255) : Color.FromArgb(241, 245, 251));
                using Pen border = new Pen(borderColor, 2f);
                using GraphicsPath path = RoundedRect(bounds, 8);
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(border, path);
            };
            wrap.Resize += (s, e) =>
            {
                wrap.Region = new Region(RoundedRect(new Rectangle(0, 0, Math.Max(1, wrap.Width), Math.Max(1, wrap.Height)), 8));
            };
            box.EnabledChanged += (s, e) => wrap.Invalidate();
            box.Dock = DockStyle.Fill;
            wrap.Controls.Add(box);
            return wrap;
        }

        private static void AttachGradientButton(Button btn, Color c1, Color c2)
        {
            btn.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var brush = new LinearGradientBrush(btn.ClientRectangle, c1, c2, 0f);
                using GraphicsPath path = RoundedRect(new Rectangle(0, 0, Math.Max(1, btn.Width - 1), Math.Max(1, btn.Height - 1)), 8);
                e.Graphics.FillPath(brush, path);
                TextRenderer.DrawText(e.Graphics, btn.Text, btn.Font, btn.ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            btn.Resize += (s, e) =>
            {
                btn.Region = new Region(RoundedRect(new Rectangle(0, 0, Math.Max(1, btn.Width), Math.Max(1, btn.Height)), 8));
            };
            btn.Region = new Region(RoundedRect(new Rectangle(0, 0, Math.Max(1, btn.Width), Math.Max(1, btn.Height)), 8));
        }

        private void Export_Click(object? sender, EventArgs e)
        {
            AuthorizationService.Require(
                AuthorizationService.CanManageProducts(_currentUser),
                "Excel eksport uchun admin huquqi kerak.");

            if (_allProducts.Count == 0)
            {
                MessageBox.Show("Eksport qilish uchun omborda mahsulot yo'q.", "Ogohlantirish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using SaveFileDialog dialog = new SaveFileDialog
            {
                Filter = "Excel Workbook (*.xlsx)|*.xlsx",
                FileName = $"ombor_qoldiqlari_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
            };

            if (dialog.ShowDialog() != DialogResult.OK)
            {
                return;
            }

            try
            {
                ExcelExportHelper.ExportInventory(_allProducts, _usdRate, dialog.FileName);
                MessageBox.Show("Excel eksport muvaffaqiyatli yaratildi.", "Tayyor", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Eksport xatosi: {ex.Message}", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadData()
        {
            _usdRate = GetCurrentRate();
            _allProducts = _service.GetAll();
            _lblRate.Text = $"1 USD = {_usdRate.ToString("N0", CultureInfo.InvariantCulture)} UZS";
            TryApplyInitialQuickFilter();
            ApplyCurrencyInputMode();
            ApplySearchAndBind();
            RefreshStats(GetActiveProducts(_allProducts));
        }

        private void TryApplyInitialQuickFilter()
        {
            if (_initialQuickFilterApplied)
            {
                return;
            }

            string requested = _initialQuickFilter?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(requested))
            {
                _initialQuickFilterApplied = true;
                return;
            }

            for (int i = 0; i < _cmbQuickFilter.Items.Count; i++)
            {
                if (string.Equals(_cmbQuickFilter.Items[i]?.ToString(), requested, StringComparison.OrdinalIgnoreCase))
                {
                    _cmbQuickFilter.SelectedIndex = i;
                    _initialQuickFilterApplied = true;
                    return;
                }
            }

            _initialQuickFilterApplied = true;
        }

        private void ApplySearchAndBind()
        {
            string searchText = _txtSearch.Text.Trim().ToLowerInvariant();
            IEnumerable<Product> filtered = GetActiveProducts(_allProducts)
                .Where(p => p.Name.ToLowerInvariant().Contains(searchText));

            string mode = _cmbQuickFilter.SelectedItem?.ToString() ?? "Hammasi";
            if (mode == "Kam qolgan")
            {
                filtered = filtered.Where(p => p.QuantityUSD <= 5);
            }
            else if (mode == "Suratsizlar")
            {
                filtered = filtered.Where(p => string.IsNullOrWhiteSpace(p.ImagePath));
            }
            else if (mode == "Narxi yuqori")
            {
                _sortColumn = "NarxiUZS";
                _sortAscending = false;
            }
            else if (mode == "Narxi past")
            {
                _sortColumn = "NarxiUZS";
                _sortAscending = true;
            }

            List<Product> filteredList = filtered.ToList();
            filteredList = ApplySort(filteredList);
            BindGrid(filteredList);
        }

        private List<Product> ApplySort(List<Product> products)
        {
            return (_sortColumn, _sortAscending) switch
            {
                ("Soni", true) => products.OrderBy(p => p.QuantityUSD).ThenBy(p => p.Name).ToList(),
                ("Soni", false) => products.OrderByDescending(p => p.QuantityUSD).ThenBy(p => p.Name).ToList(),
                ("NarxiUSD", true) => products.OrderBy(p => p.PurchasePriceUSD).ThenBy(p => p.Name).ToList(),
                ("NarxiUSD", false) => products.OrderByDescending(p => p.PurchasePriceUSD).ThenBy(p => p.Name).ToList(),
                ("NarxiUZS", true) => products.OrderBy(p => p.PurchasePriceUZS).ThenBy(p => p.Name).ToList(),
                ("NarxiUZS", false) => products.OrderByDescending(p => p.PurchasePriceUZS).ThenBy(p => p.Name).ToList(),
                ("MahsulotNomi", false) => products.OrderByDescending(p => p.Name).ToList(),
                _ => products.OrderBy(p => p.Name).ToList()
            };
        }

        private static List<Product> GetActiveProducts(IEnumerable<Product> products)
        {
            return products.Where(p => p.QuantityUSD > 0.000001).ToList();
        }

        private void BindGrid(IEnumerable<Product> products)
        {
            int? selectedProductId = GetSelectedProductId();
            int firstVisibleRow = GetFirstVisibleRowIndex();

            List<ProductGridRow> rows = products.Select(p => new ProductGridRow
            {
                ProductId = p.Id,
                PreviewImage = ProductImageStore.TryLoadPreview(p.ImagePath, 38, 38) ?? GetGridProductImagePlaceholder(),
                MahsulotNomi = p.Name,
                Soni = p.QuantityUSD,
                NarxiUSD = p.PurchasePriceUSD,
                NarxiUZS = Math.Round(p.PurchasePriceUZS, 0)
            }).ToList();

            _gridSource.DataSource = rows;
            RestoreGridState(selectedProductId, firstVisibleRow);

            _lblFooter.Text = $"Jami: {rows.Count} ta mahsulot";
            UpdateVisibleRange();
        }

        private void UpdateVisibleRange()
        {
            int rowCount = _grid.Rows.Count;
            if (rowCount == 0)
            {
                _lblVisibleRange.Text = "0 ta ko'rsatilmoqda";
                return;
            }

            int first = Math.Min(GetFirstVisibleRowIndex(), rowCount - 1);
            int visibleCount = _grid.DisplayedRowCount(true);
            if (visibleCount <= 0)
            {
                visibleCount = Math.Max(1, (_grid.ClientSize.Height - _grid.ColumnHeadersHeight) / Math.Max(1, _grid.RowTemplate.Height));
            }

            int last = Math.Min(rowCount, first + visibleCount);
            _lblVisibleRange.Text = $"{first + 1}–{last} ko'rsatilmoqda";
        }

        private int? GetSelectedProductId()
        {
            if (_grid.CurrentRow?.DataBoundItem is ProductGridRow current)
            {
                return current.ProductId;
            }

            if (_grid.SelectedRows.Count > 0 && _grid.SelectedRows[0].DataBoundItem is ProductGridRow selected)
            {
                return selected.ProductId;
            }

            return null;
        }

        private int GetFirstVisibleRowIndex()
        {
            try
            {
                return Math.Max(0, _grid.FirstDisplayedScrollingRowIndex);
            }
            catch
            {
                return 0;
            }
        }

        private void RestoreGridState(int? selectedProductId, int firstVisibleRow)
        {
            if (_grid.Rows.Count == 0)
            {
                return;
            }

            int rowToSelect = -1;
            if (selectedProductId.HasValue)
            {
                for (int i = 0; i < _grid.Rows.Count; i++)
                {
                    if (_grid.Rows[i].DataBoundItem is ProductGridRow row && row.ProductId == selectedProductId.Value)
                    {
                        rowToSelect = i;
                        break;
                    }
                }
            }

            _grid.ClearSelection();
            _grid.CurrentCell = null;
            if (rowToSelect >= 0 && rowToSelect < _grid.Rows.Count)
            {
                _grid.Rows[rowToSelect].Selected = true;
                _grid.CurrentCell = _grid.Rows[rowToSelect].Cells["MahsulotNomi"];
            }

            int targetFirstRow = Math.Max(0, Math.Min(firstVisibleRow, _grid.Rows.Count - 1));
            try
            {
                _grid.FirstDisplayedScrollingRowIndex = targetFirstRow;
            }
            catch
            {
                // Qatorlar kam bo'lsa yoki scroll chegarasi bo'lsa ignore qilamiz.
            }
        }

        private void Grid_ColumnHeaderMouseClick(object? sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.ColumnIndex < 0 || e.ColumnIndex >= _grid.Columns.Count)
            {
                return;
            }

            string columnName = _grid.Columns[e.ColumnIndex].Name;
            if (columnName != "MahsulotNomi" && columnName != "Soni" && columnName != "NarxiUSD" && columnName != "NarxiUZS")
            {
                return;
            }

            if (string.Equals(_sortColumn, columnName, StringComparison.Ordinal))
            {
                _sortAscending = !_sortAscending;
            }
            else
            {
                _sortColumn = columnName;
                _sortAscending = true;
            }

            ApplySearchAndBind();
        }

        private void Grid_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
            {
                return;
            }

            string col = _grid.Columns[e.ColumnIndex].Name;
            if ((col == "Soni" || col == "NarxiUSD" || col == "NarxiUZS")
                && e.CellStyle is DataGridViewCellStyle cellStyle)
            {
                cellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                cellStyle.Padding = new Padding(0);
            }

            if (col == "NarxiUSD" && e.Value is double usd)
            {
                e.Value = usd.ToString("N2", CultureInfo.InvariantCulture) + " $";
                e.FormattingApplied = true;
            }
            else if (col == "NarxiUZS" && e.Value is double uzs)
            {
                e.Value = uzs.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ") + " so'm";
                e.FormattingApplied = true;
            }
        }

        private void QuickFilter_DrawItem(object? sender, DrawItemEventArgs e)
        {
            if (sender is not ComboBox combo)
            {
                return;
            }

            bool selected = e.Index >= 0 && (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color background = combo.DroppedDown && selected
                ? Color.FromArgb(237, 242, 248)
                : Color.White;
            using SolidBrush brush = new SolidBrush(background);
            e.Graphics.FillRectangle(brush, e.Bounds);

            string text = e.Index >= 0
                ? combo.Items[e.Index]?.ToString() ?? string.Empty
                : combo.Text;
            TextRenderer.DrawText(
                e.Graphics,
                text,
                combo.Font,
                e.Bounds,
                combo.ForeColor,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }

        private void Grid_MouseWheel(object? sender, MouseEventArgs e)
        {
            if (_grid.RowCount <= 0)
            {
                return;
            }

            int current = _grid.FirstDisplayedScrollingRowIndex;
            if (current < 0)
            {
                return;
            }

            int step = 3;
            int direction = e.Delta > 0 ? -1 : 1;
            int target = current + (direction * step);
            target = Math.Max(0, Math.Min(_grid.RowCount - 1, target));

            if (target == current)
            {
                return;
            }

            try
            {
                _grid.FirstDisplayedScrollingRowIndex = target;
            }
            catch
            {
                // Scroll chegarasida bo'lsa xatoni yutamiz.
            }
        }

        private void RefreshStats(List<Product> products)
        {
            _lblStatProducts.Text = products.Count.ToString("N0");
            _lblStatQty.Text = products.Sum(x => x.QuantityUSD).ToString("#,##0.##");
            double totalValueUzs = products.Sum(x => x.QuantityUSD * x.PurchasePriceUZS);
            _lblStatValue.Text = totalValueUzs.ToString("#,##0", CultureInfo.InvariantCulture).Replace(",", " ") + " so'm";
        }

        private double GetCurrentRate()
        {
            CurrencyRate? lastRate = _dbHelper.GetLastCurrencyRate();
            if (lastRate != null && lastRate.Rate > 1000)
            {
                return lastRate.Rate;
            }

            string? defaultRate = ConfigurationManager.AppSettings["DefaultDollarRate"];
            if (double.TryParse(defaultRate, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsedRate) && parsedRate > 1000)
            {
                return parsedRate;
            }

            return 12500;
        }

        private void StartRevealAnimation()
        {
            _revealIndex = 0;
            foreach (Panel p in _statCards)
            {
                p.Visible = false;
            }
            _revealTimer.Start();
        }

        private void RevealTimer_Tick(object? sender, EventArgs e)
        {
            if (_revealIndex >= _statCards.Count)
            {
                _revealTimer.Stop();
                return;
            }

            _statCards[_revealIndex].Visible = true;
            _revealIndex++;
        }

        private static void AttachCardHover(Panel panel)
        {
            int baseTop = panel.Top;
            panel.MouseEnter += (s, e) =>
            {
                baseTop = panel.Top;
                panel.Top = baseTop - 2;
            };
            panel.MouseLeave += (s, e) => panel.Top = baseTop;
        }

        private sealed class ProductGridRow
        {
            public int ProductId { get; set; }
            public Image? PreviewImage { get; set; }
            public string MahsulotNomi { get; set; } = string.Empty;
            public double Soni { get; set; }
            public double NarxiUSD { get; set; }
            public double NarxiUZS { get; set; }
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
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SantexnikaSRM.Models;
using SantexnikaSRM.Services;
using SantexnikaSRM.Utils;

namespace SantexnikaSRM.Forms
{
    public class SaleForm : Form
    {
        private const int SB_HORZ = 0;
        private const int SB_VERT = 1;
        private const int SB_BOTH = 3;

        [DllImport("user32.dll")]
        private static extern bool ShowScrollBar(IntPtr hWnd, int wBar, bool bShow);

        private readonly ProductService _productService = new ProductService();
        private readonly SaleService _saleService = new SaleService();
        private readonly ReceiptService _receiptService = new ReceiptService();
        private readonly DebtService _debtService = new DebtService();
        private readonly CustomerService _customerService = new CustomerService();
        private readonly PricingSettingsService _pricingSettingsService = new PricingSettingsService();
        private readonly AppUser _currentUser;

        private List<Product> _allProducts = new List<Product>();
        private readonly List<SaleItem> _basketItems = new List<SaleItem>();
        private Product? _selectedProduct;
        private double _usdRate;

        private readonly TextBox _txtSearch = new TextBox();
        private readonly ListBox _lstProducts = new ListBox();
        private readonly TextBox _txtQty = new TextBox();
        private readonly TextBox _txtPrice = new TextBox();
        private readonly Label _lblRate = new Label();
        private readonly Label _lblTotal = new Label();
        private readonly Label _lblSubtotal = new Label();
        private readonly Label _lblDiscountSummary = new Label();
        private readonly Label _lblEmpty = new Label();
        private readonly Label _lblEmptyIcon = new Label();
        private readonly Label _lblEmptyHint = new Label();
        private readonly Label _lblStockText = new Label();
        private readonly Label _lblStockValue = new Label();
        private readonly Label _lblPurchaseText = new Label();
        private readonly Label _lblPurchaseValue = new Label();
        private readonly Label _lblSuggestedText = new Label();
        private readonly Label _lblSuggestedValue = new Label();
        private readonly Label _lblAutoFillTitle = new Label();
        private readonly Label _lblAutoFillState = new Label();
        private readonly Panel _pnlAutoFillIndicator = new Panel();
        private readonly PictureBox _picSelectedProductPreview = new PictureBox();
        private readonly Label _lblSelectedProductName = new Label();
        private readonly Label _lblSelectedProductPreviewHint = new Label();
        private readonly DataGridView _gridBasket = new DataGridView();
        private Button _btnRemoveSelected = new Button();
        private readonly Panel _rightBody = new Panel();
        private Panel? _leftBody;
        private Panel? _selectedPreviewCard;
        private readonly Label _lblBasketCount = new Label();
        private readonly Panel _discountCard = new Panel();
        private int _selectedDiscountType;
        private readonly TextBox _txtDiscountValue = new TextBox();
        private double _suggestedMarkupPercent = 20;
        private bool _autoFillSuggestedPrice = true;
        private bool _quickDiscountEnabled = true;
        private string _activeDiscountType = "None";
        private double _activeDiscountValue;
        private Action? _applyRightLayout;
        private Action? _applyLeftLayout;
        private Action? _updateDiscountChoices;
        private readonly Dictionary<int, string> _productNameById = new Dictionary<int, string>();

        public SaleForm(AppUser currentUser)
        {
            _currentUser = currentUser;
            AuthorizationService.Require(
                AuthorizationService.CanCreateSales(_currentUser),
                "Sotuv yaratish huquqi mavjud emas.");

            InitializeComponent();
            SantexnikaSRM.Utils.FormFx.EnsureFitsScreen(this);
            LoadInitialData();
            Shown += (_, __) =>
            {
                ReloadPricingSettings();
                UpdateBasket();
            };
        }

        private void InitializeComponent()
        {
            Text = "Yangi Sotuv Operatsiyasi";
            Size = new Size(940, 620);
            MinimumSize = new Size(940, 620);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = SantexnikaSRM.Utils.UiTheme.Background;
            Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 10, FontStyle.Regular);
            DoubleBuffered = true;

            Panel root = new Panel { Dock = DockStyle.Fill, Padding = new Padding(28, 16, 28, 28) };

            Panel header = new Panel { Dock = DockStyle.Top, Height = 82 };

            Label lblSub = new Label
            {
                Text = "Yangi savdo operatsiyasini rasmiylashtirish",
                AutoSize = false,
                Left = 0,
                Top = 2,
                Height = 32,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI Semibold"), 20, FontStyle.Bold),
                ForeColor = SantexnikaSRM.Utils.UiTheme.Text
            };
            Label lblDescription = new Label
            {
                Text = "Mahsulot tanlang, narxni belgilang va savatga qo'shing.",
                AutoSize = false,
                Left = 0,
                Top = 36,
                Height = 22,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Regular),
                ForeColor = SantexnikaSRM.Utils.UiTheme.Muted
            };

            Panel rateBadge = new Panel
            {
                Width = 220,
                Height = 38,
                Top = 8,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            rateBadge.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(1, 1, Math.Max(1, rateBadge.Width - 3), Math.Max(1, rateBadge.Height - 3));
                using SolidBrush brush = new SolidBrush(Color.White);
                using Pen border = new Pen(Color.FromArgb(222, 229, 238), 1f);
                using GraphicsPath path = RoundedRect(bounds, 8);
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(border, path);
            };

            Control lblDollar = new Label
            {
                Text = "$",
                Width = 18,
                Height = 24,
                Left = 12,
                Top = 7,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI Semibold"), 13, FontStyle.Bold),
                ForeColor = Color.FromArgb(105, 120, 141),
                BackColor = Color.Transparent
            };
            _lblRate.AutoSize = true;
            _lblRate.Left = 38;
            _lblRate.Top = 11;
            _lblRate.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Regular);
            _lblRate.ForeColor = Color.FromArgb(91, 109, 133);
            _lblRate.BackColor = Color.Transparent;
            rateBadge.Controls.Add(lblDollar);
            rateBadge.Controls.Add(_lblRate);

            Button btnReceiptHistory = NewHeaderIconButton("Chek tarixi", false);
            btnReceiptHistory.Top = 8;
            btnReceiptHistory.Click += (_, __) =>
            {
                using var form = new ReceiptHistoryForm(_currentUser);
                form.ShowDialog(this);
            };

            Button btnReturn = NewHeaderIconButton("Tovarni qaytarish", true);
            btnReturn.Top = 8;
            btnReturn.Click += (_, __) =>
            {
                using var form = new ReturnForm(_currentUser);
                form.ShowDialog(this);
            };

            var tip = new ToolTip();
            tip.SetToolTip(btnReceiptHistory, "Chek tarixi");
            tip.SetToolTip(btnReturn, "Qaytarib olish");

            header.Controls.Add(lblSub);
            header.Controls.Add(lblDescription);
            header.Controls.Add(rateBadge);
            header.Controls.Add(btnReceiptHistory);
            header.Controls.Add(btnReturn);
            void LayoutHeader()
            {
                bool compact = header.ClientSize.Width < 1200;
                rateBadge.Width = compact ? 184 : 220;
                btnReturn.Width = 184;
                btnReceiptHistory.Width = compact ? 126 : 136;
                header.Height = 82;
                rateBadge.Left = Math.Max(0, header.ClientSize.Width - rateBadge.Width);
                btnReturn.Left = Math.Max(0, rateBadge.Left - 10 - btnReturn.Width);
                btnReceiptHistory.Left = Math.Max(0, btnReturn.Left - 8 - btnReceiptHistory.Width);
                rateBadge.Top = btnReturn.Top = btnReceiptHistory.Top = 8;
                int titleWidth = Math.Max(0, btnReceiptHistory.Left - 18);
                float fontSize = 20;
                using (Font measuringFont = new Font(lblSub.Font.FontFamily, fontSize, FontStyle.Bold))
                {
                    int measuredWidth = TextRenderer.MeasureText(lblSub.Text, measuringFont).Width;
                    if (measuredWidth > titleWidth && measuredWidth > 0)
                    {
                        fontSize = Math.Max(11, (float)Math.Floor(fontSize * titleWidth / measuredWidth));
                    }
                }
                if (Math.Abs(lblSub.Font.Size - fontSize) > 0.01f)
                {
                    Font previous = lblSub.Font;
                    lblSub.Font = new Font(previous.FontFamily, fontSize, FontStyle.Bold);
                    previous.Dispose();
                }
                lblSub.AutoEllipsis = true;
                lblSub.Width = titleWidth;
                lblDescription.Width = titleWidth;
            }
            header.Resize += (s, e) => LayoutHeader();
            LayoutHeader();

            TableLayoutPanel main = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(0, 0, 0, 0)
            };
            main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 47f));
            main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 53f));

            Panel leftCard = BuildLeftCard();
            Panel rightCard = BuildRightCard();
            if (_leftBody != null && _selectedPreviewCard != null)
            {
                _leftBody.Controls.Add(_selectedPreviewCard);
                _applyLeftLayout?.Invoke();
            }

            main.Controls.Add(leftCard, 0, 0);
            main.Controls.Add(rightCard, 1, 0);

            root.Controls.Add(main);
            root.Controls.Add(header);
            Controls.Add(root);
        }

        private Panel BuildLeftCard()
        {
            Panel card = NewCard();
            card.Margin = new Padding(0, 0, 8, 0);

            Panel titleBar = NewBar("Mahsulot qidirish", "\uECAA");
            titleBar.Dock = DockStyle.Top;

            Panel body = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16, 14, 16, 14),
                BackColor = Color.White,
                AutoScroll = true
            };
            _leftBody = body;

            Panel searchWrap = NewInputWrap();
            searchWrap.SetBounds(0, 0, 100, 40);
            searchWrap.Padding = new Padding(40, 8, 12, 8);
            Label searchIcon = new Label
            {
                Text = "\uE721",
                Font = UiTheme.IconFont(16),
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Width = 24,
                Height = 24,
                Left = 8,
                Top = 6,
                ForeColor = Color.FromArgb(130, 147, 171),
                BackColor = Color.Transparent
            };
            _txtSearch.BorderStyle = BorderStyle.None;
            _txtSearch.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 10, FontStyle.Regular);
            _txtSearch.PlaceholderText = "Mahsulot nomini kiriting...";
            _txtSearch.BackColor = Color.White;
            _txtSearch.ForeColor = Color.FromArgb(42, 58, 84);
            _txtSearch.Dock = DockStyle.Fill;
            _txtSearch.TextChanged += (s, e) => FilterProducts();
            searchWrap.Controls.Add(searchIcon);
            searchWrap.Controls.Add(_txtSearch);

            Panel listWrap = new Panel();
            listWrap.Top = 54;
            listWrap.Height = 110;
            listWrap.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            listWrap.BackColor = Color.White;
            listWrap.Padding = Padding.Empty;

            _lstProducts.Dock = DockStyle.Fill;
            _lstProducts.BorderStyle = BorderStyle.None;
            _lstProducts.BackColor = Color.White;
            _lstProducts.DrawMode = DrawMode.OwnerDrawFixed;
            _lstProducts.ItemHeight = 42;
            _lstProducts.IntegralHeight = false;
            _lstProducts.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI Semibold"), 10, FontStyle.Bold);
            _lstProducts.DrawItem += ProductList_DrawItem;
            _lstProducts.SelectedIndexChanged += ProductList_SelectedIndexChanged;
            _lstProducts.MouseWheel += ListProducts_MouseWheel;
            _lstProducts.HandleCreated += (s, e) => HideListScrollbars();
            _lstProducts.Resize += (s, e) => HideListScrollbars();
            listWrap.Controls.Add(_lstProducts);

            Panel divider = new Panel
            {
                Height = 1,
                Left = 0,
                Width = 100,
                Top = 408,
                BackColor = Color.FromArgb(226, 233, 243),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            Label lblQty = new Label
            {
                Text = "Soni:",
                Left = 0,
                Top = 0,
                AutoSize = true,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Regular),
                ForeColor = Color.FromArgb(57, 71, 92)
            };
            Label lblPrice = new Label
            {
                Text = "Sotish narxi (UZS):",
                Left = 0,
                Top = 0,
                AutoSize = true,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Regular),
                ForeColor = Color.FromArgb(57, 71, 92)
            };

            Panel qtyWrap = NewInputWrap();
            qtyWrap.SetBounds(0, 0, 390, 38);
            qtyWrap.Padding = new Padding(10, 8, 10, 8);
            _txtQty.BorderStyle = BorderStyle.None;
            _txtQty.BackColor = Color.White;
            _txtQty.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 10, FontStyle.Regular);
            _txtQty.Text = "1";
            _txtQty.Dock = DockStyle.Fill;
            qtyWrap.Controls.Add(_txtQty);

            Panel priceWrap = NewInputWrap();
            priceWrap.SetBounds(420, 0, 390, 38);
            priceWrap.Padding = new Padding(10, 8, 10, 8);
            _txtPrice.BorderStyle = BorderStyle.None;
            _txtPrice.BackColor = Color.White;
            _txtPrice.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 10, FontStyle.Regular);
            _txtPrice.Dock = DockStyle.Fill;
            priceWrap.Controls.Add(_txtPrice);

            Panel infoWrap = new Panel
            {
                Left = 0,
                Top = 0,
                Width = 810,
                Height = 108
            };
            infoWrap.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using SolidBrush brush = new SolidBrush(Color.FromArgb(246, 248, 251));
                using GraphicsPath path = RoundedRect(infoWrap.ClientRectangle, 8);
                e.Graphics.FillPath(brush, path);
                using Pen border = new Pen(Color.FromArgb(238, 242, 247), 1f);
                e.Graphics.DrawPath(border, path);
            };

            _lblStockText.Text = "Ombordagi qoldiq:";
            _lblStockText.AutoSize = false;
            _lblStockText.Left = 18;
            _lblStockText.Top = 5;
            _lblStockText.Width = 270;
            _lblStockText.Height = 22;
            _lblStockText.TextAlign = ContentAlignment.MiddleLeft;
            _lblStockText.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8.5f, FontStyle.Regular);
            _lblStockText.ForeColor = Color.FromArgb(93, 108, 128);
            _lblStockText.BackColor = Color.Transparent;

            _lblStockValue.AutoSize = false;
            _lblStockValue.Left = infoWrap.Width - 270 - 18;
            _lblStockValue.Top = 5;
            _lblStockValue.Width = 270;
            _lblStockValue.Height = 22;
            _lblStockValue.TextAlign = ContentAlignment.MiddleRight;
            _lblStockValue.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI Semibold"), 8.5f, FontStyle.Bold);
            _lblStockValue.ForeColor = Color.FromArgb(42, 58, 84);
            _lblStockValue.BackColor = Color.Transparent;
            _lblStockValue.Text = "-";

            _lblPurchaseText.Text = "Olingan narx (UZS):";
            _lblPurchaseText.AutoSize = false;
            _lblPurchaseText.Left = 18;
            _lblPurchaseText.Top = 43;
            _lblPurchaseText.Width = 270;
            _lblPurchaseText.Height = 22;
            _lblPurchaseText.TextAlign = ContentAlignment.MiddleLeft;
            _lblPurchaseText.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8.5f, FontStyle.Regular);
            _lblPurchaseText.ForeColor = Color.FromArgb(93, 108, 128);
            _lblPurchaseText.BackColor = Color.Transparent;

            _lblPurchaseValue.AutoSize = false;
            _lblPurchaseValue.Left = infoWrap.Width - 270 - 18;
            _lblPurchaseValue.Top = 43;
            _lblPurchaseValue.Width = 270;
            _lblPurchaseValue.Height = 22;
            _lblPurchaseValue.TextAlign = ContentAlignment.MiddleRight;
            _lblPurchaseValue.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI Semibold"), 8.5f, FontStyle.Bold);
            _lblPurchaseValue.ForeColor = Color.FromArgb(42, 58, 84);
            _lblPurchaseValue.BackColor = Color.Transparent;
            _lblPurchaseValue.Text = "-";

            _lblSuggestedText.Text = "Sotish tavsiyasi (UZS):";
            _lblSuggestedText.AutoSize = false;
            _lblSuggestedText.Left = 18;
            _lblSuggestedText.Top = 78;
            _lblSuggestedText.Width = 270;
            _lblSuggestedText.Height = 22;
            _lblSuggestedText.TextAlign = ContentAlignment.MiddleLeft;
            _lblSuggestedText.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8.5f, FontStyle.Regular);
            _lblSuggestedText.ForeColor = Color.FromArgb(93, 108, 128);
            _lblSuggestedText.BackColor = Color.Transparent;

            _lblSuggestedValue.AutoSize = false;
            _lblSuggestedValue.Left = infoWrap.Width - 270 - 18;
            _lblSuggestedValue.Top = 78;
            _lblSuggestedValue.Width = 270;
            _lblSuggestedValue.Height = 22;
            _lblSuggestedValue.TextAlign = ContentAlignment.MiddleRight;
            _lblSuggestedValue.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI Semibold"), 8.5f, FontStyle.Bold);
            _lblSuggestedValue.ForeColor = Color.FromArgb(22, 128, 92);
            _lblSuggestedValue.BackColor = Color.Transparent;
            _lblSuggestedValue.Text = "-";

            _lblAutoFillTitle.AutoSize = false;
            _lblAutoFillTitle.Height = 24;
            _lblAutoFillTitle.Text = "Tavsiya narxini avtomatik qo'llash";
            _lblAutoFillTitle.TextAlign = ContentAlignment.MiddleLeft;
            _lblAutoFillTitle.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9.5f, FontStyle.Regular);
            _lblAutoFillTitle.ForeColor = Color.FromArgb(42, 58, 84);
            _lblAutoFillTitle.BackColor = Color.Transparent;

            _lblAutoFillState.AutoSize = false;
            _lblAutoFillState.Width = 55;
            _lblAutoFillState.Height = 24;
            _lblAutoFillState.TextAlign = ContentAlignment.MiddleRight;
            _lblAutoFillState.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8.5f, FontStyle.Regular);
            _lblAutoFillState.ForeColor = Color.FromArgb(105, 120, 141);
            _lblAutoFillState.BackColor = Color.Transparent;
            _lblAutoFillState.Visible = false;

            _pnlAutoFillIndicator.Size = new Size(46, 24);
            _pnlAutoFillIndicator.BackColor = Color.Transparent;
            _pnlAutoFillIndicator.Cursor = Cursors.Hand;
            _pnlAutoFillIndicator.TabStop = true;
            _pnlAutoFillIndicator.AccessibleName = "Tavsiya narxini avtomatik qo'llash";
            _pnlAutoFillIndicator.AccessibleRole = AccessibleRole.CheckButton;
            void ToggleAutoFill()
            {
                _autoFillSuggestedPrice = !_autoFillSuggestedPrice;
                UpdateAutoFillBadge();
                if (_autoFillSuggestedPrice)
                {
                    UpdateSelectedInfo();
                }
            }
            _pnlAutoFillIndicator.Click += (_, __) => ToggleAutoFill();
            _lblAutoFillTitle.Cursor = Cursors.Hand;
            _lblAutoFillState.Cursor = Cursors.Hand;
            _lblAutoFillTitle.Click += (_, __) => ToggleAutoFill();
            _lblAutoFillState.Click += (_, __) => ToggleAutoFill();
            _pnlAutoFillIndicator.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
                {
                    ToggleAutoFill();
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                }
            };
            _pnlAutoFillIndicator.Paint += (_, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle track = new Rectangle(1, 2, Math.Max(1, _pnlAutoFillIndicator.Width - 3), Math.Max(1, _pnlAutoFillIndicator.Height - 5));
                using SolidBrush trackBrush = new SolidBrush(_autoFillSuggestedPrice
                    ? Color.FromArgb(93, 95, 239)
                    : Color.FromArgb(199, 207, 220));
                using SolidBrush knobBrush = new SolidBrush(Color.White);
                using GraphicsPath trackPath = RoundedRect(track, track.Height / 2);
                e.Graphics.FillPath(trackBrush, trackPath);
                int knobX = _autoFillSuggestedPrice ? _pnlAutoFillIndicator.Width - 19 : 4;
                e.Graphics.FillEllipse(knobBrush, new Rectangle(knobX, 5, 14, 14));
            };

            infoWrap.Controls.Add(_lblStockText);
            infoWrap.Controls.Add(_lblStockValue);
            infoWrap.Controls.Add(_lblPurchaseText);
            infoWrap.Controls.Add(_lblPurchaseValue);
            infoWrap.Controls.Add(_lblSuggestedText);
            infoWrap.Controls.Add(_lblSuggestedValue);

            Button btnAdd = NewGradientButton("Savatga qo'shish", Color.FromArgb(93, 95, 239), Color.FromArgb(93, 95, 239));
            btnAdd.Tag = "sale-add";
            btnAdd.SetBounds(0, 0, 810, 40);
            btnAdd.Click += AddToBasket_Click;

            Label lblAddHint = new Label
            {
                Text = "Sotish narxini kiriting va mahsulotni savatga qo'shing.",
                AutoSize = false,
                Height = 18,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8, FontStyle.Regular),
                ForeColor = Color.FromArgb(125, 141, 164),
                TextAlign = ContentAlignment.MiddleLeft
            };

            body.Controls.Add(searchWrap);
            body.Controls.Add(listWrap);
            body.Controls.Add(divider);
            body.Controls.Add(lblQty);
            body.Controls.Add(lblPrice);
            body.Controls.Add(qtyWrap);
            body.Controls.Add(priceWrap);
            body.Controls.Add(infoWrap);
            body.Controls.Add(_lblAutoFillTitle);
            body.Controls.Add(_lblAutoFillState);
            body.Controls.Add(_pnlAutoFillIndicator);
            body.Controls.Add(btnAdd);
            body.Controls.Add(lblAddHint);

            Action applyLeftLayout = () =>
            {
                int inset = 20;
                int bodyW = Math.Max(240, body.ClientSize.Width - inset * 2);
                int bodyH = Math.Max(360, body.ClientSize.Height);
                int searchTop = 0;
                int searchH = 40;
                int listTop = searchTop + searchH + 12;
                int listMinH = 72;
                int dividerGap = 8;
                int previewGap = 8;
                int previewH = 44;
                int labelGap = 10;
                int labelH = 18;
                int inputGap = 6;
                int inputH = 38;
                int infoGap = 10;
                int infoH = 108;
                int stateGap = 6;
                int stateH = 24;
                int btnGap = 8;
                int btnH = 44;
                int hintGap = 4;
                int hintH = 18;
                int bottomPad = 2;
                int fixedAfterList =
                    dividerGap + 1 + previewGap + previewH +
                    labelGap + labelH + inputGap + inputH +
                    infoGap + infoH + stateGap + stateH +
                    btnGap + btnH + hintGap + hintH + bottomPad;
                int listH = Math.Max(listMinH, bodyH - listTop - fixedAfterList);

                int searchW = bodyW;
                int searchLeft = inset;
                searchWrap.SetBounds(searchLeft, searchTop, searchW, searchH);
                _txtSearch.Width = Math.Max(120, searchWrap.Width - 48);

                int listW = bodyW;
                int listLeft = inset;
                listWrap.SetBounds(listLeft, listTop, listW, listH);

                int dividerTop = listTop + listH + dividerGap;
                divider.SetBounds(listLeft, dividerTop, listW, 1);

                int previewTop = dividerTop + 1 + previewGap;
                if (_selectedPreviewCard != null)
                {
                    _selectedPreviewCard.SetBounds(inset, previewTop, bodyW, previewH);
                }

                int labelTop = previewTop + previewH + labelGap;
                int half = Math.Max(120, (bodyW - 14) / 2);
                int pairWidth = (half * 2) + 14;
                int pairLeft = inset + (bodyW - pairWidth) / 2;
                lblQty.SetBounds(pairLeft, labelTop, half, labelH);
                lblPrice.SetBounds(pairLeft + half + 14, labelTop, half, labelH);

                int inputTop = labelTop + labelH + inputGap;
                qtyWrap.Left = pairLeft;
                qtyWrap.Width = half;
                qtyWrap.Top = inputTop;
                qtyWrap.Height = inputH;
                priceWrap.Left = pairLeft + half + 14;
                priceWrap.Width = half;
                priceWrap.Top = inputTop;
                priceWrap.Height = inputH;

                int infoWidth = bodyW;
                int infoTop = inputTop + inputH + infoGap;
                infoWrap.Left = inset;
                infoWrap.Top = infoTop;
                infoWrap.Width = infoWidth;
                infoWrap.Height = infoH;
                int infoInset = 12;
                int infoLabelWidth = Math.Min(230, Math.Max(100, infoWidth / 2));
                int infoValueWidth = Math.Max(100, infoWidth - infoInset * 2 - infoLabelWidth);
                _lblStockText.SetBounds(infoInset, 8, infoLabelWidth, 22);
                _lblPurchaseText.SetBounds(infoInset, 43, infoLabelWidth, 22);
                _lblSuggestedText.SetBounds(infoInset, 78, infoLabelWidth, 22);
                _lblStockValue.SetBounds(infoInset + infoLabelWidth, 8, infoValueWidth, 22);
                _lblPurchaseValue.SetBounds(infoInset + infoLabelWidth, 43, infoValueWidth, 22);
                _lblSuggestedValue.SetBounds(infoInset + infoLabelWidth, 78, infoValueWidth, 22);
                int stateTop = infoTop + infoH + stateGap;
                int switchLeft = inset + Math.Max(0, bodyW - _pnlAutoFillIndicator.Width);
                int stateLeft = Math.Max(inset, switchLeft - _lblAutoFillState.Width - 8);
                _lblAutoFillTitle.SetBounds(inset, stateTop, Math.Max(0, stateLeft - inset - 8), stateH);
                _lblAutoFillState.SetBounds(stateLeft, stateTop, _lblAutoFillState.Width, stateH);
                _pnlAutoFillIndicator.SetBounds(switchLeft, stateTop, _pnlAutoFillIndicator.Width, stateH);

                int btnTop = infoTop + infoH + stateGap + stateH + btnGap;
                btnAdd.Left = inset;
                btnAdd.Width = bodyW;
                btnAdd.Top = btnTop;
                btnAdd.Height = btnH;
                lblAddHint.SetBounds(inset, btnTop + btnH + hintGap, bodyW, hintH);

                body.AutoScrollMinSize = new Size(0, btnTop + btnH + hintGap + hintH + bottomPad);
            };
            _applyLeftLayout = applyLeftLayout;
            body.Resize += (s, e) => applyLeftLayout();
            body.SizeChanged += (s, e) => applyLeftLayout();
            applyLeftLayout();
            SetSelectedProductPreview(null);

            card.Controls.Add(body);
            card.Controls.Add(titleBar);
            return card;
        }

        private Panel BuildRightCard()
        {
            Panel card = NewCard();
            card.Margin = new Padding(8, 0, 0, 0);

            Panel titleBar = NewBar("Savatdagi mahsulotlar", "\uE7BF");
            titleBar.Dock = DockStyle.Top;
            _lblBasketCount.Text = "0 ta mahsulot";
            _lblBasketCount.AutoSize = false;
            _lblBasketCount.Size = new Size(92, 22);
            _lblBasketCount.TextAlign = ContentAlignment.MiddleCenter;
            _lblBasketCount.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 7.5f, FontStyle.Regular);
            _lblBasketCount.ForeColor = Color.FromArgb(93, 95, 239);
            _lblBasketCount.BackColor = Color.FromArgb(241, 240, 255);
            titleBar.Controls.Add(_lblBasketCount);
            titleBar.Resize += (_, __) =>
            {
                _lblBasketCount.SetBounds(Math.Max(0, titleBar.ClientSize.Width - _lblBasketCount.Width - 14), 12, 92, 22);
            };

            _rightBody.Dock = DockStyle.Fill;
            _rightBody.BackColor = Color.White;
            _rightBody.Padding = new Padding(16, 14, 16, 16);
            _rightBody.AutoScroll = true;

            _gridBasket.Dock = DockStyle.None;
            _gridBasket.Height = 320;
            _gridBasket.ReadOnly = true;
            _gridBasket.AllowUserToAddRows = false;
            _gridBasket.AllowUserToDeleteRows = false;
            _gridBasket.RowHeadersVisible = false;
            _gridBasket.BorderStyle = BorderStyle.None;
            _gridBasket.BackgroundColor = Color.White;
            _gridBasket.ScrollBars = ScrollBars.Vertical;
            _gridBasket.EnableHeadersVisualStyles = false;
            _gridBasket.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _gridBasket.GridColor = Color.FromArgb(232, 237, 244);
            _gridBasket.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            _gridBasket.ColumnHeadersHeight = 34;
            _gridBasket.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            _gridBasket.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(242, 245, 249);
            _gridBasket.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(113, 128, 150);
            _gridBasket.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(242, 245, 249);
            _gridBasket.ColumnHeadersDefaultCellStyle.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8.5f, FontStyle.Regular);
            _gridBasket.DefaultCellStyle.BackColor = Color.White;
            _gridBasket.DefaultCellStyle.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Regular);
            _gridBasket.DefaultCellStyle.ForeColor = Color.FromArgb(42, 58, 84);
            _gridBasket.DefaultCellStyle.SelectionBackColor = Color.FromArgb(235, 237, 255);
            _gridBasket.DefaultCellStyle.SelectionForeColor = Color.FromArgb(26, 40, 62);
            _gridBasket.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            _gridBasket.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(249, 250, 252);
            _gridBasket.RowTemplate.Height = 36;
            _gridBasket.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _gridBasket.MultiSelect = false;
            _gridBasket.Visible = true;
            _gridBasket.SelectionChanged += (s, e) => UpdateRemoveButtonState();

            _lblEmptyIcon.Text = "\uE7BF";
            _lblEmptyIcon.Font = UiTheme.IconFont(34);
            _lblEmptyIcon.ForeColor = Color.FromArgb(126, 143, 169);
            _lblEmptyIcon.AutoSize = false;
            _lblEmptyIcon.TextAlign = ContentAlignment.MiddleCenter;
            _lblEmptyIcon.Height = 64;
            _lblEmptyIcon.Padding = new Padding(0);
            _lblEmptyIcon.BackColor = Color.FromArgb(244, 246, 250);
            _lblEmptyIcon.Resize += (_, __) =>
            {
                _lblEmptyIcon.Region = new Region(RoundedRect(
                    new Rectangle(0, 0, Math.Max(1, _lblEmptyIcon.Width), Math.Max(1, _lblEmptyIcon.Height)),
                    14));
            };

            _lblEmpty.Text = "Savat bo'sh";
            _lblEmpty.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI Semibold"), 13, FontStyle.Bold);
            _lblEmpty.ForeColor = Color.FromArgb(42, 58, 84);
            _lblEmpty.AutoSize = false;
            _lblEmpty.Height = 30;
            _lblEmpty.TextAlign = ContentAlignment.MiddleCenter;
            _lblEmpty.BackColor = Color.Transparent;

            _lblEmptyHint.Text = "Chap tomondan mahsulot tanlab savatga qo'shing";
            _lblEmptyHint.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8.5f, FontStyle.Regular);
            _lblEmptyHint.ForeColor = Color.FromArgb(113, 128, 150);
            _lblEmptyHint.AutoSize = false;
            _lblEmptyHint.Height = 22;
            _lblEmptyHint.TextAlign = ContentAlignment.MiddleCenter;
            _lblEmptyHint.BackColor = Color.Transparent;

            Panel divider = new Panel
            {
                Height = 1,
                BackColor = Color.FromArgb(232, 237, 244)
            };

            _discountCard.Height = 183;
            _discountCard.Visible = _quickDiscountEnabled;
            _discountCard.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(0, 0, Math.Max(1, _discountCard.Width - 1), Math.Max(1, _discountCard.Height - 1));
                using SolidBrush brush = new SolidBrush(Color.FromArgb(245, 247, 250));
                using GraphicsPath path = RoundedRect(bounds, 8);
                e.Graphics.FillPath(brush, path);
            };

            Label lblDiscountTitle = new Label
            {
                Text = "Tezkor chegirma:",
                AutoSize = true,
                Left = 14,
                Top = 8,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI Semibold"), 9, FontStyle.Bold),
                ForeColor = Color.FromArgb(52, 68, 94),
                BackColor = Color.Transparent
            };

            Panel discountTypeWrap = new Panel { BackColor = Color.FromArgb(232, 237, 245) };
            Panel discountValueWrap = NewInputWrap();
            discountValueWrap.BackColor = Color.White;
            Label discountUnit = new Label
            {
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI Semibold"), 8.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(101, 116, 138),
                BackColor = Color.White,
                AccessibleName = "Chegirma birligi"
            };

            string[] discountLabels = { "Yo'q", "Foiz (%)", "Summa (UZS)" };
            Button[] discountChoices = new Button[discountLabels.Length];
            for (int i = 0; i < discountChoices.Length; i++)
            {
                int index = i;
                Button choice = new Button
                {
                    Text = discountLabels[i],
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8, FontStyle.Regular),
                    Cursor = Cursors.Hand,
                    AccessibleName = discountLabels[i]
                };
                choice.FlatAppearance.BorderSize = 0;
                choice.Click += (s, e) =>
                {
                    _selectedDiscountType = index;
                    UpdateDiscountChoices();
                    if (index == 0)
                    {
                        _activeDiscountType = "None";
                        _activeDiscountValue = 0;
                        _txtDiscountValue.Clear();
                        UpdateBasket();
                    }
                };
                discountChoices[i] = choice;
                discountTypeWrap.Controls.Add(choice);
            }
            void UpdateDiscountChoices()
            {
                for (int i = 0; i < discountChoices.Length; i++)
                {
                    bool selected = i == _selectedDiscountType;
                    discountChoices[i].BackColor = selected ? Color.FromArgb(93, 95, 239) : Color.FromArgb(232, 237, 245);
                    discountChoices[i].ForeColor = selected ? Color.White : Color.FromArgb(101, 116, 138);
                    discountChoices[i].AccessibleDescription = selected ? "Tanlangan" : "Tanlanmagan";
                }
                _txtDiscountValue.Enabled = _selectedDiscountType != 0;
                discountUnit.Text = _selectedDiscountType == 1 ? "%" : _selectedDiscountType == 2 ? "UZS" : string.Empty;
            }
            _updateDiscountChoices = UpdateDiscountChoices;
            UpdateDiscountChoices();

            _txtDiscountValue.BorderStyle = BorderStyle.None;
            _txtDiscountValue.PlaceholderText = "Qiymat kiriting";
            _txtDiscountValue.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8.5f, FontStyle.Regular);
            _txtDiscountValue.BackColor = Color.White;
            _txtDiscountValue.ForeColor = Color.FromArgb(42, 58, 84);
            _txtDiscountValue.Left = 10;
            _txtDiscountValue.Top = 6;

            discountValueWrap.Controls.Add(_txtDiscountValue);
            discountValueWrap.Controls.Add(discountUnit);

            Button btnApplyDiscount = NewGradientButton("Qo'llash", Color.FromArgb(93, 95, 239), Color.FromArgb(93, 95, 239));
            btnApplyDiscount.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8.5f, FontStyle.Regular);
            btnApplyDiscount.Click += (s, e) => ApplyQuickDiscount();

            Button btnResetDiscount = NewGradientButton("Bekor", Color.White, Color.White);
            btnResetDiscount.ForeColor = Color.FromArgb(25, 39, 64);
            btnResetDiscount.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8.5f, FontStyle.Regular);
            btnResetDiscount.Click += (s, e) =>
            {
                _activeDiscountType = "None";
                _activeDiscountValue = 0;
                _selectedDiscountType = 0;
                UpdateDiscountChoices();
                _txtDiscountValue.Text = string.Empty;
                UpdateBasket();
            };

            _discountCard.Controls.Add(lblDiscountTitle);
            _discountCard.Controls.Add(discountTypeWrap);
            _discountCard.Controls.Add(discountValueWrap);
            _discountCard.Controls.Add(btnApplyDiscount);
            _discountCard.Controls.Add(btnResetDiscount);
            _discountCard.Resize += (s, e) =>
            {
                int w = _discountCard.ClientSize.Width;
                int cardPadding = 12;
                int controlW = Math.Max(120, w - (cardPadding * 2));
                int wrapH = 30;
                int btnH = 32;
                int y = 30;

                discountTypeWrap.SetBounds(cardPadding, y, controlW, wrapH);
                y += wrapH + 6;
                discountValueWrap.SetBounds(cardPadding, y, controlW, wrapH);
                y += wrapH + 8;

                for (int i = 0; i < discountChoices.Length; i++)
                {
                    int left = i == 0 ? 0 : controlW * (i == 1 ? 26 : 57) / 100;
                    int right = i == 2 ? controlW : controlW * (i == 0 ? 26 : 57) / 100;
                    discountChoices[i].SetBounds(left, 1, right - left, wrapH - 2);
                }
                discountUnit.SetBounds(Math.Max(12, discountValueWrap.Width - 54), 3, 42, wrapH - 6);
                _txtDiscountValue.SetBounds(12, 7, Math.Max(1, discountUnit.Left - 18), 20);

                int buttonWidth = (controlW - 8) / 2;
                btnApplyDiscount.SetBounds(cardPadding, y, buttonWidth, btnH);
                btnResetDiscount.SetBounds(cardPadding + buttonWidth + 8, y, controlW - buttonWidth - 8, btnH);
            };

            Panel totalCard = new Panel
            {
                Height = 96
            };
            totalCard.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(0, 0, Math.Max(1, totalCard.Width - 1), Math.Max(1, totalCard.Height - 1));
                using SolidBrush brush = new SolidBrush(Color.FromArgb(246, 248, 251));
                using Pen border = new Pen(Color.FromArgb(238, 242, 247), 1f);
                using GraphicsPath path = RoundedRect(bounds, 8);
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(border, path);
            };

            Label lblSubtotalTitle = new Label
            {
                Text = "Jami:",
                AutoSize = true,
                Left = 16,
                Top = 8,
                Height = 22,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(62, 77, 97),
                BackColor = Color.Transparent
            };
            Label lblSummaryDiscountTitle = new Label
            {
                Text = "Chegirma:",
                AutoSize = true,
                Left = 16,
                Top = 42,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(113, 128, 150),
                BackColor = Color.Transparent
            };

            _lblSubtotal.Text = "0 UZS";
            _lblSubtotal.AutoSize = false;
            _lblSubtotal.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8.5f, FontStyle.Regular);
            _lblSubtotal.ForeColor = Color.FromArgb(62, 77, 97);
            _lblSubtotal.Top = 8;
            _lblSubtotal.Height = 22;
            _lblSubtotal.TextAlign = ContentAlignment.MiddleRight;
            _lblSubtotal.BackColor = Color.Transparent;

            _lblDiscountSummary.Text = "0 UZS";
            _lblDiscountSummary.AutoSize = false;
            _lblDiscountSummary.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8.5f, FontStyle.Regular);
            _lblDiscountSummary.ForeColor = Color.FromArgb(113, 128, 150);
            _lblDiscountSummary.Top = 42;
            _lblDiscountSummary.Height = 22;
            _lblDiscountSummary.TextAlign = ContentAlignment.MiddleRight;
            _lblDiscountSummary.BackColor = Color.Transparent;

            Label lblTotalTitle = new Label
            {
                Text = "To'lov:",
                AutoSize = true,
                Left = 16,
                Top = 76,
                Height = 22,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI Semibold"), 10, FontStyle.Bold),
                ForeColor = Color.FromArgb(62, 77, 97),
                BackColor = Color.Transparent
            };
            _lblTotal.Text = "0 UZS";
            _lblTotal.AutoSize = false;
            _lblTotal.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI Semibold"), 13, FontStyle.Bold);
            _lblTotal.ForeColor = Color.FromArgb(25, 137, 101);
            _lblTotal.Top = 76;
            _lblTotal.Height = 24;
            _lblTotal.TextAlign = ContentAlignment.MiddleRight;
            _lblTotal.BackColor = Color.Transparent;
            totalCard.Controls.Add(lblSubtotalTitle);
            totalCard.Controls.Add(lblSummaryDiscountTitle);
            totalCard.Controls.Add(_lblSubtotal);
            totalCard.Controls.Add(_lblDiscountSummary);
            totalCard.Controls.Add(lblTotalTitle);
            totalCard.Controls.Add(_lblTotal);
            totalCard.Resize += (s, e) =>
            {
                int valueLeft = 100;
                int valueWidth = Math.Max(120, totalCard.Width - valueLeft - 16);
                _lblSubtotal.Left = valueLeft;
                _lblSubtotal.Width = valueWidth;
                lblSummaryDiscountTitle.Left = 16;
                _lblDiscountSummary.Left = valueLeft;
                _lblDiscountSummary.Width = valueWidth;
                _lblTotal.Left = valueLeft;
                _lblTotal.Width = valueWidth;
            };

            Button btnComplete = NewGradientButton("Sotuvni yakunlash", Color.FromArgb(93, 95, 239), Color.FromArgb(93, 95, 239));
            btnComplete.Height = 40;
            btnComplete.Click += CompleteSale_Click;

            _btnRemoveSelected = NewGradientButton("Tanlanganni o'chirish", Color.FromArgb(242, 245, 249), Color.FromArgb(242, 245, 249));
            _btnRemoveSelected.Height = 36;
            _btnRemoveSelected.ForeColor = Color.FromArgb(105, 120, 141);
            _btnRemoveSelected.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8.5f, FontStyle.Regular);
            _btnRemoveSelected.Enabled = false;
            _btnRemoveSelected.Click += RemoveSelectedBasketItem_Click;

            _selectedPreviewCard = new Panel
            {
                Height = 44,
                BackColor = Color.White
            };
            _selectedPreviewCard.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using Pen border = new Pen(Color.FromArgb(232, 237, 244), 1f);
                e.Graphics.DrawLine(border, 0, _selectedPreviewCard.Height - 1, _selectedPreviewCard.Width, _selectedPreviewCard.Height - 1);
            };

            _picSelectedProductPreview.BackColor = Color.FromArgb(242, 245, 249);
            _picSelectedProductPreview.BorderStyle = BorderStyle.None;
            _picSelectedProductPreview.SizeMode = PictureBoxSizeMode.Zoom;
            _picSelectedProductPreview.Cursor = Cursors.Default;
            _picSelectedProductPreview.Click += SelectedProductPreview_Click;

            _lblSelectedProductName.AutoSize = false;
            _lblSelectedProductName.AutoEllipsis = true;
            _lblSelectedProductName.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI Semibold"), 9, FontStyle.Bold);
            _lblSelectedProductName.ForeColor = Color.FromArgb(25, 39, 64);
            _lblSelectedProductName.Click += SelectedProductPreview_Click;
            _lblSelectedProductPreviewHint.AutoSize = false;
            _lblSelectedProductPreviewHint.AutoEllipsis = true;
            _lblSelectedProductPreviewHint.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8, FontStyle.Regular);
            _lblSelectedProductPreviewHint.ForeColor = Color.FromArgb(93, 95, 239);
            _lblSelectedProductPreviewHint.BackColor = Color.White;
            _lblSelectedProductPreviewHint.TextAlign = ContentAlignment.MiddleLeft;
            _lblSelectedProductPreviewHint.Text = "Mahsulot tanlang";
            _lblSelectedProductPreviewHint.Cursor = Cursors.Default;
            _lblSelectedProductPreviewHint.Click += SelectedProductPreview_Click;

            _selectedPreviewCard.Controls.Add(_picSelectedProductPreview);
            _selectedPreviewCard.Controls.Add(_lblSelectedProductName);
            _selectedPreviewCard.Controls.Add(_lblSelectedProductPreviewHint);
            _selectedPreviewCard.Resize += (s, e) =>
            {
                _picSelectedProductPreview.SetBounds(0, 5, 34, 34);
                _lblSelectedProductName.SetBounds(44, 2, Math.Max(80, _selectedPreviewCard.Width - 44), 20);
                _lblSelectedProductPreviewHint.SetBounds(44, 22, Math.Max(80, _selectedPreviewCard.Width - 44), 20);
            };

            _rightBody.Controls.Add(_gridBasket);
            _rightBody.Controls.Add(_lblEmpty);
            _rightBody.Controls.Add(_lblEmptyIcon);
            _rightBody.Controls.Add(_lblEmptyHint);
            _rightBody.Controls.Add(divider);
            _rightBody.Controls.Add(_discountCard);
            _rightBody.Controls.Add(_btnRemoveSelected);
            _rightBody.Controls.Add(totalCard);
            _rightBody.Controls.Add(btnComplete);

            Action applyRightLayout = () =>
            {
                int inset = 20;
                int w = Math.Max(360, _rightBody.ClientSize.Width - inset * 2);
                int h = Math.Max(360, _rightBody.ClientSize.Height);

                int btnH = 44;
                int totalH = 112;
                int removeH = 36;
                int discountH = _discountCard.Visible ? _discountCard.Height : 0;
                int gap = 10;
                int bottomPad = 4;
                int dividerTop;

                if (_discountCard.Visible)
                {
                    int pairGap = 10;
                    int colW = Math.Max(180, (w - pairGap) / 2);
                    int leftX = inset;
                    int rightX = inset + w - colW;

                    int rightStackH = totalH + gap + btnH;
                    int blockH = Math.Max(discountH, rightStackH);
                    int layoutHeight = Math.Max(h, blockH + removeH + 150 + gap);
                    int blockTop = layoutHeight - bottomPad - blockH;

                    int removeTop = blockTop - gap - removeH;
                    _btnRemoveSelected.SetBounds(inset, removeTop, w, removeH);

                    _discountCard.SetBounds(leftX, blockTop, colW, discountH);
                    totalCard.SetBounds(rightX, blockTop, colW, totalH);
                    btnComplete.SetBounds(rightX, totalCard.Bottom + gap, colW, btnH);

                    dividerTop = removeTop - 10;
                }
                else
                {
                    int blockH = totalH + gap + btnH;
                    int layoutHeight = Math.Max(h, blockH + removeH + 160 + gap);
                    int blockTop = layoutHeight - bottomPad - blockH;
                    btnComplete.SetBounds(inset, blockTop + totalH + gap, w, btnH);

                    totalCard.SetBounds(inset, blockTop, w, totalH);

                    int removeTop = blockTop - gap - removeH;
                    _btnRemoveSelected.SetBounds(inset, removeTop, w, removeH);
                    dividerTop = removeTop - 10;
                }

                divider.SetBounds(inset, dividerTop, w, 1);

                int contentBottom = dividerTop - 10;
                int contentHeight = Math.Max(140, contentBottom);
                _gridBasket.SetBounds(inset, 0, w, contentHeight);

                int emptyGroupHeight = 64 + 8 + 30 + 2 + 22;
                int emptyIconTop = 34 + Math.Max(12, (contentHeight - 34 - emptyGroupHeight) / 2);
                _lblEmptyIcon.SetBounds(inset + (w - 64) / 2, emptyIconTop, 64, 64);
                _lblEmpty.SetBounds(inset, _lblEmptyIcon.Bottom + 8, w, 30);
                _lblEmptyHint.SetBounds(inset, _lblEmpty.Bottom + 2, w, 22);
                _rightBody.AutoScrollMinSize = new Size(0, Math.Max(h, dividerTop + bottomPad));
            };
            _applyRightLayout = applyRightLayout;
            _rightBody.Resize += (s, e) => applyRightLayout();
            _rightBody.SizeChanged += (s, e) => applyRightLayout();
            applyRightLayout();

            card.Controls.Add(_rightBody);
            card.Controls.Add(titleBar);
            return card;
        }

        private void LoadInitialData()
        {
            ReloadPricingSettings();
            _allProducts = _productService.GetAll()
                .Where(p => p.QuantityUSD > 0.000001)
                .ToList();
            _productNameById.Clear();
            foreach (Product product in _allProducts)
            {
                _productNameById[product.Id] = product.Name;
            }
            _lstProducts.DataSource = _allProducts;
            _lstProducts.DisplayMember = "Name";

            try
            {
                _usdRate = _saleService.GetCurrentRate();
            }
            catch
            {
                _usdRate = 12500;
            }
            _lblRate.Text = $"1 USD = {_usdRate.ToString("N0", CultureInfo.InvariantCulture)} UZS";
            UpdateBasket();
        }

        private void ReloadPricingSettings()
        {
            try
            {
                var pricing = _pricingSettingsService.Get(_currentUser);
                _suggestedMarkupPercent = pricing.SuggestedMarkupPercent;
                _autoFillSuggestedPrice = pricing.AutoFillSuggestedPrice;
                ApplyQuickDiscountMode(pricing.QuickDiscountEnabled);
                UpdateAutoFillBadge();
            }
            catch
            {
                _suggestedMarkupPercent = 20;
                _autoFillSuggestedPrice = true;
                ApplyQuickDiscountMode(true);
                UpdateAutoFillBadge();
            }
        }

        private void ApplyQuickDiscountMode(bool enabled)
        {
            _quickDiscountEnabled = enabled;
            _discountCard.Visible = enabled;

            if (!enabled)
            {
                _activeDiscountType = "None";
                _activeDiscountValue = 0;
                _selectedDiscountType = 0;
                _txtDiscountValue.Clear();
                _updateDiscountChoices?.Invoke();
            }

            _applyRightLayout?.Invoke();
            _rightBody.PerformLayout();
            _rightBody.Invalidate();
        }

        private void UpdateAutoFillBadge()
        {
            _lblAutoFillState.Visible = true;
            _lblAutoFillState.Text = _autoFillSuggestedPrice ? "Yoniq" : "O'chiq";
            _lblAutoFillState.ForeColor = _autoFillSuggestedPrice
                ? Color.FromArgb(93, 95, 239)
                : Color.FromArgb(105, 120, 141);
            _lblAutoFillState.BackColor = Color.Transparent;
            _pnlAutoFillIndicator.Invalidate();
        }

        private void FilterProducts()
        {
            string search = _txtSearch.Text.Trim().ToLowerInvariant();
            List<Product> result = _allProducts.Where(p => p.Name.ToLowerInvariant().Contains(search)).ToList();
            _lstProducts.DataSource = null;
            _lstProducts.DataSource = result;
            _lstProducts.DisplayMember = "Name";
            HideListScrollbars();
        }

        private void ProductList_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (_lstProducts.SelectedItem is Product p)
            {
                _selectedProduct = p;
                if (!_autoFillSuggestedPrice)
                {
                    _txtPrice.Clear();
                }
                UpdateSelectedInfo();
            }
        }

        private void ProductList_DrawItem(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= _lstProducts.Items.Count)
            {
                return;
            }

            using (SolidBrush rowBg = new SolidBrush(_lstProducts.BackColor))
            {
                e.Graphics.FillRectangle(rowBg, e.Bounds);
            }

            Product product = (Product)_lstProducts.Items[e.Index];
            Rectangle rect = e.Bounds;
            bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Color rowColor = isSelected ? Color.FromArgb(241, 240, 255) : Color.White;
            using (SolidBrush bg = new SolidBrush(rowColor))
            {
                e.Graphics.FillRectangle(bg, rect);
            }
            if (isSelected)
            {
                Rectangle selectedBounds = new Rectangle(rect.X + 2, rect.Y + 1, Math.Max(1, rect.Width - 5), Math.Max(1, rect.Height - 3));
                using Pen selectedBorder = new Pen(Color.FromArgb(93, 95, 239), 1f);
                using GraphicsPath selectedPath = RoundedRect(selectedBounds, 8);
                e.Graphics.DrawPath(selectedBorder, selectedPath);
                using Pen checkPen = new Pen(Color.FromArgb(93, 95, 239), 1.8f)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round,
                    LineJoin = LineJoin.Round
                };
                e.Graphics.DrawLines(checkPen, new[]
                {
                    new Point(rect.X + 16, rect.Y + rect.Height / 2),
                    new Point(rect.X + 20, rect.Y + rect.Height / 2 + 4),
                    new Point(rect.X + 28, rect.Y + rect.Height / 2 - 5)
                });
            }
            else
            {
                using Pen rowLine = new Pen(Color.FromArgb(232, 237, 244), 1f);
                e.Graphics.DrawLine(rowLine, rect.Left + 4, rect.Bottom - 1, rect.Right - 4, rect.Bottom - 1);
            }

            using (SolidBrush nameBrush = new SolidBrush(Color.FromArgb(42, 58, 84)))
            using (Font nameFont = new Font(
                SantexnikaSRM.Utils.UiTheme.ResolveFontFamily(isSelected ? "Segoe UI Semibold" : "Segoe UI"),
                isSelected ? 10f : 9.5f,
                isSelected ? FontStyle.Bold : FontStyle.Regular))
            {
                int nameLeft = rect.X + (isSelected ? 42 : 12);
                Rectangle nameBounds = new Rectangle(nameLeft, rect.Y, Math.Max(60, rect.Right - 104 - nameLeft), rect.Height);
                TextRenderer.DrawText(
                    e.Graphics,
                    product.Name,
                    nameFont,
                    nameBounds,
                    nameBrush.Color,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }

            string qtyText = $"{FormatQuantity(product.QuantityUSD)} dona";
            using Font qtyFont = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8, FontStyle.Regular);
            Size qtySize = TextRenderer.MeasureText(qtyText, qtyFont);
            Rectangle badge = new Rectangle(rect.Right - qtySize.Width - 20, rect.Y + (rect.Height - 24) / 2, qtySize.Width + 12, 24);
            Color badgeColor = product.QuantityUSD <= 10 ? Color.FromArgb(255, 246, 232) : Color.FromArgb(246, 248, 251);
            Color badgeTextColor = product.QuantityUSD <= 10 ? Color.FromArgb(166, 105, 24) : Color.FromArgb(105, 120, 141);

            using (SolidBrush b = new SolidBrush(badgeColor))
            using (GraphicsPath bp = RoundedRect(badge, 6))
            {
                e.Graphics.FillPath(b, bp);
            }
            TextRenderer.DrawText(
                e.Graphics,
                qtyText,
                qtyFont,
                badge,
                badgeTextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        }

        private void AddToBasket_Click(object? sender, EventArgs e)
        {
            if (_selectedProduct == null)
            {
                MessageBox.Show("Mahsulotni tanlang.", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!double.TryParse(_txtQty.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double qty) || qty <= 0)
            {
                MessageBox.Show("Miqdor musbat son bo'lishi kerak.", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (!double.TryParse(_txtPrice.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double price) || price <= 0)
            {
                MessageBox.Show("Narx musbat son bo'lishi kerak.", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            double minSellPriceUzs = _selectedProduct.PurchasePriceUZS;
            if (price < minSellPriceUzs)
            {
                MessageBox.Show($"Sotish narxi olingan narxdan past bo'lmasligi kerak.\nMinimal narx: {minSellPriceUzs:N0} UZS", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            double reservedQty = _basketItems.Where(x => x.ProductId == _selectedProduct.Id).Sum(x => x.Quantity);
            if (reservedQty + qty > _selectedProduct.QuantityUSD)
            {
                MessageBox.Show("Omborda buncha mahsulot yo'q.", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _basketItems.Add(new SaleItem
            {
                ProductId = _selectedProduct.Id,
                Quantity = qty,
                SellPriceUZS = price
            });

            _txtSearch.Clear();
            _txtQty.Text = "1";
            _txtPrice.Clear();
            UpdateSelectedInfo();
            UpdateBasket();
        }

        private void CompleteSale_Click(object? sender, EventArgs e)
        {
            if (_basketItems.Count == 0)
            {
                MessageBox.Show("Savat bo'sh.", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using PaymentTypeForm paymentForm = new PaymentTypeForm();
                if (paymentForm.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                bool isDebt = string.Equals(paymentForm.SelectedPaymentType, "Nasiya (Qarz)", StringComparison.OrdinalIgnoreCase);
                using SaleCustomerForm customerForm = new SaleCustomerForm(_customerService.GetAll(), customerRequired: isDebt, debtMode: isDebt);
                if (customerForm.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                var discountedItems = BuildDiscountedSaleItems(out double subtotal, out double appliedDiscount, out double finalTotal);
                SaleReceipt? receipt = null;
                int saleId = _saleService.CreateSale(
                    new Sale
                    {
                        Date = DateTime.Now,
                        Items = discountedItems,
                        SubtotalUZS = subtotal,
                        DiscountType = _activeDiscountType,
                        DiscountValue = _activeDiscountValue,
                        DiscountUZS = appliedDiscount,
                        TotalUZS = finalTotal
                    },
                    _currentUser,
                    (connection, transaction, createdSaleId) =>
                    {
                        int? customerId = customerForm.SelectedCustomerId;
                        if (customerId == null && !string.IsNullOrWhiteSpace(customerForm.NewCustomerName))
                        {
                            customerId = _customerService.FindOrCreate(
                                connection,
                                transaction,
                                customerForm.NewCustomerName,
                                customerForm.NewCustomerPhone,
                                customerForm.NewCustomerNote);
                        }

                        if (customerId.HasValue)
                        {
                            _customerService.AttachCustomerToSale(connection, transaction, createdSaleId, customerId.Value);
                        }

                        if (isDebt)
                        {
                            _debtService.CreateDebtForSale(
                                connection,
                                transaction,
                                createdSaleId,
                                customerId ?? 0,
                                customerForm.InitialPaymentUZS,
                                customerForm.DueDate,
                                _currentUser);
                        }

                        receipt = _receiptService.CreateAndSave(connection, transaction, createdSaleId, paymentForm.SelectedPaymentType, _currentUser);
                    });

                if (receipt == null)
                {
                    throw new Exception("Chek yaratilmadi. Amal bekor qilindi.");
                }

                using (SaleSuccessForm successForm = new SaleSuccessForm())
                {
                    successForm.ShowDialog(this);
                }

                using ReceiptForm preview = new ReceiptForm(receipt, _currentUser);
                preview.ShowDialog(this);
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Xatolik yuz berdi: {ex.Message}", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateBasket()
        {
            var discountedItems = BuildDiscountedSaleItems(out double subtotal, out double appliedDiscount, out double finalTotal);
            var rows = discountedItems.Select((x, index) => new BasketGridRow
            {
                BasketIndex = index,
                Nomi = _productNameById.TryGetValue(x.ProductId, out string? name) ? name : $"Noma'lum mahsulot #{x.ProductId}",
                Soni = x.Quantity,
                Narxi = x.SellPriceUZS,
                Chegirma = x.DiscountUZS,
                Jami = x.Quantity * x.SellPriceUZS
            }).ToList();

            _gridBasket.DataSource = null;
            _gridBasket.DataSource = rows;
            if (_gridBasket.Columns.Count > 0)
            {
                if (_gridBasket.Columns["BasketIndex"] != null)
                {
                    _gridBasket.Columns["BasketIndex"].Visible = false;
                }

                if (_gridBasket.Columns["Nomi"] != null)
                {
                    _gridBasket.Columns["Nomi"].HeaderText = "Mahsulot";
                    _gridBasket.Columns["Nomi"].FillWeight = 42;
                    _gridBasket.Columns["Nomi"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
                    _gridBasket.Columns["Nomi"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleLeft;
                }

                if (_gridBasket.Columns["Soni"] != null)
                {
                    _gridBasket.Columns["Soni"].HeaderText = "Soni";
                    _gridBasket.Columns["Soni"].DefaultCellStyle.Format = "#,##0.##";
                    _gridBasket.Columns["Soni"].FillWeight = 13;
                    _gridBasket.Columns["Soni"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
                    _gridBasket.Columns["Soni"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                }

                if (_gridBasket.Columns["Narxi"] != null)
                {
                    _gridBasket.Columns["Narxi"].HeaderText = "Narxi";
                    _gridBasket.Columns["Narxi"].DefaultCellStyle.Format = "N0";
                    _gridBasket.Columns["Narxi"].FillWeight = 18;
                    _gridBasket.Columns["Narxi"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    _gridBasket.Columns["Narxi"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }

                if (_gridBasket.Columns["Chegirma"] != null)
                {
                    _gridBasket.Columns["Chegirma"].HeaderText = "Chegirma";
                    _gridBasket.Columns["Chegirma"].DefaultCellStyle.Format = "N0";
                    _gridBasket.Columns["Chegirma"].FillWeight = 15;
                    _gridBasket.Columns["Chegirma"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    _gridBasket.Columns["Chegirma"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                    _gridBasket.Columns["Chegirma"].Visible = appliedDiscount > 0.0001;
                }

                if (_gridBasket.Columns["Jami"] != null)
                {
                    _gridBasket.Columns["Jami"].HeaderText = "Jami";
                    _gridBasket.Columns["Jami"].DefaultCellStyle.Format = "N0";
                    _gridBasket.Columns["Jami"].FillWeight = 20;
                    _gridBasket.Columns["Jami"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    _gridBasket.Columns["Jami"].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }

                foreach (DataGridViewColumn column in _gridBasket.Columns)
                {
                    column.SortMode = DataGridViewColumnSortMode.NotSortable;
                    column.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
                }
            }
            _gridBasket.Visible = true;
            _lblEmpty.Visible = rows.Count == 0;
            _lblEmptyIcon.Visible = rows.Count == 0;
            _lblEmptyHint.Visible = rows.Count == 0;
            if (rows.Count == 0)
            {
                _lblEmptyIcon.BringToFront();
                _lblEmpty.BringToFront();
                _lblEmptyHint.BringToFront();
            }
            UpdateRemoveButtonState();

            _lblBasketCount.Text = $"{rows.Count} ta mahsulot";
            _lblSubtotal.Text = $"{subtotal:N0} UZS";
            _lblDiscountSummary.Text = $"{appliedDiscount:N0} UZS";
            _lblTotal.Text = $"{finalTotal:N0} UZS";
        }

        private void RemoveSelectedBasketItem_Click(object? sender, EventArgs e)
        {
            if (_basketItems.Count == 0)
            {
                MessageBox.Show("Savat bo'sh.", "Diqqat", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (_gridBasket.SelectedRows.Count == 0)
            {
                MessageBox.Show("O'chirish uchun savatdan bitta tovarni tanlang.", "Diqqat", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DataGridViewRow selectedRow = _gridBasket.SelectedRows[0];
            BasketGridRow? row = selectedRow.DataBoundItem as BasketGridRow;
            int basketIndex = row?.BasketIndex ?? selectedRow.Index;
            if (basketIndex < 0 || basketIndex >= _basketItems.Count)
            {
                MessageBox.Show("Tanlangan qatorni aniqlab bo'lmadi. Qaytadan urinib ko'ring.", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SaleItem selectedItem = _basketItems[basketIndex];
            string productName = _productNameById.TryGetValue(selectedItem.ProductId, out string? name)
                ? name
                : $"Noma'lum mahsulot #{selectedItem.ProductId}";

            DialogResult confirm = MessageBox.Show(
                $"Siz xaqiqatda korzinkadan \"{productName}\" tovarini olib tashlashni xoxlaysizmi?",
                "Tasdiqlash",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes)
            {
                return;
            }

            _basketItems.RemoveAt(basketIndex);
            UpdateBasket();
        }

        private void UpdateRemoveButtonState()
        {
            _btnRemoveSelected.Enabled = _basketItems.Count > 0
                && _gridBasket.Visible
                && _gridBasket.SelectedRows.Count > 0;
        }

        private void ApplyQuickDiscount()
        {
            if (!_quickDiscountEnabled)
            {
                _activeDiscountType = "None";
                _activeDiscountValue = 0;
                UpdateBasket();
                return;
            }

            if (_basketItems.Count == 0)
            {
                MessageBox.Show("Avval savatga mahsulot qo'shing.", "Diqqat", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (_selectedDiscountType == 0)
            {
                _activeDiscountType = "None";
                _activeDiscountValue = 0;
                UpdateBasket();
                return;
            }

            if (!double.TryParse(_txtDiscountValue.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double value) || value <= 0)
            {
                MessageBox.Show("Chegirma qiymati musbat son bo'lishi kerak.", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_selectedDiscountType == 1 && value > 100)
            {
                MessageBox.Show("Foizli chegirma 100% dan katta bo'lmasligi kerak.", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            _activeDiscountType = _selectedDiscountType == 1 ? "Percent" : "Amount";
            _activeDiscountValue = value;

            var discountedItems = BuildDiscountedSaleItems(out _, out double appliedDiscount, out _);
            double requestedDiscount = _activeDiscountType == "Percent"
                ? _basketItems.Sum(x => x.Quantity * x.SellPriceUZS) * (_activeDiscountValue / 100.0)
                : _activeDiscountValue;
            if (appliedDiscount + 0.5 < requestedDiscount)
            {
                MessageBox.Show("Chegirma avtomatik cheklab qo'llandi. Sabab: ayrim tovarlar tannarxdan pastga tushmasligi kerak.", "Diqqat", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            UpdateBasket();
        }

        private List<SaleItem> BuildDiscountedSaleItems(out double subtotal, out double appliedDiscount, out double finalTotal)
        {
            subtotal = _basketItems.Sum(x => x.Quantity * x.SellPriceUZS);
            appliedDiscount = 0;
            finalTotal = subtotal;

            List<SaleItem> result = _basketItems
                .Select(x => new SaleItem
                {
                    ProductId = x.ProductId,
                    Quantity = x.Quantity,
                    SellPriceUZS = x.SellPriceUZS,
                    DiscountUZS = 0
                })
                .ToList();

            if (subtotal <= 0 || _activeDiscountType == "None" || _activeDiscountValue <= 0)
            {
                return result;
            }

            if (!_quickDiscountEnabled)
            {
                return result;
            }

            double requestedDiscount = _activeDiscountType == "Percent"
                ? subtotal * (_activeDiscountValue / 100.0)
                : _activeDiscountValue;
            requestedDiscount = Math.Min(requestedDiscount, subtotal);

            int count = result.Count;
            double[] lineTotals = new double[count];
            double[] capacities = new double[count];
            for (int i = 0; i < count; i++)
            {
                SaleItem line = result[i];
                Product? product = _allProducts.FirstOrDefault(p => p.Id == line.ProductId);
                double purchaseUnitUzs = product?.PurchasePriceUZS ?? 0;
                double lineTotal = line.Quantity * line.SellPriceUZS;
                double minLineTotal = line.Quantity * purchaseUnitUzs;
                lineTotals[i] = lineTotal;
                capacities[i] = Math.Max(0, lineTotal - minLineTotal);
            }

            double maxDiscount = capacities.Sum();
            double targetDiscount = Math.Min(requestedDiscount, maxDiscount);
            if (targetDiscount <= 0)
            {
                return result;
            }

            double[] alloc = new double[count];
            for (int i = 0; i < count; i++)
            {
                if (lineTotals[i] <= 0)
                {
                    continue;
                }

                alloc[i] = targetDiscount * (lineTotals[i] / subtotal);
                if (alloc[i] > capacities[i])
                {
                    alloc[i] = capacities[i];
                }
            }

            double remaining = targetDiscount - alloc.Sum();
            int safeGuard = 0;
            while (remaining > 0.5 && safeGuard < 20)
            {
                safeGuard++;
                double remainCapacity = 0;
                for (int i = 0; i < count; i++)
                {
                    remainCapacity += Math.Max(0, capacities[i] - alloc[i]);
                }

                if (remainCapacity <= 0.0001)
                {
                    break;
                }

                for (int i = 0; i < count; i++)
                {
                    double free = Math.Max(0, capacities[i] - alloc[i]);
                    if (free <= 0)
                    {
                        continue;
                    }

                    double add = Math.Min(free, remaining * (free / remainCapacity));
                    alloc[i] += add;
                }

                remaining = targetDiscount - alloc.Sum();
            }

            long[] rounded = alloc.Select(x => (long)Math.Round(x, MidpointRounding.AwayFromZero)).ToArray();
            long roundedTotal = rounded.Sum();
            long targetRounded = (long)Math.Round(targetDiscount, MidpointRounding.AwayFromZero);
            long diff = targetRounded - roundedTotal;
            if (diff != 0)
            {
                int sign = diff > 0 ? 1 : -1;
                diff = Math.Abs(diff);
                for (int i = 0; i < count && diff > 0; i++)
                {
                    if (sign > 0 && rounded[i] + 1 <= capacities[i] + 0.0001)
                    {
                        rounded[i] += 1;
                        diff--;
                    }
                    else if (sign < 0 && rounded[i] > 0)
                    {
                        rounded[i] -= 1;
                        diff--;
                    }
                }
            }

            for (int i = 0; i < count; i++)
            {
                double lineTotal = lineTotals[i];
                double lineDiscount = rounded[i];
                double finalLineTotal = Math.Max(0.01, lineTotal - lineDiscount);
                result[i].DiscountUZS = lineDiscount;
                result[i].SellPriceUZS = result[i].Quantity > 0
                    ? finalLineTotal / result[i].Quantity
                    : result[i].SellPriceUZS;
            }

            appliedDiscount = result.Sum(x => x.DiscountUZS);
            finalTotal = Math.Max(0, subtotal - appliedDiscount);
            return result;
        }

        private void UpdateSelectedInfo()
        {
            if (_selectedProduct == null)
            {
                _lblStockValue.Text = "-";
                _lblPurchaseValue.Text = "-";
                _lblSuggestedValue.Text = "-";
                SetSelectedProductPreview(null);
                return;
            }

            _lblStockValue.Text = $"{FormatQuantity(_selectedProduct.QuantityUSD)} dona";
            double purchaseUzs = _selectedProduct.PurchasePriceUZS;
            _lblPurchaseValue.Text = $"{purchaseUzs:N0} UZS";

            double suggestedUzs = Math.Ceiling(purchaseUzs * (1 + (_suggestedMarkupPercent / 100.0)));
            _lblSuggestedValue.Text = $"{suggestedUzs:N0} UZS ({_suggestedMarkupPercent:0.##}%)";

            if (_autoFillSuggestedPrice)
            {
                _txtPrice.Text = suggestedUzs.ToString(CultureInfo.CurrentCulture);
            }

            SetSelectedProductPreview(_selectedProduct);
        }

        private void SetSelectedProductPreview(Product? product)
        {
            _picSelectedProductPreview.Image = null;

            if (product == null)
            {
                _picSelectedProductPreview.Image = BrandingAssets.TryLoadAssetImage("tile-products.png");
                _lblSelectedProductName.Text = "Mahsulot tanlang";
                _lblSelectedProductPreviewHint.Text = string.Empty;
                _picSelectedProductPreview.Cursor = Cursors.Default;
                _lblSelectedProductName.Cursor = Cursors.Default;
                _lblSelectedProductPreviewHint.Cursor = Cursors.Default;
                return;
            }

            Image? preview = ProductImageStore.TryLoadPreview(product.ImagePath, 220, 220);
            if (preview == null)
            {
                _picSelectedProductPreview.Image = BrandingAssets.TryLoadAssetImage("tile-products.png");
                _lblSelectedProductName.Text = product.Name;
                _lblSelectedProductPreviewHint.Text = "Rasm biriktirilmagan";
                _picSelectedProductPreview.Cursor = Cursors.Default;
                _lblSelectedProductName.Cursor = Cursors.Default;
                _lblSelectedProductPreviewHint.Cursor = Cursors.Default;
                return;
            }

            _picSelectedProductPreview.Image = preview;
            _picSelectedProductPreview.Cursor = Cursors.Hand;
            _lblSelectedProductName.Cursor = Cursors.Hand;
            _lblSelectedProductPreviewHint.Cursor = Cursors.Hand;
            _lblSelectedProductName.Text = product.Name;
            _lblSelectedProductPreviewHint.Text = "Rasmni kattalashtirish";
        }

        private void SelectedProductPreview_Click(object? sender, EventArgs e)
        {
            if (_selectedProduct == null || string.IsNullOrWhiteSpace(_selectedProduct.ImagePath))
            {
                MessageBox.Show("Tanlangan mahsulot uchun rasm topilmadi.", "Ma'lumot", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Image? fullImage = ProductImageStore.TryLoadPreview(_selectedProduct.ImagePath, 1600, 1600);
            if (fullImage == null)
            {
                MessageBox.Show("Tanlangan mahsulot uchun rasm topilmadi.", "Ma'lumot", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Image zoomImage;
            try
            {
                zoomImage = new Bitmap(fullImage);
            }
            catch
            {
                return;
            }

            using (Form viewer = new Form())
            {
                viewer.Text = $"{_selectedProduct.Name} - rasm";
                viewer.StartPosition = FormStartPosition.CenterParent;
                viewer.Size = new Size(900, 700);
                viewer.MinimumSize = new Size(560, 420);
                viewer.BackColor = Color.Black;

                PictureBox pic = new PictureBox
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.Black,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Image = zoomImage
                };
                viewer.FormClosed += (_, __) => pic.Image?.Dispose();
                viewer.Controls.Add(pic);
                viewer.ShowDialog(this);
            }
        }

        private static Panel NewCard()
        {
            Panel panel = new Panel
            {
                BackColor = Color.White,
                Padding = new Padding(0),
                Dock = DockStyle.Fill
            };
            panel.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using SolidBrush brush = new SolidBrush(Color.White);
                using Pen border = new Pen(SantexnikaSRM.Utils.UiTheme.Border);
                using GraphicsPath path = RoundedRect(panel.ClientRectangle, 8);
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(border, path);
            };
            panel.Resize += (s, e) => panel.Region = new Region(RoundedRect(new Rectangle(0, 0, Math.Max(1, panel.Width), Math.Max(1, panel.Height)), 8));
            return panel;
        }

        private static Panel NewBar(string text, string glyph)
        {
            Panel bar = new Panel { Height = 48, BackColor = Color.White };
            bar.Paint += (s, e) =>
            {
                using Pen border = new Pen(Color.FromArgb(232, 237, 244), 1f);
                e.Graphics.DrawLine(border, 0, bar.Height - 1, bar.Width, bar.Height - 1);
            };

            Label icon = new Label
            {
                Text = glyph,
                Font = UiTheme.IconFont(16),
                ForeColor = Color.FromArgb(93, 95, 239),
                AutoSize = false,
                Width = 24,
                Height = 24,
                Left = 14,
                Top = 11,
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.Transparent
            };

            Label title = new Label
            {
                Text = text,
                AutoSize = true,
                Left = 46,
                Top = 13,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI Semibold"), 10, FontStyle.Bold),
                ForeColor = Color.FromArgb(42, 58, 84),
                BackColor = Color.Transparent
            };

            bar.Controls.Add(icon);
            bar.Controls.Add(title);
            return bar;
        }

        private static Panel NewInputWrap()
        {
            Panel p = new Panel { BackColor = Color.White };
            p.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle bounds = new Rectangle(2, 2, Math.Max(1, p.Width - 5), Math.Max(1, p.Height - 5));
                using SolidBrush brush = new SolidBrush(Color.White);
                using Pen border = new Pen(Color.FromArgb(222, 229, 238), 1f)
                {
                    LineJoin = LineJoin.Round
                };
                using GraphicsPath path = RoundedRect(bounds, 8);
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(border, path);
            };
            p.Resize += (s, e) => p.Region = new Region(RoundedRect(new Rectangle(0, 0, Math.Max(1, p.Width), Math.Max(1, p.Height)), 8));
            return p;
        }

        private void HideListScrollbars()
        {
            if (!_lstProducts.IsHandleCreated)
            {
                return;
            }

            _ = ShowScrollBar(_lstProducts.Handle, SB_VERT, false);
            _ = ShowScrollBar(_lstProducts.Handle, SB_HORZ, false);
            _ = ShowScrollBar(_lstProducts.Handle, SB_BOTH, false);
        }

        private void ListProducts_MouseWheel(object? sender, MouseEventArgs e)
        {
            if (_lstProducts.Items.Count == 0)
            {
                return;
            }

            int step = e.Delta > 0 ? -1 : 1;
            int target = Math.Max(0, Math.Min(_lstProducts.Items.Count - 1, _lstProducts.TopIndex + step));
            if (target != _lstProducts.TopIndex)
            {
                _lstProducts.TopIndex = target;
            }

            HideListScrollbars();
        }

        private static Button NewGradientButton(string text, Color c1, Color c2)
        {
            Button b = new Button
            {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                FlatAppearance = { BorderSize = 0 },
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Regular),
                ForeColor = Color.White,
                BackColor = c1,
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.MouseOverBackColor = ControlPaint.Light(c1, 0.08f);
            b.FlatAppearance.MouseDownBackColor = ControlPaint.Dark(c1, 0.05f);
            b.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Color fillColor = b.Enabled ? c1 : Color.FromArgb(232, 236, 242);
                Color textColor = b.Enabled ? b.ForeColor : Color.FromArgb(128, 143, 164);
                using SolidBrush fill = new SolidBrush(fillColor);
                using GraphicsPath path = RoundedRect(b.ClientRectangle, 8);
                e.Graphics.FillPath(fill, path);
                if (Equals(b.Tag, "sale-add"))
                {
                    string buttonText = b.Text;
                    Size textSize = TextRenderer.MeasureText(e.Graphics, buttonText, b.Font, Size.Empty, TextFormatFlags.NoPadding);
                    int groupWidth = 20 + 10 + textSize.Width;
                    int groupLeft = Math.Max(0, (b.ClientSize.Width - groupWidth) / 2);
                    using Font plusFont = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI Semibold"), 14, FontStyle.Regular);
                    TextRenderer.DrawText(e.Graphics, "+", plusFont, new Rectangle(groupLeft, 0, 20, b.Height), textColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    TextRenderer.DrawText(e.Graphics, buttonText, b.Font, new Rectangle(groupLeft + 30, 0, textSize.Width + 2, b.Height), textColor, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
                else
                {
                    TextRenderer.DrawText(e.Graphics, b.Text, b.Font, b.ClientRectangle, textColor, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                }
            };
            b.Resize += (s, e) => b.Region = new Region(RoundedRect(new Rectangle(0, 0, Math.Max(1, b.Width), Math.Max(1, b.Height)), 8));
            return b;
        }

        private static Button NewHeaderIconButton(string text, bool returnIcon)
        {
            Button button = new Button
            {
                Width = text == "Chek tarixi" ? 136 : 184,
                Height = 38,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = Color.FromArgb(62, 77, 97),
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9.5f, FontStyle.Regular),
                Text = text,
                TextAlign = ContentAlignment.MiddleCenter,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                ImageAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 8, 0),
                Cursor = Cursors.Hand
            };
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = Color.FromArgb(222, 229, 238);
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(246, 248, 251);

            button.Image = CreateHeaderIcon(returnIcon, Color.FromArgb(105, 120, 141));

            return button;
        }

        private static Image CreateHeaderIcon(bool returnIcon, Color color)
        {
            Bitmap image = new Bitmap(22, 22);
            using Graphics graphics = Graphics.FromImage(image);
            graphics.Clear(Color.Transparent);
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using Pen pen = new Pen(color, 1.6f)
            {
                StartCap = LineCap.Round,
                EndCap = LineCap.Round,
                LineJoin = LineJoin.Round
            };

            if (returnIcon)
            {
                graphics.DrawBezier(pen, 16, 5, 10, 1, 4, 3, 5, 9);
                graphics.DrawLine(pen, 5, 9, 2, 12);
                graphics.DrawLine(pen, 2, 12, 6, 15);
                graphics.DrawLine(pen, 5, 12, 15, 12);
            }
            else
            {
                graphics.DrawRectangle(pen, 5, 2, 12, 17);
                graphics.DrawLine(pen, 8, 7, 14, 7);
                graphics.DrawLine(pen, 8, 10, 14, 10);
                graphics.DrawLine(pen, 8, 13, 14, 13);
            }

            return image;
        }

        private static Image CreateFitIcon(Image source, int maxWidth, int maxHeight)
        {
            if (source.Width <= maxWidth && source.Height <= maxHeight)
            {
                return source;
            }

            double ratioX = (double)maxWidth / source.Width;
            double ratioY = (double)maxHeight / source.Height;
            double ratio = Math.Min(ratioX, ratioY);

            int width = Math.Max(1, (int)Math.Round(source.Width * ratio));
            int height = Math.Max(1, (int)Math.Round(source.Height * ratio));
            var resized = new Bitmap(width, height);
            using (var g = Graphics.FromImage(resized))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.Clear(Color.Transparent);
                g.DrawImage(source, 0, 0, width, height);
            }

            return resized;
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

        private static string FormatQuantity(double qty)
        {
            return Math.Abs(qty % 1) < 0.000001 ? qty.ToString("N0") : qty.ToString("#,##0.##");
        }

        private sealed class BasketGridRow
        {
            public int BasketIndex { get; set; }
            public string Nomi { get; set; } = string.Empty;
            public double Soni { get; set; }
            public double Narxi { get; set; }
            public double Chegirma { get; set; }
            public double Jami { get; set; }
        }
    }
}

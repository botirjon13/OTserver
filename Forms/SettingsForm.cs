using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using SantexnikaSRM.Models;
using SantexnikaSRM.Services;
using SantexnikaSRM.Utils;

namespace SantexnikaSRM.Forms
{
    public class SettingsForm : Form
    {
        private readonly AppUser _user;
        private readonly FiscalSettingsService _fiscalService = new FiscalSettingsService();
        private readonly PricingSettingsService _pricingService = new PricingSettingsService();
        private readonly TextBox _business = new TextBox(), _tin = new TextBox(), _address = new TextBox(), _phone = new TextBox(), _thanks = new TextBox();
        private readonly CheckBox _vat = new CheckBox(), _auto = new CheckBox(), _quick = new CheckBox();
        private readonly NumericUpDown _vatRate = new NumericUpDown(), _markup = new NumericUpDown();
        private readonly Label _vatLabel = new Label(), _exampleMarkup = new Label(), _exampleMarkupLabel = new Label(), _exampleTotal = new Label(), _exampleCaption = new Label(), _status = new Label();
        private readonly Label _autoHint = new Label(), _quickHint = new Label(), _tipsText = new Label();
        private readonly PictureBox _logoPreview = new PictureBox();
        private readonly Label _logoEmpty = new Label();
        private readonly Panel _receiptPage = new Panel(), _pricingPage = new Panel();
        private readonly Button _receiptTab = new Button(), _pricingTab = new Button(), _save = new Button(), _reset = new Button();
        private byte[] _logo = Array.Empty<byte>();
        private string _legacyKkm = "";
        private bool _initializing = true, _receiptDirty, _pricingDirty, _pricingSelected;

        private static readonly Color Ink = Color.FromArgb(25, 39, 64);
        private static readonly Color Muted = Color.FromArgb(91, 109, 133);
        private static readonly Color Purple = Color.FromArgb(93, 95, 239);
        private static readonly Color Background = Color.FromArgb(245, 247, 250);
        private static readonly Color Border = Color.FromArgb(227, 232, 239);

        public SettingsForm(AppUser user)
        {
            _user = user;
            AuthorizationService.Require(AuthorizationService.CanManageBackups(user) && AuthorizationService.CanManagePricing(user),
                "Sozlamalarni boshqarish huquqi mavjud emas.");
            InitializeComponent();
            LoadSettings();
            _initializing = false;
            UpdateTab();
            FormClosed += (_, __) => _logoPreview.Image?.Dispose();
        }

        private void InitializeComponent()
        {
            Text = "Sozlamalar";
            Size = new Size(1200, 800);
            MinimumSize = new Size(760, 620);
            BackColor = Background;
            DoubleBuffered = true;
            Panel canvas = new Panel { Dock = DockStyle.Fill, BackColor = Background, AutoScroll = true };
            Panel content = new Panel { BackColor = Background };
            canvas.Controls.Add(content);
            Controls.Add(canvas);
            Label title = Label("Sozlamalar", 22, FontStyle.Bold, Ink);
            Label subtitle = Label("Chek rekvizitlari, narx va chegirma sozlamalari", 9, FontStyle.Regular, Muted);
            Panel tabs = new Panel { BackColor = Color.White };
            ConfigureTab(_receiptTab, "Chek rekvizitlari");
            ConfigureTab(_pricingTab, "Foiz va chegirmalar");
            _receiptTab.Click += (_, __) => { _pricingSelected = false; UpdateTab(); };
            _pricingTab.Click += (_, __) => { _pricingSelected = true; UpdateTab(); };
            tabs.Controls.AddRange(new Control[] { _receiptTab, _pricingTab });
            _receiptPage.BackColor = _pricingPage.BackColor = Background;
            BuildReceiptPage();
            BuildPricingPage();
            Panel actions = Card();
            Button preview = new Button();
            _status.Font = FontOf(8.5f);
            _status.ForeColor = Muted;
            _status.AutoEllipsis = true;
            _status.TextAlign = ContentAlignment.MiddleLeft;
            ConfigureButton(_save, "Saqlash", true);
            ConfigureButton(_reset, "Tozalash", false);
            ConfigureButton(preview, "Chek namunasi", false);
            preview.Click += (_, __) => ShowReceiptPreview();
            _save.Click += (_, __) => SaveCurrent();
            _reset.Click += (_, __) =>
            {
                _markup.Value = 0;
                _auto.Checked = false;
                _quick.Checked = false;
                MarkPricing();
            };
            actions.Controls.AddRange(new Control[] { _status, _reset, preview, _save });
            content.Controls.AddRange(new Control[] { title, subtitle, tabs, _receiptPage, _pricingPage, actions });
            void LayoutPage()
            {
                int w = Math.Max(700, canvas.ClientSize.Width - 56);
                int pricingRight = Math.Max(270, Math.Min(360, w / 3));
                int pricingLeft = w - pricingRight - 20;
                int autoHeight = PricingOptionHeight(_auto, _autoHint, pricingLeft - 48);
                int quickHeight = PricingOptionHeight(_quick, _quickHint, pricingLeft - 48);
                int mainHeight = Math.Max(370, 179 + autoHeight + 21 + quickHeight + 25);
                int tipsHeight = Math.Max(160, 45 + WrappedHeight(_tipsText.Text, _tipsText.Font, pricingRight - 40) + 10);
                int pricingHeight = Math.Max(mainHeight, 302 + tipsHeight);
                int actionsTop = _pricingSelected ? 156 + pricingHeight + 20 : 560;
                content.SetBounds(28, 20, w, actionsTop + 86);
                canvas.AutoScrollMinSize = new Size(content.Right + 28, content.Bottom + 16);
                title.SetBounds(0, 0, w, 38);
                subtitle.SetBounds(0, 43, w, 22);
                tabs.SetBounds(0, 88, w, 48);
                _receiptTab.SetBounds(0, 0, 172, 48);
                _pricingTab.SetBounds(172, 0, 188, 48);
                _receiptPage.SetBounds(0, 156, w, 384);
                _pricingPage.SetBounds(0, 156, w, pricingHeight);
                actions.SetBounds(0, actionsTop, w, 70);
                _reset.SetBounds(16, 15, 110, 40);
                preview.Visible = !_pricingSelected;
                preview.SetBounds(Math.Max(0, w - 262), 15, 128, 40);
                _status.SetBounds(_pricingSelected ? 142 : 16, 15, Math.Max(1, w - (_pricingSelected ? 275 : 290)), 40);
                _save.SetBounds(Math.Max(0, w - 122), 15, 106, 40);
            }
            canvas.Resize += (_, __) => LayoutPage();
            _pricingTab.Click += (_, __) => LayoutPage();
            _receiptTab.Click += (_, __) => LayoutPage();
            LayoutPage();
        }

        private void BuildReceiptPage()
        {
            Panel info = Card(), logo = Card(), vatCard = Card();
            Label infoTitle = Label("Do'kon ma'lumotlari", 11, FontStyle.Bold, Ink);
            Panel line = new Panel { BackColor = Border };
            Label businessLabel = Label("Tadbirkor nomi", 9, FontStyle.Bold, Ink);
            Label tinLabel = Label("STIR", 9, FontStyle.Bold, Ink);
            Label addressLabel = Label("Do'kon manzili", 9, FontStyle.Bold, Ink);
            Label phoneLabel = Label("Do'kon telefon raqami", 9, FontStyle.Bold, Ink);
            Label thanksLabel = Label("Chek oxiridagi rahmatnoma (ixtiyoriy)", 9, FontStyle.Bold, Ink);
            Panel business = Input(_business, "Masalan: Baraka Savdo MCHJ");
            Panel tin = Input(_tin, "Masalan: 307845921");
            Panel address = Input(_address, "Masalan: Toshkent shahri, Chilonzor 12-mavze");
            Panel phone = Input(_phone, "Masalan: +998 90 123 45 67");
            _phone.MaxLength = 64;
            _thanks.Multiline = true;
            _thanks.MaxLength = 500;
            _thanks.ScrollBars = ScrollBars.Vertical;
            Panel thanks = Input(_thanks, "Masalan: Xaridingiz uchun rahmat!");
            info.Controls.AddRange(new Control[] { infoTitle, line, businessLabel, tinLabel, addressLabel, phoneLabel, thanksLabel, business, tin, address, phone, thanks });
            info.Resize += (_, __) =>
            {
                int w = info.ClientSize.Width, half = Math.Max(1, (w - 60) / 2), x2 = 36 + half;
                infoTitle.SetBounds(24, 20, w - 48, 28);
                line.SetBounds(24, 65, w - 48, 1);
                businessLabel.SetBounds(24, 84, half, 20); tinLabel.SetBounds(x2, 84, half, 20);
                business.SetBounds(24, 110, half, 40); tin.SetBounds(x2, 110, half, 40);
                addressLabel.SetBounds(24, 166, half, 20); phoneLabel.SetBounds(x2, 166, half, 20);
                address.SetBounds(24, 192, half, 40); phone.SetBounds(x2, 192, half, 40);
                thanksLabel.SetBounds(24, 250, w - 48, 20); thanks.SetBounds(24, 276, w - 48, 78);
            };
            Label logoTitle = Label("Do'kon logotipi", 11, FontStyle.Bold, Ink);
            _logoPreview.SizeMode = PictureBoxSizeMode.Zoom;
            _logoPreview.BackColor = Color.White;
            _logoEmpty.Text = "Logotip tanlanmagan\nPNG, 1 MB gacha";
            _logoEmpty.TextAlign = ContentAlignment.MiddleCenter;
            _logoEmpty.Font = FontOf(9);
            _logoEmpty.ForeColor = Muted;
            Button choose = new Button(), remove = new Button();
            ConfigureButton(choose, "PNG tanlash", false);
            ConfigureButton(remove, "Logoni o'chirish", false);
            choose.Click += (_, __) => ChooseLogo();
            remove.Click += (_, __) => { _logo = Array.Empty<byte>(); UpdateLogo(); MarkReceipt(); };
            logo.Controls.AddRange(new Control[] { logoTitle, _logoPreview, _logoEmpty, choose, remove });
            logo.Resize += (_, __) =>
            {
                int w = logo.ClientSize.Width;
                logoTitle.SetBounds(20, 18, w - 40, 28);
                _logoPreview.SetBounds(20, 54, w - 40, 120);
                _logoEmpty.SetBounds(20, 54, w - 40, 120);
                choose.SetBounds(20, 184, Math.Max(1, (w - 52) / 2), 40);
                remove.SetBounds(32 + (w - 52) / 2, 184, Math.Max(1, (w - 52) / 2), 40);
            };
            _vat.Text = "QQS to'lovchi";
            _vat.Font = FontOf(10, FontStyle.Bold);
            _vat.ForeColor = Ink;
            _vat.AutoSize = true;
            Label vatHint = Label("Agar QQS to'lovchi bo'lsangiz, ushbu katakchani belgilang.", 8.5f, FontStyle.Regular, Muted);
            _vatLabel.Text = "QQS foizi (%)";
            _vatLabel.Font = FontOf(8.5f);
            _vatLabel.ForeColor = Muted;
            _vatRate.DecimalPlaces = 2;
            _vatRate.Maximum = 100;
            _vatRate.Font = FontOf(9);
            _vat.CheckedChanged += (_, __) => { UpdateVat(); MarkReceipt(); };
            _vatRate.ValueChanged += (_, __) => MarkReceipt();
            vatCard.Controls.AddRange(new Control[] { _vat, vatHint, _vatLabel, _vatRate });
            vatCard.Resize += (_, __) =>
            {
                _vat.SetBounds(20, 18, Math.Max(1, vatCard.Width - 40), 24);
                vatHint.SetBounds(20, 47, Math.Max(1, vatCard.Width - 40), 36);
                _vatLabel.SetBounds(20, 87, 100, 20);
                _vatRate.SetBounds(125, 85, 100, 26);
            };
            foreach (TextBox box in new[] { _business, _tin, _address, _phone, _thanks })
                box.TextChanged += (_, __) => MarkReceipt();
            _receiptPage.Controls.AddRange(new Control[] { info, logo, vatCard });
            _receiptPage.Resize += (_, __) =>
            {
                int w = _receiptPage.ClientSize.Width, right = Math.Max(270, Math.Min(360, w / 3));
                int left = w - right - 20;
                info.SetBounds(0, 0, left, 384);
                logo.SetBounds(left + 20, 0, right, 244);
                vatCard.SetBounds(left + 20, 264, right, 120);
            };
        }

        private void BuildPricingPage()
        {
            Panel main = Card(), example = Card(), tips = Card();
            Panel autoCard = Card(), quickCard = Card();
            autoCard.BackColor = quickCard.BackColor = Color.FromArgb(248, 250, 253);
            Label title = Label("Narx va chegirma sozlamalari", 11, FontStyle.Bold, Ink);
            Label markupTitle = Label("Tavsiya ustama foizi (%)", 9, FontStyle.Bold, Ink);
            Label description = Label("Sotib olish narxiga qancha ustama qo'shilishini belgilang.", 8.5f, FontStyle.Regular, Muted);
            Panel shell = Card();
            _markup.DecimalPlaces = 2;
            _markup.Maximum = 1000;
            _markup.Increment = 0.5m;
            _markup.BorderStyle = BorderStyle.None;
            _markup.Font = FontOf(11, FontStyle.Bold);
            _markup.ValueChanged += (_, __) => { RefreshExample(); MarkPricing(); };
            Label percent = Label("%", 10, FontStyle.Bold, Muted);
            percent.TextAlign = ContentAlignment.MiddleCenter;
            shell.Controls.AddRange(new Control[] { _markup, percent });
            shell.Resize += (_, __) => { _markup.SetBounds(14, 11, Math.Max(1, shell.Width - 64), 24); percent.SetBounds(shell.Width - 44, 4, 30, 32); };
            ConfigureCheck(_auto, "Tovar tanlanganda sotish narxiga tavsiya qiymatini avtomatik yozish");
            ConfigureCheck(_quick, "Tezkor chegirma (foiz/summa) funksiyasini yoqish");
            _auto.CheckedChanged += (_, __) => MarkPricing();
            _quick.CheckedChanged += (_, __) => MarkPricing();
            ConfigureHint(_autoHint, "Yangi tovar qo'shilayotganda sotish narxi avtomatik hisoblanadi va maydonga to'ldiriladi.");
            ConfigureHint(_quickHint, "Sotuvda foiz yoki aniq summa bilan tezkor chegirma berish imkonini yoqadi.");
            _auto.BackColor = _quick.BackColor = Color.FromArgb(248, 250, 253);
            autoCard.Controls.AddRange(new Control[] { _auto, _autoHint });
            quickCard.Controls.AddRange(new Control[] { _quick, _quickHint });
            main.Controls.AddRange(new Control[] { title, markupTitle, description, shell, autoCard, quickCard });
            main.Resize += (_, __) =>
            {
                int w = main.ClientSize.Width - 48;
                title.SetBounds(24, 20, w, 28); markupTitle.SetBounds(24, 62, w, 22);
                description.SetBounds(24, 86, w, 22); shell.SetBounds(24, 112, w, 40);
                int autoHeight = PricingOptionHeight(_auto, _autoHint, w);
                int quickHeight = PricingOptionHeight(_quick, _quickHint, w);
                autoCard.SetBounds(24, 179, w, autoHeight);
                quickCard.SetBounds(24, 179 + autoHeight + 21, w, quickHeight);
            };
            autoCard.Resize += (_, __) =>
            {
                LayoutPricingOption(autoCard, _auto, _autoHint);
            };
            quickCard.Resize += (_, __) =>
            {
                LayoutPricingOption(quickCard, _quick, _quickHint);
            };
            Label exampleTitle = Label("Hisoblash misoli", 11, FontStyle.Bold, Ink);
            _exampleCaption.Font = FontOf(9); _exampleCaption.ForeColor = Muted;
            Label baseTitle = Label("Sotib olish narxi", 8.5f, FontStyle.Regular, Muted);
            Label baseValue = Label("100 000 so'm", 9, FontStyle.Bold, Ink);
            baseValue.TextAlign = ContentAlignment.MiddleRight;
            _exampleMarkupLabel.Font = FontOf(8.5f); _exampleMarkupLabel.ForeColor = Muted;
            _exampleMarkupLabel.TextAlign = ContentAlignment.MiddleLeft;
            _exampleMarkup.Font = FontOf(9, FontStyle.Bold); _exampleMarkup.ForeColor = Color.FromArgb(22, 128, 92);
            _exampleMarkup.TextAlign = ContentAlignment.MiddleRight;
            Panel divider = new Panel { BackColor = Border };
            Label saleTitle = Label("Sotuv narxi", 9, FontStyle.Regular, Muted);
            _exampleTotal.Font = FontOf(18, FontStyle.Bold); _exampleTotal.ForeColor = Color.FromArgb(22, 128, 92);
            Label exampleHint = Label("Tushuntirish uchun keltirilgan misol.", 8, FontStyle.Regular, Muted);
            example.Controls.AddRange(new Control[] { exampleTitle, _exampleCaption, baseTitle, baseValue, _exampleMarkupLabel, _exampleMarkup, divider, saleTitle, _exampleTotal, exampleHint });
            example.Resize += (_, __) =>
            {
                int w = example.ClientSize.Width - 40, half = w / 2;
                exampleTitle.SetBounds(20, 18, w, 28); _exampleCaption.SetBounds(20, 57, w, 22);
                baseTitle.SetBounds(20, 89, half, 22); baseValue.SetBounds(20 + half, 89, w - half, 22);
                _exampleMarkupLabel.SetBounds(20, 122, half, 22); _exampleMarkup.SetBounds(20 + half, 122, w - half, 22);
                divider.SetBounds(20, 155, w, 1); saleTitle.SetBounds(20, 168, w, 22);
                _exampleTotal.SetBounds(20, 191, w, 36); exampleHint.SetBounds(20, 242, w, 22);
            };
            Label tipsTitle = Label("Foydali maslahat", 10, FontStyle.Bold, Ink);
            ConfigureHint(_tipsText, "• Ustama sotib olish narxiga qo'shiladi.\n\n• Avtomatik hisoblash narx kiritishni tezlashtiradi.\n\n• Tezkor chegirma mijozlarga chegirma berishni osonlashtiradi.");
            _tipsText.TextAlign = ContentAlignment.TopLeft;
            tips.Controls.AddRange(new Control[] { tipsTitle, _tipsText });
            tips.Resize += (_, __) => { tipsTitle.SetBounds(20, 15, tips.Width - 40, 26); _tipsText.SetBounds(20, 45, tips.Width - 40, tips.Height - 55); };
            _pricingPage.Controls.AddRange(new Control[] { main, example, tips });
            _pricingPage.Resize += (_, __) =>
            {
                int w = _pricingPage.ClientSize.Width, right = Math.Max(270, Math.Min(360, w / 3));
                int left = w - right - 20;
                int autoHeight = PricingOptionHeight(_auto, _autoHint, left - 48);
                int quickHeight = PricingOptionHeight(_quick, _quickHint, left - 48);
                main.SetBounds(0, 0, left, Math.Max(370, 179 + autoHeight + 21 + quickHeight + 25));
                example.SetBounds(left + 20, 0, right, 282);
                tips.SetBounds(left + 20, 302, right, Math.Max(160, 45 + WrappedHeight(_tipsText.Text, _tipsText.Font, right - 40) + 10));
            };
        }

        private void LoadSettings()
        {
            FiscalSettings fiscal = _fiscalService.Get(_user);
            var pricing = _pricingService.Get(_user);
            _business.Text = fiscal.BusinessName; _tin.Text = fiscal.TIN; _address.Text = fiscal.StoreAddress;
            _phone.Text = fiscal.StorePhone; _thanks.Text = fiscal.ThankYouMessage;
            _legacyKkm = fiscal.KkmNumber; _logo = fiscal.LogoPng ?? Array.Empty<byte>();
            _vatRate.Value = (decimal)fiscal.VatRatePercent;
            _vat.Checked = fiscal.IsVatPayer;
            _markup.Value = (decimal)pricing.SuggestedMarkupPercent;
            _auto.Checked = pricing.AutoFillSuggestedPrice; _quick.Checked = pricing.QuickDiscountEnabled;
            UpdateVat(); UpdateLogo(); RefreshExample();
        }

        private void SaveCurrent()
        {
            try
            {
                if (_pricingSelected)
                {
                    _pricingService.Save((double)_markup.Value, _auto.Checked, _quick.Checked, _user);
                    _pricingDirty = false;
                }
                else
                {
                    _fiscalService.Save(new FiscalSettings
                    {
                        Id = 1, BusinessName = _business.Text, TIN = _tin.Text, StoreAddress = _address.Text,
                        StorePhone = _phone.Text, ThankYouMessage = _thanks.Text, KkmNumber = _legacyKkm,
                        LogoPng = (byte[])_logo.Clone(), IsVatPayer = _vat.Checked,
                        VatRatePercent = _vat.Checked ? (double)_vatRate.Value : 0
                    }, _user);
                    _receiptDirty = false;
                }
                UpdateTab();
                MessageBox.Show("Sozlamalar saqlandi.", "Tayyor", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Sozlamalarni saqlashda xatolik: {ex.Message}", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public bool ConfirmDiscardChanges()
        {
            return !(_receiptDirty || _pricingDirty) || MessageBox.Show(
                "Saqlanmagan sozlamalar bor. O'zgarishlardan voz kechasizmi?", "Tasdiqlash",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
        }

        private void ShowReceiptPreview()
        {
            using Form preview = new Form
            {
                Text = "Chek namunasi", StartPosition = FormStartPosition.CenterParent,
                ClientSize = new Size(440, 350), FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false, MinimizeBox = false, BackColor = Color.White
            };
            Label paperLabel = Label("Qog'oz o'lchami:", 9, FontStyle.Regular, Muted);
            paperLabel.SetBounds(20, 16, 130, 26);
            ComboBox paper = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            paper.Items.AddRange(new object[] { "80mm", "58mm" });
            paper.SetBounds(150, 16, 90, 26);
            PictureBox logo = new PictureBox { SizeMode = PictureBoxSizeMode.Zoom };
            logo.SetBounds(20, 50, 400, 55);
            if (_logoPreview.Image != null) logo.Image = new Bitmap(_logoPreview.Image);
            Label sample = Label("", 10, FontStyle.Regular, Ink);
            sample.TextAlign = ContentAlignment.TopCenter;
            sample.SetBounds(20, 115, 400, 205);
            void RefreshPreview()
            {
                int limit = paper.SelectedIndex == 1 ? 28 : 48;
                string Fit(string value)
                {
                    string trimmed = value.Trim();
                    return trimmed.Length > limit ? trimmed.Substring(0, limit - 3) + "..." : trimmed;
                }
                sample.Text = string.Join(Environment.NewLine, new[]
                {
                    Fit(_business.Text), Fit(string.IsNullOrWhiteSpace(_tin.Text) ? "" : $"STIR: {_tin.Text}"),
                    Fit(_address.Text), Fit(string.IsNullOrWhiteSpace(_phone.Text) ? "" : $"Telefon: {_phone.Text}"),
                    Fit($"Sotuvchi: {_user.Username}"), Fit(_thanks.Text)
                });
            }
            paper.SelectedIndexChanged += (_, __) => RefreshPreview();
            paper.SelectedIndex = 0;
            preview.Controls.AddRange(new Control[] { paperLabel, paper, logo, sample });
            preview.FormClosed += (_, __) => logo.Image?.Dispose();
            preview.ShowDialog(this);
        }

        private void ChooseLogo()
        {
            using OpenFileDialog dialog = new OpenFileDialog { Filter = "PNG rasm (*.png)|*.png", CheckFileExists = true };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                FileInfo info = new FileInfo(dialog.FileName);
                if (info.Length == 0 || info.Length > 1_048_576) throw new InvalidDataException("PNG fayl 1 MB gacha bo'lishi kerak.");
                byte[] bytes = File.ReadAllBytes(dialog.FileName);
                using MemoryStream stream = new MemoryStream(bytes, false);
                using Image image = Image.FromStream(stream, false, true);
                if (image.RawFormat.Guid != ImageFormat.Png.Guid || image.Width > 2048 || image.Height > 2048)
                    throw new InvalidDataException("Haqiqiy PNG rasm tanlang; o'lchami 2048x2048 dan oshmasin.");
                _logo = bytes;
                UpdateLogo();
                MarkReceipt();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Logotipni yuklashda xatolik: {ex.Message}", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void UpdateLogo()
        {
            Image? old = _logoPreview.Image;
            if (_logo.Length == 0) _logoPreview.Image = null;
            else
            {
                using MemoryStream stream = new MemoryStream(_logo, false);
                using Image image = Image.FromStream(stream, false, true);
                _logoPreview.Image = new Bitmap(image);
            }
            old?.Dispose();
            bool hasLogo = _logoPreview.Image != null;
            _logoEmpty.Visible = !hasLogo;
            _logoPreview.Visible = hasLogo;
        }

        private void UpdateVat()
        {
            _vatLabel.Visible = _vatRate.Visible = _vat.Checked;
            if (!_initializing && _vat.Checked && _vatRate.Value == 0) _vatRate.Value = 12;
        }
        private void RefreshExample()
        {
            decimal amount = Math.Round(100000m * _markup.Value / 100m, 0);
            _exampleCaption.Text = $"{_markup.Value:0.##}% ustama bilan";
            _exampleMarkupLabel.Text = $"Ustama ({_markup.Value:0.##}%)";
            _exampleMarkup.Text = $"+{amount:N0} so'm";
            _exampleTotal.Text = $"{100000m + amount:N0} so'm";
        }
        private void MarkReceipt() { if (!_initializing) { _receiptDirty = true; UpdateTab(); } }
        private void MarkPricing() { if (!_initializing) { _pricingDirty = true; UpdateTab(); } }
        private void UpdateTab()
        {
            _receiptPage.Visible = !_pricingSelected; _pricingPage.Visible = _pricingSelected;
            _reset.Visible = _pricingSelected;
            _receiptTab.ForeColor = !_pricingSelected ? Purple : Muted;
            _pricingTab.ForeColor = _pricingSelected ? Purple : Muted;
            _receiptTab.Invalidate(); _pricingTab.Invalidate();
            bool dirty = _pricingSelected ? _pricingDirty : _receiptDirty;
            _status.Text = dirty ? "Saqlanmagan o'zgarishlar mavjud." :
                _pricingSelected ? "Sozlamalar saqlandi" : "Ushbu bo'limdagi chek rekvizitlari va do'kon sozlamalarini saqlash.";
            _status.ForeColor = dirty ? Color.FromArgb(180, 95, 0) : _pricingSelected ? Color.FromArgb(22, 128, 92) : Muted;
        }
        private static void ConfigureCheck(CheckBox check, string text)
        {
            check.Text = text; check.Font = FontOf(9, FontStyle.Bold); check.ForeColor = Ink; check.BackColor = Color.White;
            check.AutoSize = false; check.UseVisualStyleBackColor = false;
        }
        private static void ConfigureHint(Label label, string text)
        {
            label.Text = text; label.Font = FontOf(8.5f); label.ForeColor = Muted;
            label.BackColor = Color.Transparent; label.TextAlign = ContentAlignment.MiddleLeft;
        }
        private static int WrappedHeight(string text, Font font, int width) =>
            TextRenderer.MeasureText(text, font, new Size(Math.Max(1, width), int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPadding).Height;
        private static int PricingOptionHeight(CheckBox check, Label hint, int width) =>
            Math.Max(72, 5 + Math.Max(28, WrappedHeight(check.Text, check.Font, width - 56) + 4)
                + WrappedHeight(hint.Text, hint.Font, width - 56) + 8);
        private static void LayoutPricingOption(Panel card, CheckBox check, Label hint)
        {
            int checkHeight = Math.Max(28, WrappedHeight(check.Text, check.Font, card.Width - 56) + 4);
            check.SetBounds(16, 5, Math.Max(1, card.Width - 32), checkHeight);
            hint.SetBounds(40, 5 + checkHeight, Math.Max(1, card.Width - 56), card.Height - checkHeight - 10);
        }
        private static void ConfigureTab(Button button, string text)
        {
            button.Text = text; button.FlatStyle = FlatStyle.Flat; button.FlatAppearance.BorderSize = 0;
            button.BackColor = Color.White; button.Font = FontOf(9, FontStyle.Bold); button.Cursor = Cursors.Hand;
            button.Paint += (_, e) => { if (button.ForeColor == Purple) using (SolidBrush brush = new SolidBrush(Purple)) e.Graphics.FillRectangle(brush, 0, button.Height - 3, button.Width, 3); };
        }
        private static void ConfigureButton(Button button, string text, bool primary)
        {
            button.Text = text; button.FlatStyle = FlatStyle.Flat; button.FlatAppearance.BorderSize = primary ? 0 : 1;
            button.FlatAppearance.BorderColor = Border; button.BackColor = primary ? Purple : Color.White;
            button.ForeColor = primary ? Color.White : Ink; button.Font = FontOf(9, FontStyle.Bold); button.Cursor = Cursors.Hand;
            button.Resize += (_, __) =>
            {
                if (button.Width < 2 || button.Height < 2) return;
                using GraphicsPath path = RoundedRect(button.ClientRectangle, 6);
                Region? old = button.Region;
                button.Region = new Region(path);
                old?.Dispose();
            };
        }
        private static Label Label(string text, float size, FontStyle style, Color color)
        {
            return new Label { Text = text, AutoSize = false, Font = FontOf(size, style), ForeColor = color, BackColor = Color.Transparent, TextAlign = ContentAlignment.MiddleLeft };
        }
        private static Font FontOf(float size, FontStyle style = FontStyle.Regular) => new Font(UiTheme.ResolveFontFamily("Segoe UI"), size, style);
        private static Panel Input(TextBox box, string placeholder)
        {
            Panel shell = Card(); box.BorderStyle = BorderStyle.None; box.BackColor = Color.White;
            box.ForeColor = Ink; box.Font = FontOf(9.5f); box.PlaceholderText = placeholder;
            shell.Controls.Add(box);
            shell.Resize += (_, __) => box.SetBounds(12, 10, Math.Max(1, shell.Width - 24), Math.Max(1, shell.Height - 20));
            return shell;
        }
        private static Panel Card()
        {
            Panel panel = new Panel { BackColor = Color.White };
            panel.Paint += (_, e) =>
            {
                if (panel.Width < 2 || panel.Height < 2) return;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using Pen pen = new Pen(Border);
                using GraphicsPath path = RoundedRect(new Rectangle(0, 0, panel.Width - 1, panel.Height - 1), 8);
                e.Graphics.DrawPath(pen, path);
            };
            panel.Resize += (_, __) =>
            {
                if (panel.Width < 2 || panel.Height < 2) return;
                using GraphicsPath path = RoundedRect(panel.ClientRectangle, 8);
                Region? old = panel.Region; panel.Region = new Region(path); old?.Dispose();
            };
            return panel;
        }
        private static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            int d = Math.Max(1, Math.Min(radius * 2, Math.Min(r.Width, r.Height)));
            GraphicsPath path = new GraphicsPath();
            path.AddArc(r.Left, r.Top, d, d, 180, 90); path.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); path.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure(); return path;
        }
    }
}

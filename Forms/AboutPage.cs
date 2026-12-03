using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SantexnikaSRM.Models;
using SantexnikaSRM.Services;
using SantexnikaSRM.Utils;

namespace SantexnikaSRM.Forms
{
    public class AboutPage : Form
    {
        private readonly ActivationService _activation = new ActivationService();
        private readonly bool _isAdmin;
        private readonly Label _state = TextLabel("", 9, FontStyle.Bold);
        private readonly Label _expiry = TextLabel("", 16, FontStyle.Bold);
        private readonly Label _expiryState = TextLabel("", 9, FontStyle.Bold);
        private readonly Label _license = TextLabel("", 9);
        private readonly Label _activated = TextLabel("", 9);
        private readonly Label _device = TextLabel("", 9);
        private readonly Panel _expiryPanel = new Panel();
        private string _deviceId = "";
        private static readonly Color Ink = Color.FromArgb(25, 39, 64);
        private static readonly Color Muted = Color.FromArgb(91, 109, 133);
        private static readonly Color Purple = Color.FromArgb(93, 95, 239);
        private static readonly Color Border = Color.FromArgb(227, 232, 239);

        public AboutPage(AppUser user)
        {
            _isAdmin = AuthorizationService.IsAdmin(user);
            BackColor = Color.FromArgb(245, 247, 250);
            Text = "Qo'llab-quvvatlash";
            Size = new Size(1200, 800);
            DoubleBuffered = true;

            var canvas = new Panel { Dock = DockStyle.Fill, BackColor = BackColor, AutoScroll = true };
            var content = new Panel { BackColor = BackColor };
            canvas.Controls.Add(content);
            Controls.Add(canvas);
            Label title = TextLabel("Qo'llab-quvvatlash", 22, FontStyle.Bold);
            Label subtitle = TextLabel("Dastur ma'lumotlari va qo'llab-quvvatlash markazi", 9);
            subtitle.ForeColor = Muted;
            Label tab = TextLabel("ⓘ  Dastur haqida", 9, FontStyle.Bold);
            tab.ForeColor = Purple;
            var underline = new Panel { BackColor = Purple };
            Label future = TextLabel("Qo'llab-quvvatlash", 9);
            future.ForeColor = Muted;
            future.Cursor = Cursors.Hand;
            var supportPage = new SupportPage(user) { Visible = false };
            Controls.Add(supportPage);
            future.Click += async (_, __) =>
            {
                canvas.Visible = false;
                supportPage.Visible = true;
                supportPage.BringToFront();
                await supportPage.LoadTicketsAsync();
            };
            supportPage.BackRequested += (_, __) =>
            {
                supportPage.Visible = false;
                canvas.Visible = true;
                canvas.BringToFront();
            };
            var rule = new Panel { BackColor = Border };

            Panel brand = Card();
            Label brandCaption = TextLabel("Dastur haqida", 8.5f);
            brandCaption.ForeColor = Muted;
            Label brandName = TextLabel("osontrack", 20, FontStyle.Bold);
            Label brandDescription = TextLabel("Savdo va do'kon boshqaruvi tizimi", 9);
            brandDescription.ForeColor = Muted;
            Label versionBadge = TextLabel($"Versiya {Application.ProductVersion.Split('+')[0]}", 9, FontStyle.Bold);
            versionBadge.ForeColor = Purple;
            versionBadge.BackColor = Color.FromArgb(238, 239, 255);
            versionBadge.TextAlign = ContentAlignment.MiddleCenter;
            brand.Controls.AddRange(new Control[] { brandCaption, brandName, brandDescription, versionBadge });
            brand.Resize += (_, __) =>
            {
                brandCaption.SetBounds(24, 20, Math.Max(1, brand.Width - 200), 20);
                brandName.SetBounds(24, 44, Math.Max(1, brand.Width - 200), 34);
                brandDescription.SetBounds(24, 85, Math.Max(1, brand.Width - 200), 24);
                versionBadge.SetBounds(Math.Max(24, brand.Width - 142), 48, 118, 40);
            };

            Panel licenseCard = Card();
            Label licenseTitle = TextLabel("Litsenziya va aktivatsiya", 12, FontStyle.Bold);
            Label licenseIcon = new Label
            {
                Text = "\uE72E", Font = UiTheme.IconFont(14), ForeColor = Purple,
                TextAlign = ContentAlignment.MiddleCenter
            };
            _state.TextAlign = ContentAlignment.MiddleCenter;
            _expiryPanel.BackColor = Color.FromArgb(236, 249, 242);
            Label expiryCaption = TextLabel("Amal qilish muddati", 8.5f);
            expiryCaption.ForeColor = Muted;
            expiryCaption.BackColor = Color.Transparent;
            _expiry.BackColor = Color.Transparent;
            _expiryState.BackColor = Color.Transparent;
            _expiryState.TextAlign = ContentAlignment.MiddleRight;
            _expiryPanel.Controls.AddRange(new Control[] { expiryCaption, _expiry, _expiryState });
            _expiryPanel.Resize += (_, __) =>
            {
                expiryCaption.SetBounds(18, 8, Math.Max(1, _expiryPanel.Width - 36), 22);
                _expiry.SetBounds(18, 30, Math.Max(1, _expiryPanel.Width / 2), 34);
                _expiryState.SetBounds(_expiryPanel.Width / 2, 20, Math.Max(1, _expiryPanel.Width / 2 - 18), 35);
            };
            Label keyCaption = Caption("Litsenziya kaliti"), timeCaption = Caption("Aktivatsiya vaqti"), deviceCaption = Caption("Qurilma IDsi");
            Label hint = Caption("Litsenziya kaliti xavfsizlik uchun yashirilgan.");
            Button refresh = Button("Holatni yangilash", true);
            Button reactivate = Button("Qayta aktivatsiya", false);
            Button details = Button("Litsenziya holati", false);
            Button copyDevice = Button("⧉", false);
            refresh.Click += (_, __) => LoadState();
            reactivate.Click += (_, __) =>
            {
                using var dialog = new ActivationForm(_activation, "Yangi license key bilan qayta aktivatsiya qiling.");
                if (dialog.ShowDialog(this) == DialogResult.OK && dialog.Activation != null)
                {
                    LoadState();
                    MessageBox.Show("Qayta aktivatsiya muvaffaqiyatli.", "Tayyor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            details.Click += (_, __) => { using var dialog = new LicenseStatusForm(); dialog.ShowDialog(this); };
            copyDevice.Click += (_, __) => CopyText(_deviceId);
            refresh.Visible = reactivate.Visible = details.Visible = copyDevice.Visible = _isAdmin;
            licenseCard.Controls.AddRange(new Control[] { licenseIcon, licenseTitle, _state, _expiryPanel, keyCaption, _license,
                timeCaption, _activated, deviceCaption, _device, copyDevice, hint, refresh, reactivate, details });
            licenseCard.Resize += (_, __) =>
            {
                int w = licenseCard.ClientSize.Width;
                bool compact = licenseCard.Height < 390;
                licenseIcon.SetBounds(24, 23, 20, 20);
                licenseTitle.SetBounds(56, 18, Math.Max(1, w - 168), 32);
                _state.SetBounds(w - 106, 22, 82, 26);
                _expiryPanel.SetBounds(24, compact ? 58 : 68, Math.Max(1, w - 48), compact ? 70 : 82);
                int keyY = compact ? 134 : 164, timeY = compact ? 164 : 202, deviceY = compact ? 194 : 244;
                keyCaption.SetBounds(24, keyY, 150, 28); _license.SetBounds(176, keyY, Math.Max(1, w - 200), 28);
                timeCaption.SetBounds(24, timeY, 150, 28); _activated.SetBounds(176, timeY, Math.Max(1, w - 200), 28);
                deviceCaption.SetBounds(24, deviceY, 150, 28); _device.SetBounds(176, deviceY, Math.Max(1, w - 236), 28);
                copyDevice.SetBounds(w - 58, deviceY, 34, 30);
                hint.SetBounds(24, compact ? 235 : 298, Math.Max(1, w - 48), 25);
                int buttonWidth = Math.Min(160, Math.Max(1, (w - 68) / 3));
                int buttonsY = compact ? 270 : 344;
                refresh.SetBounds(24, buttonsY, buttonWidth, 40);
                reactivate.SetBounds(34 + buttonWidth, buttonsY, buttonWidth, 40);
                details.SetBounds(44 + 2 * buttonWidth, buttonsY, buttonWidth, 40);
            };

            Panel info = Card();
            Label infoTitle = TextLabel("Dastur ma'lumotlari", 12, FontStyle.Bold);
            Label productCaption = Caption("Mahsulot identifikatori"), product = TextLabel(Application.ProductName ?? "-", 9, FontStyle.Bold);
            Label appCaption = Caption("Ilova versiyasi"), app = TextLabel(Application.ProductVersion.Split('+')[0], 9, FontStyle.Bold);
            Label fileCaption = Caption("Fayl versiyasi"), file = TextLabel(FileVersionInfo.GetVersionInfo(Application.ExecutablePath).FileVersion ?? "-", 9, FontStyle.Bold);
            Label buildCaption = Caption("Yig'ilma (qisqa)");
            string informational = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
            string[] parts = informational.Split('+', 2);
            string build = parts.Length == 2 ? parts[1] : "-";
            Label buildValue = TextLabel(build.Length > 8 ? build.Substring(0, 8) : build, 9, FontStyle.Bold);
            Button copyInfo = Button("Texnik ma'lumotlarni nusxalash", false);
            copyInfo.Click += (_, __) => CopyText($"Mahsulot: {product.Text}\nIlova: {app.Text}\nFayl: {file.Text}\nYig'ilma: {buildValue.Text}");
            info.Controls.AddRange(new Control[] { infoTitle, productCaption, product, appCaption, app, fileCaption, file, buildCaption, buildValue, copyInfo });
            info.Resize += (_, __) =>
            {
                int w = Math.Max(1, info.ClientSize.Width - 48);
                bool compact = info.Height < 390;
                infoTitle.SetBounds(24, 18, w, 32);
                int first = compact ? 52 : 64, step = compact ? 48 : 56;
                productCaption.SetBounds(24, first, w, 20); product.SetBounds(24, first + 18, w, 24);
                appCaption.SetBounds(24, first + step, w, 20); app.SetBounds(24, first + step + 18, w, 24);
                fileCaption.SetBounds(24, first + 2 * step, w, 20); file.SetBounds(24, first + 2 * step + 18, w, 24);
                buildCaption.SetBounds(24, first + 3 * step, w, 20); buildValue.SetBounds(24, first + 3 * step + 18, w, 24);
                copyInfo.SetBounds(24, info.Height - (compact ? 50 : 66), w, 40);
            };
            Label notice = TextLabel("ⓘ   Texnik ma'lumotlar nusxasiga litsenziya kaliti kiritilmaydi. Kalitni va shaxsiy ma'lumotlarni boshqalarga yubormang.", 9);
            notice.ForeColor = Muted;
            notice.BackColor = Color.FromArgb(238, 239, 255);
            notice.Padding = new Padding(18, 0, 12, 0);
            content.Controls.AddRange(new Control[] { title, subtitle, tab, future, rule, underline, brand, licenseCard, info, notice });
            underline.BringToFront();
            void LayoutPage()
            {
                bool compact = canvas.ClientSize.Height < 820;
                int w = Math.Max(750, canvas.ClientSize.Width - 56 - SystemInformation.VerticalScrollBarWidth);
                int right = Math.Max(260, Math.Min(344, w / 3));
                int left = w - right - 20;
                int brandHeight = compact ? 116 : 136;
                int cardsTop = 152 + brandHeight + 20;
                int cardsHeight = compact ? 330 : 410;
                int noticeTop = cardsTop + cardsHeight + 20;
                int contentHeight = noticeTop + 52;
                content.SetBounds(28, 20, w, contentHeight);
                canvas.AutoScrollMinSize = new Size(w + 56, contentHeight + 36);
                title.SetBounds(0, 0, w, 38); subtitle.SetBounds(0, 44, w, 24);
                tab.SetBounds(16, 90, 150, 42); future.SetBounds(185, 90, 260, 42);
                rule.SetBounds(0, 132, w, 1); underline.SetBounds(0, 130, 152, 3);
                brand.SetBounds(0, 152, w, brandHeight);
                licenseCard.SetBounds(0, cardsTop, left, cardsHeight); info.SetBounds(left + 20, cardsTop, right, cardsHeight);
                notice.SetBounds(0, noticeTop, w, 52);
            }
            canvas.Resize += (_, __) => LayoutPage();
            LayoutPage();
            LoadState();
        }

        private void LoadState()
        {
            if (!_isAdmin)
            {
                _state.Text = "Yopiq";
                _expiry.Text = "-";
                _expiryState.Text = "Faqat administrator uchun";
                _license.Text = _activated.Text = _device.Text = "-";
                return;
            }
            bool valid = _activation.TryGetValidLocalActivation(out LocalActivationRecord? record, out string message) && record != null;
            _deviceId = valid ? record!.DeviceId : _activation.GetDeviceId();
            _device.Text = _deviceId;
            _license.Text = valid ? MaskKey(record!.LicenseKey) : "-";
            _activated.Text = valid ? FormatDate(record!.ActivatedAtUtc, true) : "-";
            _expiry.Text = valid ? FormatDate(record!.ExpiresAtUtc, false) : "-";
            _state.Text = valid ? "Faol" : "Faol emas";
            _expiryState.Text = valid ? "Litsenziya faol" : message;
            _expiryState.AutoEllipsis = true;
            Color color = valid ? Color.FromArgb(0, 116, 77) : Color.FromArgb(178, 52, 52);
            _state.ForeColor = _expiry.ForeColor = _expiryState.ForeColor = color;
            _state.BackColor = _expiryPanel.BackColor = valid ? Color.FromArgb(236, 249, 242) : Color.FromArgb(255, 242, 242);
        }

        private static string FormatDate(string? value, bool includeTime)
        {
            if (string.IsNullOrWhiteSpace(value)) return includeTime ? "-" : "Cheklanmagan";
            if (!DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTime date))
                return value;
            return includeTime ? date.ToString("dd.MM.yyyy, HH:mm 'UTC'") : date.ToString("dd.MM.yyyy");
        }

        private static string MaskKey(string key) =>
            key.Length <= 4 ? new string('•', key.Length) : new string('•', 12) + key.Substring(key.Length - 4);

        private void CopyText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                MessageBox.Show("Nusxalash uchun ma'lumot mavjud emas.", "Ogohlantirish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                Clipboard.SetText(text);
                MessageBox.Show("Ma'lumot nusxalandi.", "Tayyor", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (ExternalException ex)
            {
                MessageBox.Show($"Nusxalashda xatolik: {ex.Message}", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Label Caption(string text)
        {
            Label label = TextLabel(text, 8.5f);
            label.ForeColor = Muted;
            return label;
        }
        private static Label TextLabel(string text, float size, FontStyle style = FontStyle.Regular) =>
            new Label { Text = text, Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), size, style),
                ForeColor = Ink, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
        private static Button Button(string text, bool primary)
        {
            var button = new Button { Text = text, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand,
                Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 9), BackColor = primary ? Purple : Color.White,
                ForeColor = primary ? Color.White : Ink };
            button.FlatAppearance.BorderSize = primary ? 0 : 1;
            button.FlatAppearance.BorderColor = Border;
            button.Resize += (_, __) =>
            {
                if (button.Width < 12 || button.Height < 12) return;
                using var path = Rounded(button.ClientRectangle, 6);
                Region? old = button.Region;
                button.Region = new Region(path);
                old?.Dispose();
            };
            return button;
        }
        private static Panel Card()
        {
            var panel = new Panel { BackColor = Color.White };
            panel.Paint += (_, e) =>
            {
                if (panel.Width < 16 || panel.Height < 16) return;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using var path = Rounded(new Rectangle(0, 0, panel.Width - 1, panel.Height - 1), 8);
                using var pen = new Pen(Border);
                e.Graphics.DrawPath(pen, path);
            };
            panel.Resize += (_, __) =>
            {
                if (panel.Width < 16 || panel.Height < 16) return;
                using var path = Rounded(panel.ClientRectangle, 8);
                Region? old = panel.Region;
                panel.Region = new Region(path);
                old?.Dispose();
            };
            return panel;
        }
        private static GraphicsPath Rounded(Rectangle rect, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}

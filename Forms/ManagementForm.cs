using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using SantexnikaSRM.Models;
using SantexnikaSRM.Utils;

namespace SantexnikaSRM.Forms
{
    public class ManagementForm : Form
    {
        private readonly AppUser _user;
        private readonly Panel _host = new Panel();
        private readonly Button _usersTab = new Button(), _backupTab = new Button();
        private UserManagementForm? _users;
        private BackupRestoreForm? _backup;
        private bool _backupSelected;
        private static readonly Color Purple = Color.FromArgb(93, 95, 239);
        private static readonly Color Muted = Color.FromArgb(91, 109, 133);

        public ManagementForm(AppUser user)
        {
            _user = user;
            Text = "Boshqaruv";
            BackColor = Color.FromArgb(245, 247, 250);
            Size = new Size(1200, 800);
            DoubleBuffered = true;

            var title = new Label
            {
                Text = "Boshqaruv",
                Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 22, FontStyle.Bold),
                ForeColor = Color.FromArgb(25, 39, 64)
            };
            var subtitle = new Label
            {
                Text = "Foydalanuvchilar, zaxira nusxalar va ma'lumotlarni tiklash",
                Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 9),
                ForeColor = Muted
            };
            ConfigureTab(_usersTab, "Foydalanuvchilar");
            ConfigureTab(_backupTab, "Backup / Restore");
            _usersTab.Click += (_, __) => SelectPage(false);
            _backupTab.Click += (_, __) => SelectPage(true);
            Controls.AddRange(new Control[] { title, subtitle, _usersTab, _backupTab, _host });
            void LayoutPage()
            {
                int width = Math.Max(1, ClientSize.Width - 56);
                title.SetBounds(28, 20, width, 38);
                subtitle.SetBounds(28, 65, width, 22);
                _usersTab.SetBounds(28, 108, 172, 48);
                _backupTab.SetBounds(200, 108, 174, 48);
                _host.SetBounds(28, 176, width, Math.Max(1, ClientSize.Height - 176));
            }
            Resize += (_, __) => LayoutPage();
            LayoutPage();
            SelectPage(false);
        }

        private void SelectPage(bool backup)
        {
            Form page;
            if (backup)
                page = _backup ??= new BackupRestoreForm(_user, true);
            else
                page = _users ??= new UserManagementForm(_user, true);

            if (page.Parent == null)
            {
                page.TopLevel = false;
                page.FormBorderStyle = FormBorderStyle.None;
                page.MinimumSize = Size.Empty;
                page.Dock = DockStyle.Fill;
                _host.Controls.Add(page);
            }
            _backupSelected = backup;
            if (_users != null) _users.Visible = !backup;
            if (_backup != null) _backup.Visible = backup;
            page.Show();
            page.BringToFront();
            _usersTab.ForeColor = backup ? Muted : Purple;
            _backupTab.ForeColor = backup ? Purple : Muted;
            _usersTab.Invalidate();
            _backupTab.Invalidate();
        }

        private void ConfigureTab(Button button, string text)
        {
            button.Text = text;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.BackColor = BackColor;
            button.Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Bold);
            button.TextAlign = ContentAlignment.MiddleLeft;
            button.Padding = new Padding(42, 0, 0, 0);
            button.Cursor = Cursors.Hand;
            button.Paint += (_, e) =>
            {
                bool selected = button == _backupTab ? _backupSelected : !_backupSelected;
                string asset = button == _backupTab ? "pdf-nav-backup.png" : "pdf-nav-users.png";
                Image? icon = BrandingAssets.TryLoadAssetImage(asset);
                if (icon != null)
                {
                    Color color = selected ? Purple : Muted;
                    using var attributes = new ImageAttributes();
                    attributes.SetColorMatrix(new ColorMatrix(new[]
                    {
                        new float[] { 0, 0, 0, 0, 0 },
                        new float[] { 0, 0, 0, 0, 0 },
                        new float[] { 0, 0, 0, 0, 0 },
                        new float[] { 0, 0, 0, 1, 0 },
                        new float[] { color.R / 255f, color.G / 255f, color.B / 255f, 0, 1 }
                    }));
                    e.Graphics.DrawImage(icon, new Rectangle(16, 15, 18, 18), 0, 0, icon.Width, icon.Height, GraphicsUnit.Pixel, attributes);
                }
                if (selected)
                {
                    using var brush = new SolidBrush(Purple);
                    e.Graphics.FillRectangle(brush, 0, button.Height - 3, button.Width, 3);
                }
            };
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using SantexnikaSRM.Data;
using SantexnikaSRM.Models;
using SantexnikaSRM.Utils;

namespace SantexnikaSRM.Forms
{
    public class UserManagementForm : Form
    {
        private readonly DatabaseHelper _dbHelper = new DatabaseHelper();
        private readonly AppUser _currentUser;

        private readonly Panel _content = new Panel();
        private readonly DataGridView _grid = new DataGridView();
        private readonly TextBox _txtUsername = new TextBox();
        private readonly TextBox _txtPassword = new TextBox();
        private readonly ComboBox _cmbRole = new ComboBox();
        private readonly Button _btnAdd = new Button();
        private readonly Button _btnUpdate = new Button();
        private readonly Button _btnDelete = new Button();
        private readonly Label _lblUserCount = new Label();
        private readonly Label _lblPasswordHint = new Label();

        private int? _selectedUserId;
        private string _selectedUserRole = string.Empty;
        private AppUser? _selectedUser;
        private bool _loadingUsers;
        private readonly bool _embedded;

        public UserManagementForm(AppUser currentUser, bool embedded = false)
        {
            _currentUser = currentUser;
            _embedded = embedded;

            if (!string.Equals(_currentUser.Role, DatabaseHelper.RoleAdmin, StringComparison.OrdinalIgnoreCase))
            {
                throw new Exception("Faqat admin foydalanuvchi akkauntlarni boshqara oladi.");
            }

            InitializeComponent();
            if (!_embedded) SantexnikaSRM.Utils.FormFx.EnsureFitsScreen(this);
            LoadUsers();
        }

        private void InitializeComponent()
        {
            Text = "Foydalanuvchilar";
            Size = new Size(1200, 800);
            MinimumSize = new Size(760, 620);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(245, 247, 250);
            Font = UiTheme.BodyFont;
            DoubleBuffered = true;

            Panel canvas = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = BackColor };
            _content.BackColor = Color.Transparent;
            canvas.Controls.Add(_content);
            Controls.Add(canvas);

            Panel header = new Panel { Height = 90, BackColor = Color.Transparent };
            Label lblTitle = new Label
            {
                Text = "Foydalanuvchilar",
                AutoSize = true,
                Left = 0,
                Top = 0,
                Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 22, FontStyle.Bold),
                ForeColor = Color.FromArgb(25, 39, 64)
            };
            Label lblSub = new Label
            {
                Text = "Tizim foydalanuvchilari va rollarini boshqarish",
                AutoSize = true,
                Left = 0,
                Top = 46,
                Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 9),
                ForeColor = Color.FromArgb(91, 109, 133)
            };
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSub);

            Panel editorCard = BuildEditorCard();
            Panel listCard = BuildListCard();

            _content.Controls.Add(listCard);
            _content.Controls.Add(editorCard);
            _content.Controls.Add(header);

            Action applyLayout = () =>
            {
                int margin = _embedded ? 0 : 28;
                int top = _embedded ? 0 : 20;
                int headerHeight = _embedded ? 0 : 90;
                int w = Math.Max(700, canvas.ClientSize.Width - margin * 2);
                int h = Math.Max(headerHeight + 530, canvas.ClientSize.Height - top);
                _content.SetBounds(margin, top, w, h);
                canvas.AutoScrollMinSize = new Size(_content.Right + margin, _content.Bottom);
                header.Visible = !_embedded;
                header.SetBounds(0, 0, w, 80);
                editorCard.SetBounds(0, headerHeight, w, 192);
                listCard.SetBounds(0, headerHeight + 216, w, h - headerHeight - 216);
            };

            canvas.Resize += (s, e) => applyLayout();
            Load += (s, e) => applyLayout();
            Shown += (s, e) => applyLayout();
            applyLayout();
        }

        private Panel BuildEditorCard()
        {
            Panel card = NewCard();

            Panel bar = NewBar("Yangi foydalanuvchi qo'shish", UiTheme.Primary, Color.FromArgb(0, 91, 128), "\uE77B");
            bar.Dock = DockStyle.Top;

            Panel body = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(24, 16, 18, 16) };

            Label lblUsername = NewCaption("Login", 0, 24);
            Panel userWrap = NewInputWrap();
            userWrap.SetBounds(0, 48, 290, 46);
            StyleTextBox(_txtUsername, "Login kiriting");
            userWrap.Controls.Add(_txtUsername);

            Label lblPassword = NewCaption("Parol", 306, 18);
            Panel passWrap = NewInputWrap();
            passWrap.SetBounds(306, 48, 290, 46);
            StyleTextBox(_txtPassword, "Yangi parol (ixtiyoriy)");
            _txtPassword.UseSystemPasswordChar = true;
            passWrap.Controls.Add(_txtPassword);

            Label lblRole = NewCaption("Rol", 612, 18);
            Panel roleWrap = NewInputWrap();
            roleWrap.SetBounds(612, 48, 270, 46);
            _cmbRole.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbRole.FlatStyle = FlatStyle.Flat;
            _cmbRole.BackColor = Color.White;
            _cmbRole.ForeColor = Color.FromArgb(42, 58, 84);
            _cmbRole.Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 9.5f);
            _cmbRole.Left = 10;
            _cmbRole.Top = 8;
            _cmbRole.Width = 250;
            _cmbRole.Items.Add(DatabaseHelper.RoleAdmin);
            _cmbRole.Items.Add(DatabaseHelper.RoleSeller);
            _cmbRole.SelectedIndex = 1;
            roleWrap.Controls.Add(_cmbRole);

            _btnAdd.Text = "Qo'shish";
            _btnAdd.Click += BtnAdd_Click;
            ButtonStyle(_btnAdd, Color.FromArgb(93, 95, 239), Color.FromArgb(93, 95, 239));
            _btnAdd.SetBounds(840, 48, 98, 46);

            _btnUpdate.Text = "Saqlash";
            _btnUpdate.Click += BtnUpdate_Click;
            ButtonStyle(_btnUpdate, Color.FromArgb(232, 237, 245), Color.FromArgb(232, 237, 245));
            _btnUpdate.SetBounds(950, 48, 98, 46);

            _btnDelete.Text = "O'chirish";
            _btnDelete.Click += BtnDelete_Click;
            ButtonStyle(_btnDelete, Color.FromArgb(232, 237, 245), Color.FromArgb(232, 237, 245));
            _btnDelete.SetBounds(1060, 48, 106, 46);

            body.Controls.Add(lblUsername);
            body.Controls.Add(userWrap);
            body.Controls.Add(lblPassword);
            body.Controls.Add(passWrap);
            body.Controls.Add(lblRole);
            body.Controls.Add(roleWrap);
            body.Controls.Add(_btnAdd);
            body.Controls.Add(_btnUpdate);
            body.Controls.Add(_btnDelete);
            Label hint = new Label
            {
                Text = "Saqlash yoki o'chirish uchun ro'yxatdan foydalanuvchini tanlang.",
                Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 8.5f),
                ForeColor = Color.FromArgb(91, 109, 133),
                AutoSize = false
            };
            body.Controls.Add(hint);

            body.Resize += (s, e) =>
            {
                int pad = 20;
                int gap = 12;
                int buttonWidth = body.ClientSize.Width < 950 ? 92 : 112;
                int available = body.ClientSize.Width - 2 * pad - 3 * buttonWidth - 5 * gap;
                int w = Math.Max(85, available / 3);
                int x1 = pad, x2 = x1 + w + gap, x3 = x2 + w + gap;
                lblUsername.SetBounds(x1, 18, w, 20);
                lblPassword.SetBounds(x2, 18, w, 20);
                lblRole.SetBounds(x3, 18, w, 20);
                userWrap.SetBounds(x1, 44, w, 40);
                passWrap.SetBounds(x2, 44, w, 40);
                roleWrap.SetBounds(x3, 44, w, 40);
                _txtUsername.Width = Math.Max(1, w - 24);
                _txtPassword.Width = Math.Max(1, w - 24);
                _cmbRole.Width = Math.Max(1, w - 24);
                int start = x3 + w + gap;
                _btnAdd.SetBounds(start, 44, buttonWidth, 40);
                _btnUpdate.SetBounds(start + buttonWidth + gap, 44, buttonWidth, 40);
                _btnDelete.SetBounds(start + 2 * (buttonWidth + gap), 44, buttonWidth, 40);
                hint.SetBounds(pad + 24, 97, Math.Max(1, body.ClientSize.Width - pad * 2 - 24), 22);
            };

            card.Controls.Add(body);
            card.Controls.Add(bar);
            return card;
        }

        private Panel BuildListCard()
        {
            Panel card = NewCard();
            Panel bar = NewBar("Foydalanuvchilar ro'yxati", UiTheme.Primary, Color.FromArgb(0, 91, 128), "\uE716");
            bar.Dock = DockStyle.Top;
            _lblUserCount.AutoSize = false;
            _lblUserCount.Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 8, FontStyle.Regular);
            _lblUserCount.ForeColor = Color.FromArgb(91, 109, 133);
            _lblUserCount.BackColor = Color.FromArgb(241, 244, 248);
            _lblUserCount.TextAlign = ContentAlignment.MiddleCenter;
            bar.Controls.Add(_lblUserCount);
            bar.Resize += (_, __) => _lblUserCount.SetBounds(Math.Max(0, bar.Width - 135), 14, 115, 26);

            Panel body = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
            _lblPasswordHint.Text = "Parollar yashirilgan.";
            _lblPasswordHint.Dock = DockStyle.Bottom;
            _lblPasswordHint.Height = 36;
            _lblPasswordHint.Padding = new Padding(24, 0, 0, 0);
            _lblPasswordHint.TextAlign = ContentAlignment.MiddleLeft;
            _lblPasswordHint.Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 8);
            _lblPasswordHint.ForeColor = Color.FromArgb(91, 109, 133);

            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.AllowUserToDeleteRows = false;
            _grid.RowHeadersVisible = false;
            _grid.BorderStyle = BorderStyle.None;
            _grid.BackgroundColor = Color.White;
            _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _grid.MultiSelect = false;
            _grid.EnableHeadersVisualStyles = false;
            _grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            _grid.RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            _grid.CellBorderStyle = DataGridViewCellBorderStyle.None;
            _grid.GridColor = Color.FromArgb(229, 236, 247);
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.ColumnHeadersHeight = 46;
            _grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(237, 242, 248);
            _grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(63, 76, 97);
            _grid.ColumnHeadersDefaultCellStyle.Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 9);
            _grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            _grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(237, 242, 248);
            _grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Color.FromArgb(63, 76, 97);
            _grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(12, 2, 0, 2);
            _grid.DefaultCellStyle.BackColor = Color.White;
            _grid.DefaultCellStyle.ForeColor = Color.FromArgb(40, 54, 75);
            _grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(206, 222, 247);
            _grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(19, 33, 58);
            _grid.DefaultCellStyle.Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 9);
            _grid.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            _grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            _grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = Color.FromArgb(206, 222, 247);
            _grid.AlternatingRowsDefaultCellStyle.SelectionForeColor = Color.FromArgb(19, 33, 58);
            _grid.RowTemplate.Height = 56;
            _grid.SelectionChanged += Grid_SelectionChanged;
            _grid.CellPainting += Grid_CellPainting;
            _grid.CellFormatting += (_, e) =>
            {
                if (e.RowIndex >= 0 && e.ColumnIndex >= 0 && _grid.Columns[e.ColumnIndex].Name == "MaskedPassword")
                {
                    AppUser? user = _grid.Rows[e.RowIndex].DataBoundItem as AppUser;
                    e.Value = user != null && user.Id == _selectedUserId ? user.Password : "••••••••";
                    e.FormattingApplied = true;
                }
            };

            body.Controls.Add(_grid);
            body.Controls.Add(_lblPasswordHint);
            _lblPasswordHint.BringToFront();
            card.Controls.Add(body);
            card.Controls.Add(bar);
            return card;
        }

        private void LoadUsers()
        {
            List<AppUser> users = _dbHelper.GetAllUsers();
            _lblUserCount.Text = $"{users.Count} ta foydalanuvchi";
            _loadingUsers = true;
            try
            {
                _selectedUser = null;
                _selectedUserId = null;
                _selectedUserRole = string.Empty;
                _lblPasswordHint.Text = "Parollar yashirilgan.";
                _grid.DataSource = null;
                _grid.DataSource = users;
                ConfigureGridColumns();
                _txtUsername.Clear();
                _txtPassword.Clear();
                _cmbRole.SelectedItem = DatabaseHelper.RoleSeller;
                _grid.ClearSelection();
                _grid.CurrentCell = null;
            }
            finally
            {
                _loadingUsers = false;
            }
            _grid.Invalidate();
            UpdateActionButtons();
        }

        private void ConfigureGridColumns()
        {
            if (_grid.Columns.Count == 0)
            {
                return;
            }

            _grid.Columns[nameof(AppUser.Id)].HeaderText = "ID";
            _grid.Columns[nameof(AppUser.Id)].FillWeight = 5;

            _grid.Columns[nameof(AppUser.Username)].HeaderText = "Login";
            _grid.Columns[nameof(AppUser.Username)].FillWeight = 31;

            _grid.Columns[nameof(AppUser.Password)].Visible = false;
            if (!_grid.Columns.Contains("MaskedPassword"))
                _grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "MaskedPassword", HeaderText = "Parol", ReadOnly = true });
            _grid.Columns["MaskedPassword"].FillWeight = 31;
            _grid.Columns["MaskedPassword"].DisplayIndex = 2;

            _grid.Columns[nameof(AppUser.Role)].HeaderText = "Rol";
            _grid.Columns[nameof(AppUser.Role)].FillWeight = 16;

            _grid.Columns[nameof(AppUser.MustChangePassword)].HeaderText = "Parolni almashtirish shart";
            _grid.Columns[nameof(AppUser.MustChangePassword)].FillWeight = 17;
            _grid.Columns[nameof(AppUser.MustChangePassword)].ReadOnly = true;
            _grid.Columns[nameof(AppUser.MustChangePassword)].SortMode = DataGridViewColumnSortMode.NotSortable;
            _grid.Columns[nameof(AppUser.MustChangePassword)].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _grid.Columns[nameof(AppUser.MustChangePassword)].DefaultCellStyle.NullValue = false;

            foreach (DataGridViewColumn col in _grid.Columns)
            {
                col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleLeft;
                col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
                col.DefaultCellStyle.Padding = new Padding(12, 0, 0, 0);
                col.SortMode = DataGridViewColumnSortMode.NotSortable;
            }
            _grid.Columns[nameof(AppUser.MustChangePassword)].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
            _grid.Columns[nameof(AppUser.MustChangePassword)].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        }

        private void Grid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
            {
                return;
            }

            string columnName = _grid.Columns[e.ColumnIndex].DataPropertyName;
            if (!string.Equals(columnName, nameof(AppUser.Role), StringComparison.Ordinal)
                && !string.Equals(columnName, nameof(AppUser.MustChangePassword), StringComparison.Ordinal))
            {
                return;
            }
            if (e.Graphics == null)
            {
                return;
            }

            if (string.Equals(columnName, nameof(AppUser.MustChangePassword), StringComparison.Ordinal))
            {
                e.PaintBackground(e.CellBounds, true);
                bool isChecked = false;
                if (e.Value is bool b)
                {
                    isChecked = b;
                }
                else if (e.Value != null && bool.TryParse(Convert.ToString(e.Value), out bool parsed))
                {
                    isChecked = parsed;
                }

                int boxSize = 15;
                Rectangle box = new Rectangle(
                    e.CellBounds.X + ((e.CellBounds.Width - boxSize) / 2),
                    e.CellBounds.Y + ((e.CellBounds.Height - boxSize) / 2),
                    boxSize,
                    boxSize);

                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush fill = new SolidBrush(Color.White))
                using (Pen border = new Pen(Color.FromArgb(95, 114, 145), 1.8f))
                using (GraphicsPath path = RoundedRect(box, 3))
                {
                    e.Graphics.FillPath(fill, path);
                    e.Graphics.DrawPath(border, path);
                }

                if (isChecked)
                {
                    using Pen tick = new Pen(Color.FromArgb(28, 104, 214), 2.2f)
                    {
                        StartCap = LineCap.Round,
                        EndCap = LineCap.Round,
                        LineJoin = LineJoin.Round
                    };
                    Point p1 = new Point(box.X + 3, box.Y + 8);
                    Point p2 = new Point(box.X + 6, box.Y + 11);
                    Point p3 = new Point(box.X + 12, box.Y + 5);
                    e.Graphics.DrawLines(tick, new[] { p1, p2, p3 });
                }

                e.Handled = true;
                return;
            }

            e.PaintBackground(e.CellBounds, true);
            string role = Convert.ToString(e.Value) ?? string.Empty;
            Color bg = role.Equals(DatabaseHelper.RoleAdmin, StringComparison.OrdinalIgnoreCase)
                ? Color.FromArgb(238, 240, 255)
                : Color.FromArgb(238, 244, 251);
            Color fg = role.Equals(DatabaseHelper.RoleAdmin, StringComparison.OrdinalIgnoreCase)
                ? Color.FromArgb(93, 95, 239)
                : Color.FromArgb(42, 94, 151);

            int badgeWidth = Math.Min(61, Math.Max(1, e.CellBounds.Width - 16));
            int badgeLeft = e.CellBounds.X + 12;
            Rectangle badge = new Rectangle(badgeLeft, e.CellBounds.Y + Math.Max(0, (e.CellBounds.Height - 26) / 2), badgeWidth, Math.Min(26, e.CellBounds.Height));
            using (SolidBrush brush = new SolidBrush(bg))
            using (GraphicsPath path = RoundedRect(badge, 5))
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.FillPath(brush, path);
            }

            using Font badgeFont = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 8.5f, FontStyle.Bold);
            TextRenderer.DrawText(
                e.Graphics,
                role,
                badgeFont,
                badge,
                fg,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            e.Handled = true;
        }

        private void Grid_SelectionChanged(object? sender, EventArgs e)
        {
            if (_loadingUsers)
            {
                return;
            }
            AppUser? user = _grid.SelectedRows.Count == 1
                ? _grid.SelectedRows[0].DataBoundItem as AppUser
                : null;
            if (user?.Id == _selectedUserId)
            {
                return;
            }

            _selectedUser = user;
            _selectedUserId = user?.Id;
            _selectedUserRole = user?.Role ?? string.Empty;
            _lblPasswordHint.Text = user == null
                ? "Parollar yashirilgan."
                : "Faqat tanlangan foydalanuvchining paroli ko'rsatilgan.";
            _txtUsername.Text = user?.Username ?? string.Empty;
            _txtPassword.Clear();
            _cmbRole.SelectedItem = user?.Role ?? DatabaseHelper.RoleSeller;
            _grid.Invalidate();
            UpdateActionButtons();
        }

        private void BtnAdd_Click(object? sender, EventArgs e)
        {
            try
            {
                _dbHelper.AddUser(_txtUsername.Text, _txtPassword.Text, _cmbRole.Text);
                LoadUsers();
                UpdateActionButtons();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Xato", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnUpdate_Click(object? sender, EventArgs e)
        {
            if (_selectedUserId == null)
            {
                MessageBox.Show("Tahrirlash uchun foydalanuvchini tanlang.", "Ogohlantirish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string password = _txtPassword.Text.Length == 0 && _selectedUser != null
                    ? _selectedUser.Password
                    : _txtPassword.Text;
                _dbHelper.UpdateUser(_selectedUserId.Value, _txtUsername.Text, password, _cmbRole.Text);
                LoadUsers();
                UpdateActionButtons();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Xato", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnDelete_Click(object? sender, EventArgs e)
        {
            if (_selectedUserId == null)
            {
                MessageBox.Show("O'chirish uchun foydalanuvchini tanlang.", "Ogohlantirish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_selectedUserId.Value == _currentUser.Id)
            {
                MessageBox.Show("Joriy foydalanuvchini o'chirib bo'lmaydi.", "Ogohlantirish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (string.Equals(_selectedUserRole, DatabaseHelper.RoleAdmin, StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Admin foydalanuvchini bu oynadan o'chirish bloklangan.", "Ogohlantirish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                _dbHelper.DeleteUser(_selectedUserId.Value);
                LoadUsers();
                UpdateActionButtons();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Xato", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateActionButtons()
        {
            bool hasSelection = _selectedUserId.HasValue;
            _btnUpdate.Enabled = hasSelection;
            bool canDelete = false;
            if (hasSelection && _selectedUserId.HasValue)
            {
                canDelete = _selectedUserId.Value != _currentUser.Id
                    && !string.Equals(_selectedUserRole, DatabaseHelper.RoleAdmin, StringComparison.OrdinalIgnoreCase);
            }
            _btnDelete.Enabled = canDelete;
        }

        private static void StyleTextBox(TextBox textBox, string placeholder)
        {
            textBox.BorderStyle = BorderStyle.None;
            textBox.BackColor = Color.White;
            textBox.ForeColor = Color.FromArgb(42, 58, 84);
            textBox.Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 9.5f);
            textBox.PlaceholderText = placeholder;
            textBox.Left = 12;
            textBox.Top = 12;
            textBox.Width = 240;
        }

        private static Label NewCaption(string text, int left, int top)
        {
            return new Label
            {
                Text = text,
                Left = left,
                Top = top,
                AutoSize = false,
                Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 8.5f),
                ForeColor = Color.FromArgb(68, 82, 102)
            };
        }

        private static void ButtonStyle(Button button, Color c1, Color c2)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Bold);
            button.ForeColor = c1 == Color.FromArgb(93, 95, 239) ? Color.White : Color.FromArgb(42, 58, 84);
            button.Cursor = Cursors.Hand;
            button.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                Color from = button.Enabled ? c1 : Color.FromArgb(241, 244, 248);
                Color to = button.Enabled ? c2 : Color.FromArgb(241, 244, 248);
                Rectangle bounds = new Rectangle(1, 1, Math.Max(1, button.Width - 3), Math.Max(1, button.Height - 3));
                using LinearGradientBrush brush = new LinearGradientBrush(bounds, from, to, 0f);
                using Pen border = new Pen(Color.FromArgb(227, 232, 239), 1f) { LineJoin = LineJoin.Round };
                using GraphicsPath path = RoundedRect(bounds, 6);
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(border, path);
                TextRenderer.DrawText(e.Graphics, button.Text, button.Font, button.ClientRectangle,
                    button.Enabled ? button.ForeColor : Color.FromArgb(105, 120, 141), TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            };
            button.Resize += (s, e) => button.Region = new Region(RoundedRect(new Rectangle(0, 0, Math.Max(1, button.Width), Math.Max(1, button.Height)), 6));
            button.EnabledChanged += (s, e) => button.Invalidate();
        }

        private static Panel NewCard()
        {
            Panel panel = new Panel { BackColor = Color.White };
            panel.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using SolidBrush fill = new SolidBrush(Color.White);
                using Pen border = new Pen(Color.FromArgb(220, 227, 239));
                using GraphicsPath path = RoundedRect(panel.ClientRectangle, 8);
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(border, path);
            };
            panel.Resize += (s, e) => panel.Region = new Region(RoundedRect(new Rectangle(0, 0, Math.Max(1, panel.Width), Math.Max(1, panel.Height)), 8));
            return panel;
        }

        private static Panel NewBar(string text, Color c1, Color c2, string glyph, string? iconImageFile = null)
        {
            Panel bar = new Panel { Height = 64, BackColor = Color.White };
            bar.Paint += (s, e) =>
            {
                using Pen line = new Pen(Color.FromArgb(227, 232, 239));
                e.Graphics.DrawLine(line, 20, bar.Height - 1, Math.Max(20, bar.Width - 20), bar.Height - 1);
            };

            Image? iconImage = string.IsNullOrWhiteSpace(iconImageFile) ? null : BrandingAssets.TryLoadAssetImage(iconImageFile);
            Control icon;
            if (iconImage != null)
            {
                icon = new PictureBox
                {
                    Width = 20,
                    Height = 20,
                    Left = 20,
                    Top = 17,
                    BackColor = Color.Transparent,
                    SizeMode = PictureBoxSizeMode.Zoom,
                    Image = iconImage
                };
            }
            else
            {
                icon = new Label
                {
                    Text = glyph,
                    Font = UiTheme.IconFont(14),
                    ForeColor = Color.FromArgb(93, 95, 239),
                    AutoSize = false,
                    Width = 20,
                    Height = 20,
                    Left = 20,
                    Top = 22,
                    TextAlign = ContentAlignment.MiddleCenter,
                    BackColor = Color.Transparent
                };
            }

            Label title = new Label
            {
                Text = text,
                AutoSize = true,
                Left = 52,
                Top = 21,
                Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 10, FontStyle.Bold),
                ForeColor = Color.FromArgb(25, 39, 64),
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
                e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                Rectangle bounds = new Rectangle(2, 2, Math.Max(1, p.Width - 5), Math.Max(1, p.Height - 5));
                using SolidBrush fill = new SolidBrush(Color.White);
                using Pen border = new Pen(Color.FromArgb(227, 232, 239), 1f)
                {
                    LineJoin = LineJoin.Round
                };
                using GraphicsPath path = RoundedRect(bounds, 9);
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(border, path);
            };
            p.Resize += (s, e) => p.Region = new Region(RoundedRect(new Rectangle(1, 1, Math.Max(1, p.Width - 2), Math.Max(1, p.Height - 2)), 9));
            return p;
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

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;
using SantexnikaSRM.Models;
using SantexnikaSRM.Services;
using SantexnikaSRM.Utils;

namespace SantexnikaSRM.Forms
{
    public class ExpenseForm : Form
    {
        private readonly ExpenseService _service = new ExpenseService();
        private readonly AppUser _currentUser;

        private readonly DateTimePicker _dtDate = new DateTimePicker();
        private readonly TextBox _txtDateDisplay = new TextBox();
        private readonly TextBox _txtType = new TextBox();
        private readonly TextBox _txtDesc = new TextBox();
        private readonly TextBox _txtAmount = new TextBox();
        private ToolStripDropDown? _datePopup;
        private readonly FlowLayoutPanel _recentList = new FlowLayoutPanel();

        private readonly Panel _content = new Panel();
        private readonly Panel _header = new Panel();
        private readonly TableLayoutPanel _main = new TableLayoutPanel();
        private readonly Panel _recentTableHeader = new Panel();
        private readonly Panel _recentBody = new Panel();
        private readonly Panel _recentFooter = new Panel();

        public ExpenseForm(AppUser currentUser)
        {
            _currentUser = currentUser;
            AuthorizationService.Require(
                AuthorizationService.CanManageExpenses(_currentUser),
                "Rasxod bo'limi faqat admin uchun.");

            InitializeComponent();
            SantexnikaSRM.Utils.FormFx.EnsureFitsScreen(this);
            LoadRecentExpenses();
        }

        private void InitializeComponent()
        {
            Text = "Yangi Rasxod Qo'shish";
            Size = new Size(940, 620);
            MinimumSize = new Size(940, 620);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = SantexnikaSRM.Utils.UiTheme.Background;
            Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 10, FontStyle.Regular);
            DoubleBuffered = true;

            Panel canvas = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent, Padding = Padding.Empty };
            _content.BackColor = Color.Transparent;

            _header.Height = 92;
            _header.BackColor = Color.Transparent;
            Label lblTitle = new Label
            {
                Text = "Rasxodlar",
                AutoSize = false,
                Left = 0,
                Top = 28,
                Height = 32,
                Width = 360,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI Semibold"), 20, FontStyle.Bold),
                ForeColor = SantexnikaSRM.Utils.UiTheme.Text
            };
            Label lblSubTitle = new Label
            {
                Text = "Do‘kon xarajatlarini kiriting va oxirgi yozuvlarni kuzating.",
                AutoSize = false,
                Left = 0,
                Top = 62,
                Height = 22,
                Width = 600,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Regular),
                ForeColor = SantexnikaSRM.Utils.UiTheme.Muted
            };
            _header.Controls.Add(lblTitle);
            _header.Controls.Add(lblSubTitle);

            _main.ColumnCount = 2;
            _main.RowCount = 1;
            _main.Padding = new Padding(0, 10, 0, 0);
            _main.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 547f));
            _main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));

            Panel leftCard = BuildLeftCard();
            Panel rightCard = BuildRightCard();
            leftCard.Margin = new Padding(0, 0, 20, 0);
            rightCard.Margin = new Padding(1, 0, 1, 0);

            _main.Controls.Add(leftCard, 0, 0);
            _main.Controls.Add(rightCard, 1, 0);

            _content.Controls.Add(_main);
            _content.Controls.Add(_header);
            canvas.Controls.Add(_content);
            Controls.Add(canvas);

            canvas.Resize += (s, e) => ArrangeLayout(canvas);
            Shown += (s, e) => ArrangeLayout(canvas);
        }

        private Panel BuildLeftCard()
        {
            Panel card = NewCard();
            Panel titleBar = NewBar("Yangi rasxod", "\uE710", "Xarajat ma’lumotlarini kiriting.", "tile-expenses.png");
            titleBar.Dock = DockStyle.Top;

            Panel body = new Panel { Dock = DockStyle.Fill, Padding = Padding.Empty, BackColor = Color.White };

            Label lblDate = NewCaption("Sana", 0, 18);
            Panel dateWrap = NewInputWrap();
            dateWrap.SetBounds(0, 42, 100, 46);
            _dtDate.Format = DateTimePickerFormat.Custom;
            _dtDate.CustomFormat = "dd.MM.yyyy";
            _dtDate.Width = 1;
            _dtDate.Height = 1;
            _dtDate.Left = -200;
            _dtDate.Top = -200;
            _dtDate.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 11f, FontStyle.Regular);
            _dtDate.CalendarForeColor = Color.FromArgb(40, 52, 74);
            _dtDate.ValueChanged += (s, e) =>
            {
                _txtDateDisplay.Text = _dtDate.Value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
            };
            StyleInputBox(_txtDateDisplay, "dd.MM.yyyy");
            _txtDateDisplay.ReadOnly = true;
            _txtDateDisplay.Cursor = Cursors.Hand;
            _txtDateDisplay.TabStop = false;
            _txtDateDisplay.Text = _dtDate.Value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
            _txtDateDisplay.Click += (s, e) => ShowDatePopup(dateWrap);
            dateWrap.Click += (s, e) => ShowDatePopup(dateWrap);
            dateWrap.Controls.Add(_txtDateDisplay);
            dateWrap.Controls.Add(_dtDate);
            Label dateIcon = NewInputIcon("\uE787");
            dateIcon.Click += (s, e) => ShowDatePopup(dateWrap);
            dateWrap.Controls.Add(dateIcon);

            Label lblType = NewCaption("Turi", 0, 104);
            Panel typeWrap = NewInputWrap();
            typeWrap.SetBounds(0, 128, 100, 41);
            StyleInputBox(_txtType, "Rasxod turini kiriting");
            typeWrap.Controls.Add(_txtType);
            Label lblTypeHint = new Label
            {
                AutoSize = false,
                Height = 18,
                Text = "Masalan: ijara, ish haqi",
                Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 8.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(113, 128, 150),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft
            };

            Label lblDesc = NewCaption("Izoh (ixtiyoriy)", 0, 216);
            Panel descWrap = NewInputWrap();
            descWrap.SetBounds(0, 240, 100, 91);
            StyleInputBox(_txtDesc, "Qo'shimcha ma'lumot");
            _txtDesc.Multiline = true;
            _txtDesc.ScrollBars = ScrollBars.None;
            _txtDesc.Top = 13;
            _txtDesc.Height = 67;
            descWrap.Controls.Add(_txtDesc);

            Label lblAmount = NewCaption("Summa (UZS)", 0, 356);
            Panel amountWrap = NewInputWrap();
            amountWrap.SetBounds(0, 380, 100, 43);
            StyleInputBox(_txtAmount, "0");
            _txtAmount.Text = "0";
            Label currency = new Label
            {
                AutoSize = false,
                Width = 42,
                Height = 24,
                Top = 9,
                Text = "UZS",
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Regular),
                ForeColor = Color.FromArgb(101, 116, 138),
                BackColor = Color.Transparent
            };
            currency.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            currency.Left = amountWrap.Width - 56;
            amountWrap.Resize += (s, e) => currency.Left = amountWrap.ClientSize.Width - 56;
            amountWrap.Controls.Add(_txtAmount);
            amountWrap.Controls.Add(currency);

            Button btnSave = NewActionButton("Saqlash", Color.FromArgb(91, 105, 204), Color.FromArgb(91, 105, 204));
            btnSave.SetBounds(0, 452, 100, 44);
            btnSave.Click += SaveExpense_Click;

            Label lblHint = new Label
            {
                AutoSize = false,
                Height = 22,
                Text = "Saqlangan rasxod o‘ngdagi ro‘yxatda ko‘rinadi.",
                Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 8.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(113, 128, 150),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft
            };
            Label hintIcon = new Label
            {
                AutoSize = false,
                Width = 18,
                Height = 22,
                Text = "\uE946",
                Font = UiTheme.IconFont(12),
                ForeColor = Color.FromArgb(113, 128, 150),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter
            };

            body.Controls.Add(lblDate);
            body.Controls.Add(dateWrap);
            body.Controls.Add(lblType);
            body.Controls.Add(typeWrap);
            body.Controls.Add(lblTypeHint);
            body.Controls.Add(lblDesc);
            body.Controls.Add(descWrap);
            body.Controls.Add(lblAmount);
            body.Controls.Add(amountWrap);
            body.Controls.Add(btnSave);
            body.Controls.Add(hintIcon);
            body.Controls.Add(lblHint);

            Action applyLeftLayout = () =>
            {
                int contentWidth = Math.Min(487, body.ClientSize.Width - 40);
                int left = 20;
                lblDate.SetBounds(left, 18, contentWidth, 20);
                dateWrap.SetBounds(left, 42, contentWidth, 41);
                dateIcon.Left = dateWrap.ClientSize.Width - dateIcon.Width - 12;
                _txtDateDisplay.Width = dateWrap.Width - 58;
                lblType.SetBounds(left, 104, contentWidth, 20);
                typeWrap.SetBounds(left, 128, contentWidth, 41);
                _txtType.Width = typeWrap.Width - 22;
                lblTypeHint.SetBounds(left, 178, contentWidth, 18);
                lblDesc.SetBounds(left, 216, contentWidth, 20);
                descWrap.SetBounds(left, 240, contentWidth, 91);
                _txtDesc.Width = descWrap.Width - 22;
                lblAmount.SetBounds(left, 356, contentWidth, 20);
                amountWrap.SetBounds(left, 380, contentWidth, 43);
                _txtAmount.Width = amountWrap.Width - 76;
                btnSave.SetBounds(left, 452, contentWidth, 44);
                hintIcon.SetBounds(left, 522, 18, 22);
                lblHint.SetBounds(left + 24, 522, contentWidth - 24, 22);
            };
            body.Resize += (s, e) => applyLeftLayout();
            body.SizeChanged += (s, e) => applyLeftLayout();
            applyLeftLayout();

            card.Controls.Add(body);
            card.Controls.Add(titleBar);
            return card;
        }

        private Panel BuildRightCard()
        {
            Panel card = NewCard();
            Panel titleBar = NewBar("Oxirgi rasxodlar", "\uE9D2", "So‘nggi kiritilgan xarajatlar", "tile-expenses.png");
            titleBar.Dock = DockStyle.Top;

            Panel body = _recentBody;
            body.Dock = DockStyle.Fill;
            body.BackColor = Color.White;

            _recentTableHeader.Height = 28;
            _recentTableHeader.BackColor = Color.FromArgb(248, 250, 252);
            _recentTableHeader.Paint += (s, e) =>
            {
                using Pen border = new Pen(Color.FromArgb(232, 237, 244), 1f);
                e.Graphics.DrawLine(border, 0, _recentTableHeader.Height - 1, _recentTableHeader.Width, _recentTableHeader.Height - 1);
            };
            _recentTableHeader.Controls.Add(NewTableHeaderLabel("Sana", 0));
            _recentTableHeader.Controls.Add(NewTableHeaderLabel("Turi", 118));
            _recentTableHeader.Controls.Add(NewTableHeaderLabel("Izoh", 260));
            _recentTableHeader.Resize += (_, __) =>
            {
                foreach (Control control in _recentTableHeader.Controls)
                {
                    if (control is Label label)
                    {
                        if (label.Name == "Sana") label.SetBounds(16, 0, 92, 28);
                        else if (label.Name == "Turi") label.SetBounds(118, 0, 132, 28);
                        else if (label.Name == "Izoh") label.SetBounds(260, 0, Math.Max(80, _recentTableHeader.Width - 400), 28);
                    }
                }
            };

            Label sumHeader = NewTableHeaderLabel("Summa (UZS)", 0);
            sumHeader.Name = "Summa";
            sumHeader.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            sumHeader.TextAlign = ContentAlignment.MiddleRight;
            _recentTableHeader.Controls.Add(sumHeader);
            _recentTableHeader.Resize += (_, __) =>
            {
                sumHeader.SetBounds(Math.Max(300, _recentTableHeader.Width - 120), 0, 108, 28);
            };

            Panel footer = _recentFooter;
            footer.SetBounds(0, 0, 0, 64);
            footer.BackColor = Color.White;
            footer.Paint += (s, e) =>
            {
                using Pen border = new Pen(Color.FromArgb(235, 239, 244), 1f);
                e.Graphics.DrawLine(border, 0, 0, footer.Width, 0);
            };

            Label lblCount = new Label
            {
                Dock = DockStyle.Fill,
                Text = "Jami: 0 ta yozuv",
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(0, 4, 0, 0),
                Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Regular),
                ForeColor = Color.FromArgb(113, 128, 150),
                BackColor = Color.Transparent,
                Name = "lblExpenseCount"
            };
            footer.Controls.Add(lblCount);

            _recentList.Dock = DockStyle.None;
            _recentList.FlowDirection = FlowDirection.TopDown;
            _recentList.WrapContents = false;
            _recentList.AutoScroll = true;
            _recentList.BackColor = Color.White;
            _recentList.Padding = new Padding(0);
            _recentList.Margin = new Padding(0);
            _recentList.SizeChanged += (s, e) => ResizeRecentCards();

            body.Controls.Add(_recentList);
            body.Controls.Add(_recentTableHeader);
            body.Controls.Add(footer);
            body.Resize += (s, e) => ArrangeRecentList(footer);
            ArrangeRecentList(footer);
            card.Controls.Add(body);
            card.Controls.Add(titleBar);
            return card;
        }

        private void SaveExpense_Click(object? sender, EventArgs e)
        {
            try
            {
                string type = _txtType.Text.Trim();
                string desc = _txtDesc.Text.Trim();
                if (string.IsNullOrWhiteSpace(type))
                {
                    MessageBox.Show("Rasxod turini kiriting.", "Ogohlantirish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!double.TryParse(_txtAmount.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double amount))
                {
                    double.TryParse(_txtAmount.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out amount);
                }

                if (amount <= 0)
                {
                    MessageBox.Show("Summa musbat son bo'lishi kerak.", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                _service.Add(new Expense
                {
                    Date = _dtDate.Value,
                    Type = type,
                    Description = desc,
                    AmountUZS = amount
                }, _currentUser);

                MessageBox.Show("Rasxod muvaffaqiyatli saqlandi!", "Tayyor", MessageBoxButtons.OK, MessageBoxIcon.Information);

                _txtType.Clear();
                _txtDesc.Clear();
                _txtAmount.Text = "0";
                _txtType.Focus();
                LoadRecentExpenses();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Xatolik yuz berdi: {ex.Message}", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadRecentExpenses()
        {
            _recentList.SuspendLayout();
            _recentList.Controls.Clear();

            List<Expense> recent = _service.GetLatest(10, _currentUser);
            if (recent.Count == 0)
            {
                Panel empty = BuildEmptyExpensesState();
                empty.Margin = Padding.Empty;
                empty.Tag = "empty";
                _recentList.Controls.Add(empty);
            }
            else
            {
                foreach (Expense item in recent)
                {
                    _recentList.Controls.Add(BuildRecentExpenseCard(item));
                }
            }

            _recentTableHeader.Visible = recent.Count == 0;
            ArrangeRecentList(_recentFooter);
            Label? lblCount = FindExpenseCountLabel();
            if (lblCount != null)
            {
                lblCount.Text = $"Jami: {recent.Count} ta yozuv";
            }

            _recentList.ResumeLayout();
            ResizeRecentCards();
        }

        private Label? FindExpenseCountLabel()
        {
            foreach (Control control in Controls)
            {
                Label? result = FindExpenseCountLabel(control);
                if (result != null)
                {
                    return result;
                }
            }
            return null;
        }

        private static Label? FindExpenseCountLabel(Control parent)
        {
            foreach (Control control in parent.Controls)
            {
                if (control is Label label && label.Name == "lblExpenseCount")
                {
                    return label;
                }

                Label? nested = FindExpenseCountLabel(control);
                if (nested != null)
                {
                    return nested;
                }
            }
            return null;
        }

        private Panel BuildEmptyExpensesState()
        {
            Panel state = new Panel
            {
                BackColor = Color.White,
                Padding = Padding.Empty
            };

            Label icon = new Label
            {
                AutoSize = false,
                Size = new Size(64, 64),
                Text = "\uE9D2",
                Font = UiTheme.IconFont(32),
                ForeColor = Color.FromArgb(126, 143, 169),
                BackColor = Color.FromArgb(244, 246, 250),
                TextAlign = ContentAlignment.MiddleCenter
            };
            icon.Resize += (_, __) =>
            {
                icon.Region = new Region(RoundedRect(new Rectangle(0, 0, icon.Width, icon.Height), 14));
            };

            Label title = new Label
            {
                AutoSize = false,
                Height = 30,
                Text = "Hali rasxod kiritilmagan",
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font(UiTheme.ResolveFontFamily("Segoe UI Semibold"), 13, FontStyle.Bold),
                ForeColor = Color.FromArgb(42, 58, 84),
                BackColor = Color.Transparent
            };

            Label hint = new Label
            {
                AutoSize = false,
                Height = 22,
                Text = "Yangi rasxod saqlangach, ma’lumotlar shu yerda ko‘rinadi.",
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Regular),
                ForeColor = Color.FromArgb(113, 128, 150),
                BackColor = Color.Transparent
            };

            state.Controls.Add(icon);
            state.Controls.Add(title);
            state.Controls.Add(hint);
            state.Resize += (_, __) =>
            {
                int totalHeight = 64 + 10 + 30 + 4 + 22;
                int top = Math.Max(20, (state.ClientSize.Height - totalHeight) / 2);
                icon.SetBounds((state.ClientSize.Width - 64) / 2, top, 64, 64);
                title.SetBounds(0, icon.Bottom + 10, state.ClientSize.Width, 30);
                hint.SetBounds(0, title.Bottom + 4, state.ClientSize.Width, 22);
            };

            return state;
        }

        private Control BuildRecentExpenseCard(Expense item)
        {
            Panel panel = new Panel
            {
                Width = Math.Max(380, _recentList.ClientSize.Width - 6),
                Height = 147,
                Margin = new Padding(0, 0, 0, 17),
                BackColor = Color.FromArgb(250, 252, 255)
            };
            panel.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                Rectangle drawBounds = new Rectangle(1, 1, Math.Max(1, panel.Width - 3), Math.Max(1, panel.Height - 3));
                using SolidBrush fill = new SolidBrush(Color.FromArgb(250, 252, 255));
                using Pen border = new Pen(Color.FromArgb(228, 233, 240), 1f)
                {
                    LineJoin = LineJoin.Round
                };
                using GraphicsPath path = RoundedRect(drawBounds, 8);
                e.Graphics.FillPath(fill, path);
                e.Graphics.DrawPath(border, path);
            };
            panel.Resize += (s, e) => panel.Region = new Region(RoundedRect(new Rectangle(1, 1, Math.Max(1, panel.Width - 2), Math.Max(1, panel.Height - 2)), 8));

            Label lblType = new Label
            {
                AutoSize = false,
                Left = 16,
                Top = 14,
                Height = 24,
                Text = item.Type,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI Semibold"), 11, FontStyle.Bold),
                ForeColor = Color.FromArgb(44, 57, 76),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true
            };

            Label lblDate = new Label
            {
                AutoSize = false,
                Top = 42,
                Height = 18,
                Width = 220,
                Text = item.Date.ToString("dd.MM.yyyy"),
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Regular),
                ForeColor = Color.FromArgb(122, 135, 156),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft
            };

            Label lblDesc = new Label
            {
                Left = 16,
                Top = 64,
                Width = panel.Width - 32,
                Height = 24,
                Text = string.IsNullOrWhiteSpace(item.Description) ? "-" : item.Description,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Regular),
                ForeColor = Color.FromArgb(85, 100, 121),
                BackColor = Color.Transparent
            };

            Panel divider = new Panel
            {
                Left = 16,
                Top = 95,
                Width = panel.Width - 32,
                Height = 1,
                BackColor = Color.FromArgb(226, 233, 243)
            };

            Label lblAmountCaption = new Label
            {
                AutoSize = false,
                Left = 16,
                Top = 106,
                Width = 180,
                Height = 24,
                Text = "Summa",
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 9, FontStyle.Regular),
                ForeColor = Color.FromArgb(101, 116, 138),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleLeft
            };

            Label lblAmount = new Label
            {
                AutoSize = false,
                Top = 104,
                Height = 26,
                Text = $"{item.AmountUZS:N0} UZS",
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI Semibold"), 13, FontStyle.Bold),
                ForeColor = Color.FromArgb(190, 40, 52),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleRight
            };

            Button btnEdit = NewMiniButton("Tahrirlash", Color.FromArgb(242, 244, 255), Color.FromArgb(242, 244, 255));
            Button btnDelete = NewMiniButton("O'chirish", Color.FromArgb(255, 241, 241), Color.FromArgb(255, 241, 241));

            btnEdit.Click += (s, e) =>
            {
                if (ShowExpenseEditDialog(item, out Expense? updated) && updated != null)
                {
                    try
                    {
                        _service.Update(updated, _currentUser);
                        LoadRecentExpenses();
                        MessageBox.Show("Rasxod tahrirlandi.", "Tayyor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Rasxodni tahrirlashda xato: {ex.Message}", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            };

            btnDelete.Click += (s, e) =>
            {
                DialogResult confirm = MessageBox.Show(
                    $"Ushbu rasxodni o'chirasizmi?\n\n{item.Type} - {item.AmountUZS:N0} UZS",
                    "Tasdiqlash",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (confirm != DialogResult.Yes)
                {
                    return;
                }

                try
                {
                    _service.Delete(item.Id, _currentUser);
                    LoadRecentExpenses();
                    MessageBox.Show("Rasxod o'chirildi.", "Tayyor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Rasxodni o'chirishda xato: {ex.Message}", "Xato", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };

            panel.Controls.Add(lblType);
            panel.Controls.Add(lblDate);
            panel.Controls.Add(lblDesc);
            panel.Controls.Add(divider);
            panel.Controls.Add(lblAmountCaption);
            panel.Controls.Add(lblAmount);
            panel.Controls.Add(btnEdit);
            panel.Controls.Add(btnDelete);

            panel.Resize += (s, e) =>
            {
                lblDesc.Width = panel.Width - 32;
                divider.Width = panel.Width - 32;
                int deleteLeft = panel.Width - 16 - 110;
                btnDelete.SetBounds(deleteLeft, 16, 110, 32);
                btnEdit.SetBounds(deleteLeft - 10 - 111, 16, 111, 32);
                lblType.SetBounds(16, 14, Math.Max(120, btnEdit.Left - 28), 24);
                lblDate.SetBounds(16, 42, Math.Max(120, btnEdit.Left - 28), 18);
                lblDesc.SetBounds(16, 64, panel.Width - 32, 24);
                divider.SetBounds(16, 95, panel.Width - 32, 1);
                lblAmountCaption.SetBounds(16, 106, 180, 24);
                lblAmount.SetBounds(200, 104, panel.Width - 216, 26);
            };
            panel.PerformLayout();

            return panel;
        }

        private void ArrangeLayout(Panel canvas)
        {
            int targetWidth = Math.Max(700, canvas.ClientSize.Width - 56);
            int x = (canvas.ClientSize.Width - targetWidth) / 2;
            int contentHeight = Math.Max(620, canvas.ClientSize.Height - 29);
            _content.SetBounds(x, 10, targetWidth, contentHeight);
            _header.SetBounds(0, 0, _content.Width, 92);
            _main.SetBounds(0, 92, _content.Width, _content.Height - 92);
        }

        private void ResizeRecentCards()
        {
            int width = Math.Max(0, _recentList.ClientSize.Width - 2);
            foreach (Control c in _recentList.Controls)
            {
                if (c is Panel p)
                {
                    p.Width = width;
                    if (Equals(p.Tag, "empty"))
                    {
                        p.Height = _recentList.ClientSize.Height;
                    }
                }
            }
        }

        private void ArrangeRecentList(Panel footer)
        {
            int width = Math.Max(0, _recentBody.ClientSize.Width - 40);
            int top = _recentTableHeader.Visible ? 36 : 8;
            _recentTableHeader.SetBounds(20, 8, width, 28);
            _recentList.SetBounds(20, top, width, Math.Max(0, _recentBody.ClientSize.Height - top - 64));
            footer.SetBounds(20, Math.Max(0, _recentBody.ClientSize.Height - 64), width, 64);
            ResizeRecentCards();
        }

        private static void StyleInputBox(TextBox txt, string placeholder)
        {
            txt.BorderStyle = BorderStyle.None;
            txt.BackColor = Color.White;
            txt.ForeColor = Color.FromArgb(47, 61, 84);
            txt.Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 13, FontStyle.Regular);
            txt.PlaceholderText = placeholder;
            txt.Left = 12;
            txt.Top = 15;
            txt.Width = 300;
        }

        private static Label NewCaption(string text, int left, int top)
        {
            return new Label
            {
                Text = text,
                Left = left,
                Top = top,
                AutoSize = true,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI Semibold"), 11, FontStyle.Bold),
                ForeColor = Color.FromArgb(60, 75, 96)
            };
        }

        private static Label NewInputIcon(string glyph)
        {
            return new Label
            {
                AutoSize = false,
                Width = 24,
                Height = 24,
                Top = 8,
                Text = glyph,
                Font = UiTheme.IconFont(14),
                ForeColor = Color.FromArgb(113, 128, 150),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };
        }

        private static Label NewTableHeaderLabel(string text, int left)
        {
            return new Label
            {
                Name = text,
                Text = text,
                Left = left,
                Top = 0,
                Width = text == "Summa (UZS)" ? 108 : 110,
                Height = 28,
                TextAlign = text == "Summa (UZS)" ? ContentAlignment.MiddleRight : ContentAlignment.MiddleLeft,
                Font = new Font(UiTheme.ResolveFontFamily("Segoe UI"), 8.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(113, 128, 150),
                BackColor = Color.Transparent
            };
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
                using GraphicsPath path = RoundedRect(new Rectangle(0, 0, panel.Width - 1, panel.Height - 1), 8);
                e.Graphics.FillPath(brush, path);
                e.Graphics.DrawPath(border, path);
            };
            panel.Resize += (s, e) => panel.Region = new Region(RoundedRect(new Rectangle(0, 0, Math.Max(1, panel.Width), Math.Max(1, panel.Height)), 8));
            return panel;
        }

        private static Panel NewBar(string titleText, string glyph, string subtitle, string iconAsset)
        {
            Panel bar = new Panel { Height = 80, BackColor = Color.White };
            bar.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using Pen border = new Pen(Color.FromArgb(235, 239, 244), 1f);
                e.Graphics.DrawLine(border, 0, bar.Height - 1, bar.Width, bar.Height - 1);
            };

            Label icon = new Label
            {
            Text = glyph,
            Font = UiTheme.IconFont(16),
            ForeColor = Color.FromArgb(91, 105, 204),
            AutoSize = false,
            Width = 22,
            Height = 24,
            Left = 20,
            Top = 20,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.Transparent
            };

            Label title = new Label
            {
                Text = titleText,
                AutoSize = true,
                Left = 52,
                Top = 16,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI Semibold"), 12, FontStyle.Bold),
                ForeColor = Color.FromArgb(42, 58, 84),
                BackColor = Color.Transparent
            };

            Label description = new Label
            {
                Text = subtitle,
                AutoSize = true,
                Left = 20,
                Top = 48,
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8.5f, FontStyle.Regular),
                ForeColor = Color.FromArgb(113, 128, 150),
                BackColor = Color.Transparent
            };

            bar.Controls.Add(icon);
            bar.Controls.Add(title);
            bar.Controls.Add(description);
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
                using Pen border = new Pen(Color.FromArgb(180, 196, 218), 1.5f)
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

        private void ShowDatePopup(Control anchor)
        {
            if (_datePopup != null)
            {
                _datePopup.Close();
                _datePopup.Dispose();
                _datePopup = null;
            }

            MonthCalendar calendar = new MonthCalendar
            {
                MaxSelectionCount = 1,
                ShowToday = true,
                ShowWeekNumbers = false
            };
            calendar.SetDate(_dtDate.Value.Date);
            calendar.DateSelected += (s, e) =>
            {
                _dtDate.Value = e.Start.Date;
                _txtDateDisplay.Text = _dtDate.Value.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
                _datePopup?.Close();
            };

            ToolStripControlHost host = new ToolStripControlHost(calendar)
            {
                Margin = Padding.Empty,
                Padding = Padding.Empty,
                AutoSize = false,
                Size = calendar.Size
            };

            _datePopup = new ToolStripDropDown
            {
                Padding = Padding.Empty,
                Margin = Padding.Empty,
                AutoClose = true
            };
            _datePopup.Items.Add(host);

            Point screen = anchor.PointToScreen(new Point(0, anchor.Height + 2));
            Rectangle wa = Screen.FromControl(this).WorkingArea;
            int popupW = calendar.Width;
            int popupH = calendar.Height;
            int x = Math.Max(wa.Left + 4, Math.Min(screen.X, wa.Right - popupW - 4));
            int y = Math.Max(wa.Top + 4, Math.Min(screen.Y, wa.Bottom - popupH - 4));

            _datePopup.Show(new Point(x, y));
        }

        private static Button NewActionButton(string text, Color c1, Color c2)
        {
            Button b = new Button
            {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                FlatAppearance = { BorderSize = 0 },
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift SemiBold"), 13, FontStyle.Bold),
                ForeColor = Color.White,
                Cursor = Cursors.Hand
            };
            b.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using LinearGradientBrush brush = new LinearGradientBrush(b.ClientRectangle, c1, c2, 0f);
                using GraphicsPath path = RoundedRect(b.ClientRectangle, 8);
                e.Graphics.FillPath(brush, path);
                int textWidth = TextRenderer.MeasureText(b.Text, b.Font).Width;
                int groupWidth = textWidth + 26;
                int groupLeft = (b.ClientSize.Width - groupWidth) / 2;
                Rectangle iconBounds = new Rectangle(groupLeft, (b.ClientSize.Height - 14) / 2, 14, 14);
                using Pen iconPen = new Pen(b.ForeColor, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                e.Graphics.DrawRectangle(iconPen, iconBounds.X + 1, iconBounds.Y + 1, 11, 12);
                e.Graphics.DrawLine(iconPen, iconBounds.X + 2, iconBounds.Y + 1, iconBounds.X + 9, iconBounds.Y + 1);
                e.Graphics.DrawLine(iconPen, iconBounds.X + 8, iconBounds.Y + 1, iconBounds.X + 12, iconBounds.Y + 5);
                e.Graphics.DrawLine(iconPen, iconBounds.X + 4, iconBounds.Y + 8, iconBounds.X + 10, iconBounds.Y + 8);
                e.Graphics.DrawLine(iconPen, iconBounds.X + 4, iconBounds.Y + 8, iconBounds.X + 4, iconBounds.Y + 12);
                e.Graphics.DrawLine(iconPen, iconBounds.X + 10, iconBounds.Y + 8, iconBounds.X + 10, iconBounds.Y + 12);
                Rectangle textBounds = new Rectangle(groupLeft + 22, 0, textWidth + 4, b.ClientSize.Height);
                TextRenderer.DrawText(e.Graphics, b.Text, b.Font, textBounds, b.ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
            };
            b.Resize += (s, e) => b.Region = new Region(RoundedRect(new Rectangle(0, 0, Math.Max(1, b.Width), Math.Max(1, b.Height)), 8));
            return b;
        }

        private static Button NewMiniButton(string text, Color c1, Color c2)
        {
            Button b = new Button
            {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                FlatAppearance = { BorderSize = 0 },
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Segoe UI"), 8.5f, FontStyle.Regular),
                ForeColor = text == "Tahrirlash" ? Color.FromArgb(91, 105, 204) : Color.FromArgb(190, 40, 52),
                Cursor = Cursors.Hand
            };
            b.Paint += (s, e) =>
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
                using LinearGradientBrush brush = new LinearGradientBrush(b.ClientRectangle, c1, c2, 0f);
                using GraphicsPath path = RoundedRect(b.ClientRectangle, 8);
                e.Graphics.FillPath(brush, path);

                int iconX = 12;
                int iconY = b.Height / 2;
                using Pen iconPen = new Pen(b.ForeColor, 1.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                if (text == "Tahrirlash")
                {
                    e.Graphics.DrawLine(iconPen, iconX, iconY + 4, iconX + 8, iconY - 4);
                    e.Graphics.DrawLine(iconPen, iconX + 6, iconY - 6, iconX + 10, iconY - 2);
                    e.Graphics.DrawLine(iconPen, iconX + 1, iconY + 5, iconX + 5, iconY + 5);
                }
                else
                {
                    e.Graphics.DrawRectangle(iconPen, iconX + 1, iconY - 3, 7, 8);
                    e.Graphics.DrawLine(iconPen, iconX, iconY - 4, iconX + 9, iconY - 4);
                    e.Graphics.DrawLine(iconPen, iconX + 3, iconY - 6, iconX + 6, iconY - 6);
                    e.Graphics.DrawLine(iconPen, iconX + 4, iconY - 1, iconX + 4, iconY + 3);
                }

                Rectangle textBounds = new Rectangle(iconX + 12, 0, b.Width - iconX - 12, b.Height);
                TextRenderer.DrawText(e.Graphics, b.Text, b.Font, textBounds, b.ForeColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
            };
            b.Resize += (s, e) => b.Region = new Region(RoundedRect(new Rectangle(0, 0, Math.Max(1, b.Width), Math.Max(1, b.Height)), 8));
            return b;
        }

        private bool ShowExpenseEditDialog(Expense source, out Expense? updated)
        {
            updated = null;
            using Form dialog = new Form
            {
                Text = "Rasxodni tahrirlash",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MinimizeBox = false,
                MaximizeBox = false,
                ClientSize = new Size(520, 300),
                BackColor = Color.FromArgb(245, 248, 252),
                Font = new Font(SantexnikaSRM.Utils.UiTheme.ResolveFontFamily("Bahnschrift"), 10.5f, FontStyle.Regular)
            };

            Label lblDate = new Label { Text = "Sana", Left = 18, Top = 18, Width = 120 };
            DateTimePicker dtDate = new DateTimePicker
            {
                Left = 18,
                Top = 40,
                Width = 220,
                Format = DateTimePickerFormat.Custom,
                CustomFormat = "dd.MM.yyyy HH:mm",
                Value = source.Date
            };

            Label lblType = new Label { Text = "Turi", Left = 18, Top = 78, Width = 120 };
            TextBox txtType = new TextBox { Left = 18, Top = 100, Width = 484, Text = source.Type };

            Label lblDesc = new Label { Text = "Izoh", Left = 18, Top = 138, Width = 120 };
            TextBox txtDesc = new TextBox { Left = 18, Top = 160, Width = 484, Text = source.Description };

            Label lblAmount = new Label { Text = "Summa (UZS)", Left = 18, Top = 198, Width = 140 };
            TextBox txtAmount = new TextBox
            {
                Left = 18,
                Top = 220,
                Width = 220,
                Text = source.AmountUZS.ToString(CultureInfo.InvariantCulture)
            };

            Button btnOk = new Button
            {
                Text = "Saqlash",
                Left = 296,
                Top = 252,
                Width = 100,
                Height = 32,
                DialogResult = DialogResult.OK
            };
            Button btnCancel = new Button
            {
                Text = "Bekor",
                Left = 402,
                Top = 252,
                Width = 100,
                Height = 32,
                DialogResult = DialogResult.Cancel
            };

            dialog.Controls.Add(lblDate);
            dialog.Controls.Add(dtDate);
            dialog.Controls.Add(lblType);
            dialog.Controls.Add(txtType);
            dialog.Controls.Add(lblDesc);
            dialog.Controls.Add(txtDesc);
            dialog.Controls.Add(lblAmount);
            dialog.Controls.Add(txtAmount);
            dialog.Controls.Add(btnOk);
            dialog.Controls.Add(btnCancel);
            dialog.AcceptButton = btnOk;
            dialog.CancelButton = btnCancel;

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return false;
            }

            string type = txtType.Text.Trim();
            if (string.IsNullOrWhiteSpace(type))
            {
                MessageBox.Show("Rasxod turi bo'sh bo'lmasligi kerak.", "Ogohlantirish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!double.TryParse(txtAmount.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double amount) &&
                !double.TryParse(txtAmount.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out amount))
            {
                MessageBox.Show("Summa noto'g'ri formatda.", "Ogohlantirish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (amount <= 0)
            {
                MessageBox.Show("Summa musbat son bo'lishi kerak.", "Ogohlantirish", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            updated = new Expense
            {
                Id = source.Id,
                Date = dtDate.Value,
                Type = type,
                Description = txtDesc.Text.Trim(),
                AmountUZS = amount
            };

            return true;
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

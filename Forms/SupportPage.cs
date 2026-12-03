using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using SantexnikaSRM.Models;
using SantexnikaSRM.Services;

namespace SantexnikaSRM.Forms
{
    internal sealed class SupportPage : UserControl
    {
        private readonly SupportService _service = new SupportService();
        private readonly AppUser _user;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private readonly System.Windows.Forms.Timer _offlineTimer = new System.Windows.Forms.Timer { Interval = 700 };
        private readonly ListBox _tickets = new ListBox { Dock = DockStyle.Fill };
        private readonly TextBox _search = new TextBox { Dock = DockStyle.Fill, PlaceholderText = "Murojaatni qidirish" };
        private readonly ComboBox _filter = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly FlowLayoutPanel _filterBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(12, 4, 0, 0), WrapContents = false };
        private readonly Label _status = new Label { Dock = DockStyle.Top, AutoSize = false, Height = 50, Padding = new Padding(12, 8, 12, 0) };
        private readonly Label _connection = new Label { AutoSize = false, Font = new Font("Segoe UI", 9, FontStyle.Bold), TextAlign = ContentAlignment.MiddleRight };
        private readonly ToolTip _toolTip = new ToolTip();
        private readonly Label _heading = new Label { Dock = DockStyle.Top, Height = 40, Font = new Font("Segoe UI", 13, FontStyle.Bold) };
        private readonly Panel _messages = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        private readonly Label _ticketInfo = new Label { ForeColor = Color.FromArgb(102, 119, 146), AutoEllipsis = true };
        private readonly Label _ticketState = new Label { TextAlign = ContentAlignment.MiddleCenter };
        private readonly TextBox _reply = new TextBox { Dock = DockStyle.Fill, Multiline = true, MaxLength = 10000, ScrollBars = ScrollBars.Vertical };
        private readonly Button _send = new Button { Dock = DockStyle.Right, Width = 120, Text = "Yuborish" };
        private readonly ListBox _attachments = new ListBox { Dock = DockStyle.Fill };
        private readonly Button _attach = new Button { Dock = DockStyle.Right, Width = 150, Text = "Rasm biriktirish" };
        private readonly Button _download = new Button { Dock = DockStyle.Right, Width = 120, Text = "Saqlash" };
        private readonly Panel _attachmentPanel = new Panel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(16, 2, 16, 2), BackColor = Color.White, Visible = false };
        private readonly Label _ticketCount = new Label { ForeColor = Color.FromArgb(102, 119, 146), BackColor = Color.FromArgb(244, 246, 250), TextAlign = ContentAlignment.MiddleCenter };
        private readonly Button _changeState = new Button { Dock = DockStyle.Right, Width = 150, Visible = false };
        private readonly Panel _conversation = new Panel { Dock = DockStyle.Fill };
        private readonly Panel _newTicket = new Panel { Dock = DockStyle.Fill, Visible = false };
        private readonly SplitContainer _split;
        private readonly TextBox _subject = new TextBox { Dock = DockStyle.Top, MaxLength = 200 };
        private readonly TextBox _description = new TextBox { Dock = DockStyle.Fill, Multiline = true, MaxLength = 10000, ScrollBars = ScrollBars.Vertical };
        private readonly ComboBox _category = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly ComboBox _priority = new ComboBox { Dock = DockStyle.Top, DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly Button _create = new Button { Dock = DockStyle.Bottom, Height = 42, Text = "Murojaatni yuborish" };
        private readonly Button _chooseImages = new Button { Dock = DockStyle.Fill };
        private readonly Button _clearImages = new Button { Dock = DockStyle.Right, Width = 105, Text = "Tozalash" };
        private readonly CheckBox _technical = new CheckBox { Dock = DockStyle.Bottom, Height = 32, Text = "Dastur versiyasi va Windows versiyasini yuborishga roziman" };
        private List<SupportTicket> _allTickets = new List<SupportTicket>();
        private bool _busy;
        private int _selectionVersion;
        private long? _replyTicketId;
        private long? _lastClientMessageId;
        private readonly List<string> _newImages = new List<string>();
        private List<SupportMessage> _threadMessages = new List<SupportMessage>();
        private Button _newButton = null!;
        private Button _refresh = null!;
        private static readonly Color Ink = Color.FromArgb(25, 39, 64);
        private static readonly Color Muted = Color.FromArgb(102, 119, 146);
        private static readonly Color Purple = Color.FromArgb(93, 95, 239);
        private static readonly Color Line = Color.FromArgb(222, 229, 239);

        public event EventHandler? BackRequested;

        public SupportPage(AppUser user)
        {
            _user = user;
            Dock = DockStyle.Fill;
            BackColor = Color.FromArgb(245, 247, 250);
            Padding = new Padding(24);
            Font = new Font("Segoe UI", 10);

            var top = new Panel { Dock = DockStyle.Top, Height = 135 };
            var title = new Label { Text = "Qo'llab-quvvatlash", Font = new Font("Segoe UI", 22, FontStyle.Bold), ForeColor = Ink, AutoSize = true, Location = new Point(0, 0) };
            var subtitle = new Label { Text = "Dastur ma'lumotlari va qo'llab-quvvatlash markazi", ForeColor = Muted, AutoSize = true, Location = new Point(0, 46) };
            var back = new Button { Text = "ⓘ  Dastur haqida", Location = new Point(0, 82), Size = new Size(156, 42), FlatStyle = FlatStyle.Flat };
            StyleButton(back, false);
            back.BackColor = BackColor;
            back.ForeColor = Muted;
            back.FlatAppearance.BorderSize = 0;
            var activeTab = new Label { Text = "▤  Qo'llab-quvvatlash", ForeColor = Purple, Font = new Font("Segoe UI", 10, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, Location = new Point(165, 82), Size = new Size(190, 40) };
            var underline = new Panel { BackColor = Purple, Location = new Point(165, 124), Size = new Size(190, 3) };
            var rule = new Panel { BackColor = Line, Height = 1, Dock = DockStyle.Bottom };
            back.Click += (_, __) => BackRequested?.Invoke(this, EventArgs.Empty);
            _connection.Text = "Ulanish tekshirilmoqda";
            _connection.ForeColor = Muted;
            top.Controls.AddRange(new Control[] { title, subtitle, back, activeTab, underline, rule, _connection });
            top.Resize += (_, __) =>
            {
                int left = title.Right + 16;
                int width = Math.Min(190, Math.Max(0, top.ClientSize.Width - left));
                _connection.SetBounds(top.ClientSize.Width - width, 10, width, 28);
                _connection.Visible = width >= 125;
            };

            _status.Text = "Murojaatlarni yuklash uchun yangilang.";
            _offlineTimer.Tick += (_, __) =>
                _status.BackColor = _status.BackColor == Color.FromArgb(255, 232, 232)
                    ? Color.FromArgb(255, 208, 208) : Color.FromArgb(255, 232, 232);
            _split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                SplitterWidth = 20,
                Size = new Size(900, 600),
                Panel1MinSize = 180,
                Panel2MinSize = 300,
                SplitterDistance = 335,
                FixedPanel = FixedPanel.Panel1,
                IsSplitterFixed = true
            };
            var listActions = new Panel { Dock = DockStyle.Bottom, Height = 56, Padding = new Padding(16, 6, 16, 8), BackColor = Color.White };
            _refresh = new Button { Size = new Size(32, 32), Text = "↻", Font = new Font("Segoe UI Symbol", 15), AccessibleName = "Murojaatlarni yangilash" };
            _newButton = new Button { Dock = DockStyle.Bottom, Height = 40, Text = "+  Yangi murojaat" };
            StyleButton(_refresh, false);
            StyleButton(_newButton, true);
            _toolTip.SetToolTip(_refresh, "Murojaatlarni yangilash");
            listActions.Controls.Add(_newButton);
            _split.Panel1.BackColor = Color.White;
            _split.Panel2.BackColor = Color.White;
            _tickets.BorderStyle = BorderStyle.None;
            _tickets.DrawMode = DrawMode.OwnerDrawFixed;
            _tickets.ItemHeight = 108;
            _tickets.DrawItem += DrawTicket;
            _search.BorderStyle = BorderStyle.None;
            _search.BackColor = Color.FromArgb(244, 246, 250);
            _filter.FlatStyle = FlatStyle.Flat;
            _filter.Items.AddRange(new object[] { "Barchasi", "Ochiq", "Yopilgan" });
            _filter.SelectedIndex = 0;
            foreach (string text in new[] { "Barchasi", "Ochiq", "Yopilgan" })
            {
                var button = new Button { Text = text, AutoSize = true, Height = 28, Margin = new Padding(0, 0, 5, 0), Font = new Font("Segoe UI", 9) };
                StyleButton(button, false);
                button.Click += (_, __) => _filter.SelectedItem = text;
                _filterBar.Controls.Add(button);
            }
            void UpdateFilterButtons()
            {
                foreach (Button button in _filterBar.Controls.OfType<Button>())
                {
                    bool selected = button.Text == _filter.Text;
                    button.BackColor = selected ? Color.FromArgb(238, 238, 255) : Color.FromArgb(244, 246, 250);
                    button.ForeColor = selected ? Purple : Muted;
                    button.FlatAppearance.BorderColor = button.BackColor;
                }
            }
            _filter.SelectedIndexChanged += (_, __) => UpdateFilterButtons();
            UpdateFilterButtons();
            var searchPanel = new Panel { Dock = DockStyle.Top, Height = 54, Padding = new Padding(16, 4, 16, 8) };
            var searchBox = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 9, 12, 8), BackColor = Color.FromArgb(244, 246, 250) };
            searchBox.Controls.Add(_search);
            searchPanel.Controls.Add(searchBox);
            var listHeading = new Panel { Dock = DockStyle.Top, Height = 45 };
            var listTitle = new Label
            {
                Text = "Murojaatlarim", ForeColor = Ink, Font = new Font("Segoe UI", 11, FontStyle.Bold),
                Location = new Point(16, 13), AutoSize = true
            };
            _ticketCount.Font = new Font("Segoe UI", 8);
            listHeading.Controls.AddRange(new Control[] { listTitle, _ticketCount, _refresh });
            listHeading.Resize += (_, __) =>
            {
                _refresh.SetBounds(Math.Max(0, listHeading.Width - 48), 6, 32, 32);
                _ticketCount.SetBounds(Math.Max(0, _refresh.Left - 72), 10, 64, 24);
            };
            _ticketCount.Text = "0 ta";
            _split.Panel1.Controls.Add(_tickets);
            _split.Panel1.Controls.Add(_filterBar);
            _split.Panel1.Controls.Add(searchPanel);
            _split.Panel1.Controls.Add(listHeading);
            _split.Panel1.Controls.Add(listActions);

            var replyPanel = new Panel { Dock = DockStyle.Bottom, Height = 130, Padding = new Padding(20, 12, 20, 12), BackColor = Color.White };
            var replyActions = new Panel { Dock = DockStyle.Bottom, Height = 42, Padding = new Padding(0, 6, 0, 0) };
            _send.Dock = DockStyle.Right;
            _attach.Dock = DockStyle.Left;
            replyActions.Controls.Add(_send);
            replyActions.Controls.Add(_attach);
            _reply.PlaceholderText = "Javobingizni yozing...";
            replyPanel.Controls.Add(_reply);
            replyPanel.Controls.Add(replyActions);
            _attachmentPanel.Controls.Add(_attachments);
            _attachmentPanel.Controls.Add(_download);
            _conversation.Controls.Add(_messages);
            _conversation.Controls.Add(_attachmentPanel);
            _conversation.Controls.Add(replyPanel);
            var headingPanel = new Panel { Dock = DockStyle.Top, Height = 90, BackColor = Color.White };
            _heading.Dock = DockStyle.None;
            _heading.ForeColor = Ink;
            _heading.AutoEllipsis = true;
            _ticketInfo.Font = new Font("Segoe UI", 9);
            _ticketState.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            _changeState.Dock = DockStyle.None;
            headingPanel.Controls.AddRange(new Control[] { _heading, _ticketInfo, _ticketState, _changeState });
            headingPanel.Resize += (_, __) =>
            {
                int actionWidth = Math.Min(150, Math.Max(90, headingPanel.Width / 4));
                int right = Math.Max(16, headingPanel.Width - actionWidth - 16);
                _heading.SetBounds(24, 12, Math.Max(1, right - 34), 30);
                _ticketInfo.SetBounds(24, 48, Math.Max(1, right - 34), 25);
                _changeState.SetBounds(right, 12, actionWidth, 32);
                _ticketState.SetBounds(right, 51, actionWidth, 24);
            };
            _conversation.Controls.Add(headingPanel);
            _heading.Text = "Murojaatni tanlang";
            _send.Enabled = false;
            _reply.Enabled = false;
            _attach.Enabled = _download.Enabled = false;
            _changeState.Visible = false;
            _changeState.Enabled = false;

            _category.Items.AddRange(new object[] { "Dastur xatosi", "Savol", "Taklif", "Boshqa" });
            _priority.Items.AddRange(new object[] { "Oddiy", "Yuqori", "Shoshilinch" });
            _category.SelectedIndex = 0;
            _priority.SelectedIndex = 0;
            BuildNewTicketView();
            StyleButton(_send, true);
            StyleButton(_create, true);
            StyleButton(_attach, false);
            StyleButton(_download, false);
            StyleButton(_changeState, false);
            _messages.BackColor = Color.FromArgb(249, 250, 252);
            _messages.Resize += (_, __) => RenderMessages(_threadMessages);
            _reply.BorderStyle = BorderStyle.None;
            _reply.BackColor = Color.FromArgb(244, 246, 250);
            _attachments.BorderStyle = BorderStyle.FixedSingle;
            _split.Panel2.Controls.Add(_conversation);
            Controls.Add(_split);
            Controls.Add(_newTicket);
            Controls.Add(_status);
            Controls.Add(top);
            _status.Visible = false;

            _search.TextChanged += (_, __) => ApplyFilter();
            _filter.SelectedIndexChanged += (_, __) => ApplyFilter();
            _tickets.SelectedIndexChanged += async (_, __) => await ShowSelectedAsync();
            _refresh.Click += async (_, __) => await RunAsync(RefreshAsync);
            _newButton.Click += (_, __) => ShowNewTicket();
            _chooseImages.Click += (_, __) => ChooseImages();
            _clearImages.Click += (_, __) => { _newImages.Clear(); UpdateImageSummary(); };
            _send.Click += async (_, __) => await RunAsync(SendReplyAsync);
            _attach.Click += async (_, __) => await RunAsync(AttachImageAsync);
            _download.Click += async (_, __) => await RunAsync(DownloadImageAsync);
            _changeState.Click += async (_, __) => await RunAsync(ChangeStateAsync);
            _attachments.SelectedIndexChanged += (_, __) => _download.Enabled = !_busy && _attachments.SelectedItem is SupportAttachment;
            _create.Click += async (_, __) => await RunAsync(CreateTicketAsync);
            RenderMessages(_threadMessages);
        }

        public Task LoadTicketsAsync() => RunAsync(RefreshAsync);

        private void BuildNewTicketView()
        {
            _newTicket.BackColor = BackColor;
            var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = BackColor };
            var cancel = new Button { Text = "Orqaga", Size = new Size(84, 36) };
            StyleButton(cancel, false);
            _create.Dock = DockStyle.None;
            _create.Size = new Size(170, 36);
            StyleButton(_create, true);
            cancel.Click += (_, __) => { if (!_busy) ShowTicketList(); };

            var card = new Panel { BackColor = Color.White };
            var help = new Panel { BackColor = Color.White };
            var privacy = new Panel { BackColor = Color.White };
            var title = FormLabel("Yangi murojaat", 13, true);
            var introduction = FormLabel("Muammoni batafsil yozing. Javob va murojaat holatini shu bo'limda kuzating.", 9);
            introduction.ForeColor = Muted;
            var categoryLabel = FormLabel("Murojaat turi *", 9, true);
            var priorityLabel = FormLabel("Ustuvorlik", 9, true);
            var subjectLabel = FormLabel("Mavzu *", 9, true);
            var descriptionLabel = FormLabel("Batafsil tavsif *", 9, true);
            var privacyHint = FormLabel("Faqat roziligingiz bilan. Parol va litsenziya kaliti kiritilmaydi.", 8);
            privacyHint.ForeColor = Muted;
            var requiredHint = FormLabel("* Majburiy maydonlar", 8);
            requiredHint.ForeColor = Muted;
            _technical.Dock = DockStyle.None;
            _technical.Text = "Texnik ma'lumotlarni ilova qilish";
            _technical.ForeColor = Ink;
            _subject.Dock = _description.Dock = _category.Dock = _priority.Dock = DockStyle.None;
            _subject.PlaceholderText = "Murojaatingizni qisqa ifodalang";
            _description.PlaceholderText = "Muammo qachon va qaysi bo'limda yuz berdi?\r\nBajargan amallaringiz va xatolik matnini yozing.";
            _subject.BorderStyle = _description.BorderStyle = BorderStyle.None;
            _subject.BackColor = _description.BackColor = Color.White;
            _category.BackColor = _priority.BackColor = Color.White;
            _category.FlatStyle = _priority.FlatStyle = FlatStyle.Flat;
            var categoryField = FormField(_category, false);
            var priorityField = FormField(_priority, false);
            var subjectField = FormField(_subject, false);
            var descriptionField = FormField(_description, true);
            var images = new Panel { BackColor = Color.White, Padding = new Padding(1) };
            StyleButton(_chooseImages, false);
            StyleButton(_clearImages, false);
            _chooseImages.FlatAppearance.BorderSize = 0;
            _chooseImages.ForeColor = Purple;
            _chooseImages.TextAlign = ContentAlignment.MiddleLeft;
            _chooseImages.Padding = new Padding(14, 0, 0, 0);
            _chooseImages.Font = new Font("Segoe UI", 9, FontStyle.Bold);
            images.Controls.Add(_chooseImages);
            images.Controls.Add(_clearImages);
            _clearImages.Visible = false;
            images.Paint += (_, e) =>
            {
                using var pen = new Pen(Color.FromArgb(186, 184, 238)) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
                e.Graphics.DrawRectangle(pen, 0, 0, images.Width - 1, images.Height - 1);
            };
            UpdateImageSummary();
            card.Controls.AddRange(new Control[] { title, introduction, categoryLabel, priorityLabel, subjectLabel,
                descriptionLabel, categoryField, priorityField, subjectField, descriptionField, images, _technical, privacyHint,
                requiredHint, cancel, _create });
            AddStepsGuide(help);
            AddGuide(privacy, "Maxfiy ma'lumotlarni asrang",
                "Parol, litsenziya kaliti va mijozlarning shaxsiy ma'lumotlarini yubormang.");
            scroll.Controls.AddRange(new Control[] { card, help, privacy });
            _newTicket.Controls.Add(scroll);

            void LayoutForm()
            {
                int available = Math.Max(360, scroll.ClientSize.Width);
                bool narrow = available < 850;
                int guideWidth = narrow ? available : Math.Min(312, Math.Max(240, available / 4));
                int cardWidth = narrow ? available : available - guideWidth - 20;
                int inside = Math.Max(1, cardWidth - 48);
                int half = Math.Max(1, (inside - 16) / 2);
                int cardHeight = Math.Max(525, scroll.ClientSize.Height - 24);
                int descriptionHeight = cardHeight - 400;
                card.SetBounds(0, 12, cardWidth, cardHeight);
                title.SetBounds(24, 16, inside, 28);
                introduction.SetBounds(24, 47, inside, 25);
                categoryLabel.SetBounds(24, 75, half, 21);
                priorityLabel.SetBounds(40 + half, 75, half, 21);
                categoryField.SetBounds(24, 98, half, 30);
                priorityField.SetBounds(40 + half, 98, half, 30);
                subjectLabel.SetBounds(24, 132, inside, 21);
                subjectField.SetBounds(24, 155, inside, 30);
                descriptionLabel.SetBounds(24, 188, inside, 21);
                descriptionField.SetBounds(24, 211, inside, descriptionHeight);
                int imageTop = 211 + descriptionHeight + 10;
                images.SetBounds(24, imageTop, inside, 50);
                _technical.SetBounds(24, imageTop + 56, inside, 24);
                privacyHint.SetBounds(47, imageTop + 80, Math.Max(1, inside - 23), 24);
                _create.SetBounds(cardWidth - 194, cardHeight - 52, 170, 36);
                cancel.SetBounds(_create.Left - 94, cardHeight - 52, 84, 36);
                requiredHint.SetBounds(24, cardHeight - 46, Math.Max(1, cancel.Left - 32), 25);
                int helpX = narrow ? 0 : cardWidth + 20;
                int helpY = narrow ? card.Bottom + 16 : 12;
                help.SetBounds(helpX, helpY, guideWidth, 278);
                privacy.SetBounds(helpX, help.Bottom + 16, guideWidth, 120);
                scroll.AutoScrollMinSize = new Size(available, Math.Max(card.Bottom, privacy.Bottom) + 16);
            }
            scroll.Resize += (_, __) => LayoutForm();
            LayoutForm();
        }

        private static Panel FormField(Control input, bool multiline)
        {
            var field = new Panel { BackColor = Color.White };
            field.Controls.Add(input);
            field.Resize += (_, __) =>
            {
                int top = multiline ? 8 : Math.Max(1, (field.ClientSize.Height - input.PreferredSize.Height) / 2);
                input.SetBounds(8, top, Math.Max(1, field.ClientSize.Width - 16),
                    multiline ? Math.Max(1, field.ClientSize.Height - 16) : input.PreferredSize.Height);
            };
            field.Paint += (_, e) =>
            {
                using var pen = new Pen(Line);
                e.Graphics.DrawRectangle(pen, 0, 0, field.Width - 1, field.Height - 1);
            };
            return field;
        }

        private static void AddStepsGuide(Panel panel)
        {
            var heading = FormLabel("Murojaat qanday ishlaydi?", 10, true);
            panel.Controls.Add(heading);
            string[] headings = { "Murojaat yarating", "Holatini kuzating", "Shu yerda javob oling" };
            string[] details =
            {
                "Mavzu, muammo tafsilotlari va kerakli rasmlarni kiriting.",
                "Murojaatlar ro'yxatidan uning holatini ko'ring.",
                "Javoblar va yozishmalar bitta murojaatda saqlanadi."
            };
            for (int i = 0; i < headings.Length; i++)
            {
                int y = 58 + i * 70;
                var number = FormLabel((i + 1).ToString("00"), 9, true);
                number.ForeColor = Purple;
                number.SetBounds(20, y, 26, 22);
                var stepTitle = FormLabel(headings[i], 9, true);
                var stepDetail = FormLabel(details[i], 9);
                stepDetail.ForeColor = Muted;
                stepTitle.SetBounds(48, y, Math.Max(1, panel.Width - 68), 22);
                stepDetail.SetBounds(48, y + 23, Math.Max(1, panel.Width - 68), 45);
                stepTitle.Anchor = stepDetail.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
                panel.Controls.AddRange(new Control[] { number, stepTitle, stepDetail });
            }
            panel.Resize += (_, __) => heading.SetBounds(20, 20, Math.Max(1, panel.Width - 40), 30);
        }

        private static Label FormLabel(string text, float size, bool bold = false) => new Label
        {
            Text = text, ForeColor = Ink, Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular)
        };

        private static void AddGuide(Panel panel, string title, string body)
        {
            var heading = FormLabel(title, 10, true);
            var detail = FormLabel(body, 9);
            detail.ForeColor = Muted;
            panel.Controls.AddRange(new Control[] { heading, detail });
            panel.Resize += (_, __) =>
            {
                heading.SetBounds(20, 20, Math.Max(1, panel.Width - 40), 30);
                detail.SetBounds(20, 58, Math.Max(1, panel.Width - 40), Math.Max(1, panel.Height - 70));
            };
        }

        private static void StyleButton(Button button, bool primary)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderColor = primary ? Purple : Line;
            button.BackColor = primary ? Purple : Color.White;
            button.ForeColor = primary ? Color.White : Ink;
            button.Cursor = Cursors.Hand;
        }

        private void DrawTicket(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || _tickets.Items[e.Index] is not SupportTicket ticket) return;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using var background = new SolidBrush(selected ? Color.FromArgb(238, 238, 255) : Color.White);
            e.Graphics.FillRectangle(background, e.Bounds);
            if (selected)
            {
                using var accent = new SolidBrush(Purple);
                e.Graphics.FillRectangle(accent, e.Bounds.Left, e.Bounds.Top, 3, e.Bounds.Height);
            }
            using var smallFont = new Font("Segoe UI", 8);
            using var boldFont = new Font("Segoe UI", 10, FontStyle.Bold);
            TextRenderer.DrawText(e.Graphics, $"#{ticket.Id}", smallFont, new Rectangle(e.Bounds.X + 16, e.Bounds.Y + 16, e.Bounds.Width - 32, 18), Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(e.Graphics, ticket.Subject, boldFont, new Rectangle(e.Bounds.X + 16, e.Bounds.Y + 40, e.Bounds.Width - 32, 23), Ink, TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(e.Graphics, ticket.Category, smallFont, new Rectangle(e.Bounds.X + 16, e.Bounds.Y + 72, Math.Max(1, e.Bounds.Width - 120), 20), Muted, TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            string state = ticket.ClosedAt.HasValue ? "Yopilgan" : "Ochiq";
            TextRenderer.DrawText(e.Graphics, state, smallFont, new Rectangle(e.Bounds.Right - 100, e.Bounds.Y + 72, 84, 20),
                ticket.ClosedAt.HasValue ? Muted : Purple, TextFormatFlags.Right | TextFormatFlags.SingleLine);
            using var pen = new Pen(Line);
            e.Graphics.DrawLine(pen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            e.DrawFocusRectangle();
        }

        private void ChooseImages()
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Rasmlarni tanlang",
                Filter = "Rasmlar (*.png;*.jpg;*.jpeg;*.webp)|*.png;*.jpg;*.jpeg;*.webp",
                Multiselect = true
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            foreach (string file in dialog.FileNames)
                if (!_newImages.Contains(file, StringComparer.OrdinalIgnoreCase)) _newImages.Add(file);
            UpdateImageSummary();
        }

        private void UpdateImageSummary()
        {
            _chooseImages.Text = _newImages.Count == 0
                ? "Rasm biriktirish\r\nSkrinshot yoki kerakli rasmni tanlang."
                : $"Rasm biriktirish\r\n{_newImages.Count} ta rasm tanlandi (har biri 15 MiB gacha)";
            _clearImages.Visible = _newImages.Count > 0;
        }

        private async Task RunAsync(Func<Task> action)
        {
            if (_busy || _lifetime.IsCancellationRequested)
                return;
            _busy = true;
            _tickets.Enabled = _search.Enabled = _filter.Enabled = _filterBar.Enabled = false;
            _newButton.Enabled = _refresh.Enabled = _chooseImages.Enabled = _clearImages.Enabled = false;
            _send.Enabled = _create.Enabled = _attach.Enabled = _download.Enabled = _changeState.Enabled = false;
            try
            {
                await action();
                if (!IsDisposed) SetStatus("Ulanish mavjud.", false);
            }
            catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                if (!IsDisposed)
                    SetStatus("Server bilan aloqa yo'q. Internetni tekshiring. Yuborgan bo'lsangiz, qayta yuborishdan oldin ro'yxatni yangilang: murojaat yetib borgan bo'lishi mumkin.", true, true);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is System.Text.Json.JsonException || ex is System.IO.IOException || ex is UnauthorizedAccessException)
            {
                if (!IsDisposed) SetStatus(ex.Message, true);
            }
            finally
            {
                _busy = false;
                if (!IsDisposed)
                {
                    _create.Enabled = true;
                    _tickets.Enabled = _search.Enabled = _filter.Enabled = _filterBar.Enabled = true;
                    _newButton.Enabled = _refresh.Enabled = _chooseImages.Enabled = _clearImages.Enabled = true;
                    _send.Enabled = _reply.Enabled = _tickets.SelectedItem is SupportTicket ticket && !ticket.ClosedAt.HasValue;
                    _attach.Enabled = _send.Enabled && _lastClientMessageId.HasValue;
                    _download.Enabled = _attachments.SelectedItem is SupportAttachment;
                    _changeState.Enabled = _tickets.SelectedItem is SupportTicket;
                }
            }
        }

        private void SetStatus(string text, bool error, bool offline = false)
        {
            _offlineTimer.Enabled = offline;
            _connection.Text = error ? (offline ? "●  Aloqa yo'q" : "●  Xatolik") : "●  Ulanish mavjud";
            _connection.ForeColor = error ? Color.DarkRed : Color.FromArgb(0, 122, 82);
            _toolTip.SetToolTip(_connection, text);
            _status.Text = text;
            _status.BackColor = error ? Color.FromArgb(255, 232, 232) : Color.FromArgb(232, 248, 239);
            _status.ForeColor = error ? Color.DarkRed : Color.DarkGreen;
            _status.Visible = error;
        }

        private async Task RefreshAsync()
        {
            long? selected = (_tickets.SelectedItem as SupportTicket)?.Id;
            _allTickets = await _service.GetTicketsAsync(_lifetime.Token);
            ApplyFilter(selected);
        }

        private void ApplyFilter(long? selected = null)
        {
            selected ??= (_tickets.SelectedItem as SupportTicket)?.Id;
            IEnumerable<SupportTicket> filtered = _allTickets.Where(t =>
                t.Subject.Contains(_search.Text.Trim(), StringComparison.OrdinalIgnoreCase));
            if (_filter.SelectedIndex == 1) filtered = filtered.Where(t => !t.ClosedAt.HasValue);
            if (_filter.SelectedIndex == 2) filtered = filtered.Where(t => t.ClosedAt.HasValue);
            _tickets.BeginUpdate();
            _tickets.Items.Clear();
            foreach (SupportTicket ticket in filtered) _tickets.Items.Add(ticket);
            _ticketCount.Text = $"{_tickets.Items.Count} ta";
            for (int i = 0; i < _tickets.Items.Count; i++)
                if (((SupportTicket)_tickets.Items[i]).Id == selected) { _tickets.SelectedIndex = i; break; }
            _tickets.EndUpdate();
        }

        private async Task ShowSelectedAsync()
        {
            int version = ++_selectionVersion;
            if (_tickets.SelectedItem is not SupportTicket ticket)
            {
                _heading.Text = "Murojaatni tanlang";
                RenderMessages(new List<SupportMessage>());
                _ticketInfo.Text = "";
                _ticketState.Text = "";
                _attachments.Items.Clear();
                _attachmentPanel.Visible = false;
                _changeState.Visible = false;
                _lastClientMessageId = null;
                _attach.Enabled = _download.Enabled = false;
                _changeState.Enabled = false;
                _send.Enabled = _reply.Enabled = false;
                return;
            }
            ShowTicketList();
            if (_replyTicketId != ticket.Id)
            {
                _reply.Clear();
                _replyTicketId = ticket.Id;
            }
            _heading.Text = ticket.Subject;
            _ticketInfo.Text = $"#{ticket.Id}  ·  {ticket.Category}  ·  {ticket.Priority} ustuvorlik";
            _ticketState.Text = ticket.ClosedAt.HasValue ? "Yopilgan" : "Ochiq";
            _ticketState.ForeColor = ticket.ClosedAt.HasValue ? Muted : Purple;
            _ticketState.BackColor = Color.FromArgb(243, 244, 250);
            _changeState.Text = ticket.ClosedAt.HasValue ? "Qayta ochish" : "Yopish";
            _changeState.Visible = AuthorizationService.IsAdmin(_user);
            _changeState.Enabled = !_busy;
            RenderMessages(new List<SupportMessage>());
            _attachments.Items.Clear();
            _attachmentPanel.Visible = false;
            _lastClientMessageId = null;
            _attach.Enabled = _download.Enabled = false;
            _send.Enabled = _reply.Enabled = !ticket.ClosedAt.HasValue && !_busy;
            try
            {
                SupportThread thread = await _service.GetMessagesAsync(ticket.Id, _lifetime.Token);
                if (IsDisposed || version != _selectionVersion) return;
                List<SupportMessage> messages = thread.Items!;
                foreach (SupportAttachment attachment in thread.Attachments!) _attachments.Items.Add(attachment);
                RenderMessages(messages);
                _lastClientMessageId = messages.LastOrDefault(m => m.AuthorKind == "client")?.Id;
                _attach.Enabled = !_busy && !ticket.ClosedAt.HasValue && _lastClientMessageId.HasValue;
            }
            catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException)
            {
                if (!IsDisposed && version == _selectionVersion)
                    SetStatus("Server bilan aloqa yo'q. Internetni tekshiring va qayta urinib ko'ring.", true, true);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is System.Text.Json.JsonException)
            {
                if (!IsDisposed && version == _selectionVersion) SetStatus(ex.Message, true);
            }
        }

        private void RenderMessages(List<SupportMessage> messages)
        {
            bool sameMessages = ReferenceEquals(_threadMessages, messages);
            int scrollY = sameMessages ? -_messages.AutoScrollPosition.Y : 0;
            if (!ReferenceEquals(_threadMessages, messages))
                _threadMessages = messages;
            _messages.SuspendLayout();
            _messages.AutoScrollPosition = Point.Empty;
            while (_messages.Controls.Count > 0)
                _messages.Controls[0].Dispose();
            if (messages.Count == 0 && _tickets.SelectedItem is not SupportTicket)
            {
                var empty = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = _messages.BackColor };
                empty.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
                empty.RowStyles.Add(new RowStyle(SizeType.AutoSize));
                empty.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
                var content = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
                var emptyTitle = new Label { Text = "Murojaat tanlanmagan", AutoSize = true, Font = new Font("Segoe UI", 13, FontStyle.Bold), ForeColor = Ink, Anchor = AnchorStyles.None };
                var emptyHint = new Label { Text = "Yozishmalarni ko'rish va javob yozish uchun chapdagi murojaatni tanlang.", AutoSize = true, MaximumSize = new Size(Math.Max(150, _messages.ClientSize.Width - 48), 0), ForeColor = Muted, TextAlign = ContentAlignment.MiddleCenter, Anchor = AnchorStyles.None };
                content.Controls.Add(emptyTitle);
                content.Controls.Add(emptyHint);
                empty.Controls.Add(content, 0, 1);
                _messages.Controls.Add(empty);
                _messages.AutoScrollMinSize = Size.Empty;
                _messages.ResumeLayout();
                return;
            }
            int width = Math.Max(1, _messages.ClientSize.Width - SystemInformation.VerticalScrollBarWidth);
            int bubbleWidth = Math.Max(1, Math.Min(570, width - 48));
            int y = 18;
            foreach (SupportMessage message in messages)
            {
                bool mine = message.AuthorKind != "admin";
                string author = mine ? message.AuthorName : "Qo'llab-quvvatlash";
                int bodyWidth = Math.Max(1, bubbleWidth - 32);
                Size size = TextRenderer.MeasureText(message.Body, Font, new Size(bodyWidth, int.MaxValue),
                    TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding);
                var files = _attachments.Items.OfType<SupportAttachment>().Where(a => a.MessageId == message.Id).ToList();
                int bodyHeight = Math.Max(Font.Height + 4, size.Height + 8);
                int height = Math.Max(76, bodyHeight + 50 + files.Count * 28);
                int x = mine ? Math.Max(0, width - bubbleWidth - 24) : 24;
                var bubble = new Panel
                {
                    BackColor = mine ? Color.FromArgb(238, 238, 255) : Color.White,
                    Bounds = new Rectangle(x, y, bubbleWidth, height)
                };
                var authorLabel = new Label
                {
                    Text = author, Font = new Font("Segoe UI", 9, FontStyle.Bold),
                    ForeColor = mine ? Purple : Ink, AutoEllipsis = true,
                    Bounds = new Rectangle(16, 10, Math.Max(1, bubbleWidth - 130), 22)
                };
                var time = new Label
                {
                    Text = message.CreatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"), ForeColor = Muted,
                    TextAlign = ContentAlignment.MiddleRight, Font = new Font("Segoe UI", 8),
                    Bounds = new Rectangle(Math.Max(0, bubbleWidth - 115), 10, 100, 22)
                };
                var body = new TextBox
                {
                    Text = message.Body, ForeColor = Ink, Font = Font, ReadOnly = true,
                    Multiline = true, BorderStyle = BorderStyle.None, BackColor = bubble.BackColor,
                    Bounds = new Rectangle(16, 36, bodyWidth, bodyHeight)
                };
                bubble.Controls.AddRange(new Control[] { authorLabel, time, body });
                for (int i = 0; i < files.Count; i++)
                {
                    SupportAttachment attachment = files[i];
                    var fileLink = new LinkLabel
                    {
                        Text = "Rasm: " + attachment.FileName,
                        LinkColor = Muted,
                        ActiveLinkColor = Purple,
                        AutoEllipsis = true,
                        Bounds = new Rectangle(16, 40 + bodyHeight + i * 28, bodyWidth, 24)
                    };
                    fileLink.LinkClicked += async (_, __) => await RunAsync(() => DownloadImageAsync(attachment));
                    bubble.Controls.Add(fileLink);
                }
                bubble.Paint += (_, e) =>
                {
                    using var pen = new Pen(mine ? Color.FromArgb(238, 238, 255) : Line);
                    e.Graphics.DrawRectangle(pen, 0, 0, bubble.Width - 1, bubble.Height - 1);
                };
                _messages.Controls.Add(bubble);
                y += height + 16;
            }
            _messages.AutoScrollMinSize = new Size(0, y);
            _messages.ResumeLayout();
            _messages.AutoScrollPosition = new Point(0, scrollY);
        }

        private void ShowNewTicket()
        {
            if (_busy) return;
            _selectionVersion++;
            _split.Visible = false;
            _newTicket.Visible = true;
        }

        private void ShowTicketList()
        {
            _newTicket.Visible = false;
            _split.Visible = true;
            _conversation.Visible = true;
        }

        private async Task CreateTicketAsync()
        {
            if (string.IsNullOrWhiteSpace(_subject.Text) || string.IsNullOrWhiteSpace(_description.Text))
                throw new InvalidOperationException("Mavzu va batafsil tavsifni kiriting.");
            string body = _description.Text.Trim();
            if (_technical.Checked)
                body += $"{Environment.NewLine}{Environment.NewLine}Dastur versiyasi: {Application.ProductVersion.Split('+')[0]}{Environment.NewLine}Windows: {Environment.OSVersion.VersionString}";
            if (body.Length > 10000)
                throw new InvalidOperationException("Tavsif va texnik ma'lumotlar jami 10000 belgidan oshmasligi kerak.");
            foreach (string image in _newImages)
            {
                var file = new FileInfo(image);
                if (!file.Exists || file.Length is 0 or > 15 * 1024 * 1024)
                    throw new InvalidOperationException($"Rasm topilmadi, bo'sh yoki 15 MiB dan katta: {file.Name}");
            }
            SupportCreateResponse created = await _service.CreateAsync(_category.Text, _priority.Text, _subject.Text.Trim(),
                _user.Username, body, _lifetime.Token);
            _subject.Clear();
            _description.Clear();
            _technical.Checked = false;
            ShowTicketList();
            string? imageError = null;
            int sentImages = 0;
            foreach (string image in _newImages)
            {
                try
                {
                    await _service.UploadImageAsync(created.Id, created.MessageId, image, _lifetime.Token);
                    sentImages++;
                }
                catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException ||
                    ex is InvalidOperationException || ex is System.IO.IOException || ex is UnauthorizedAccessException)
                {
                    imageError = $"Murojaat #{created.Id} yaratildi; {sentImages} ta rasm yuborildi. Qolgan rasmlarni yozishmada tekshirib, kerak bo'lsa qayta biriktiring. Xato: {ex.Message}";
                    break;
                }
            }
            _newImages.Clear();
            UpdateImageSummary();
            try
            {
                _allTickets = await _service.GetTicketsAsync(_lifetime.Token);
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException ||
                ex is InvalidOperationException || ex is System.Text.Json.JsonException)
            {
                throw new InvalidOperationException(imageError ?? $"Murojaat #{created.Id} yuborildi, lekin ro'yxat yangilanmadi. Keyinroq yangilang.", ex);
            }
            _search.Clear();
            _filter.SelectedIndex = 0;
            ApplyFilter(created.Id);
            if (imageError != null)
                throw new InvalidOperationException(imageError);
        }

        private async Task SendReplyAsync()
        {
            if (_tickets.SelectedItem is not SupportTicket ticket || ticket.ClosedAt.HasValue)
                throw new InvalidOperationException("Ochiq murojaatni tanlang.");
            if (string.IsNullOrWhiteSpace(_reply.Text))
                throw new InvalidOperationException("Javob matnini kiriting.");
            await _service.ReplyAsync(ticket.Id, _user.Username, _reply.Text.Trim(), _lifetime.Token);
            _reply.Clear();
            try
            {
                await RefreshAsync();
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException ||
                ex is InvalidOperationException || ex is System.Text.Json.JsonException)
            {
                throw new InvalidOperationException("Javob yuborildi, lekin yozishmalar yangilanmadi. Keyinroq yangilang.", ex);
            }
        }

        private async Task AttachImageAsync()
        {
            if (_tickets.SelectedItem is not SupportTicket ticket || ticket.ClosedAt.HasValue || !_lastClientMessageId.HasValue)
                throw new InvalidOperationException("Ochiq murojaatni va yuborilgan xabarni tanlang.");
            using var dialog = new OpenFileDialog
            {
                Title = "Rasmni tanlang",
                Filter = "Rasmlar (*.png;*.jpg;*.jpeg;*.webp)|*.png;*.jpg;*.jpeg;*.webp"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            await _service.UploadImageAsync(ticket.Id, _lastClientMessageId.Value, dialog.FileName, _lifetime.Token);
            try
            {
                await RefreshAsync();
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException ||
                ex is InvalidOperationException || ex is System.Text.Json.JsonException)
            {
                throw new InvalidOperationException("Rasm yuborildi, lekin ro'yxat yangilanmadi. Keyinroq yangilang.", ex);
            }
        }

        private async Task DownloadImageAsync()
        {
            if (_attachments.SelectedItem is not SupportAttachment attachment)
                throw new InvalidOperationException("Saqlash uchun rasmni tanlang.");
            await DownloadImageAsync(attachment);
        }

        private async Task DownloadImageAsync(SupportAttachment attachment)
        {
            using var dialog = new SaveFileDialog { FileName = attachment.FileName, Title = "Rasmni saqlash" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            await _service.DownloadImageAsync(attachment.Id, dialog.FileName, _lifetime.Token);
        }

        private async Task ChangeStateAsync()
        {
            if (!AuthorizationService.IsAdmin(_user) || _tickets.SelectedItem is not SupportTicket ticket)
                throw new InvalidOperationException("Murojaatni o'zgartirishga ruxsat yo'q.");
            using var dialog = new Form
            {
                Text = "Administrator tasdig'i",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MinimizeBox = false,
                MaximizeBox = false,
                ClientSize = new Size(420, 160)
            };
            var description = new Label
            {
                Text = "Qo'llab-quvvatlash uchun alohida tasdiqlash parolini kiriting.",
                Dock = DockStyle.Top,
                Height = 55,
                Padding = new Padding(12, 12, 12, 0)
            };
            var password = new TextBox { Dock = DockStyle.Top, UseSystemPasswordChar = true, MaxLength = 200 };
            var ok = new Button { Text = "Tasdiqlash", DialogResult = DialogResult.OK, Dock = DockStyle.Bottom, Height = 40 };
            dialog.Controls.Add(password);
            dialog.Controls.Add(description);
            dialog.Controls.Add(ok);
            dialog.AcceptButton = ok;
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            if (string.IsNullOrEmpty(password.Text))
                throw new InvalidOperationException("Tasdiqlash parolini kiriting.");
            await _service.SetStateAsync(ticket.Id, !ticket.ClosedAt.HasValue, password.Text, _lifetime.Token);
            password.Clear();
            try
            {
                await RefreshAsync();
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException ||
                ex is InvalidOperationException || ex is System.Text.Json.JsonException)
            {
                throw new InvalidOperationException("Murojaat holati o'zgartirildi, lekin ro'yxat yangilanmadi. Keyinroq yangilang.", ex);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _lifetime.Cancel();
                _lifetime.Dispose();
                _offlineTimer.Dispose();
                _toolTip.Dispose();
                _filter.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}

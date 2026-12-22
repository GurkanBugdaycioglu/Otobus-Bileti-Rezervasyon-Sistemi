using DevExpress.XtraEditors;
using DevExpress.XtraTab;
using OtobusBileti.Entities.Concrete;
using OtobusBileti.Services.Interfaces;
using OtobusBileti.UI.Controls;

namespace OtobusBileti.UI.Forms
{
    public class CustomerMainForm : XtraForm
    {
        private readonly ITripService _tripService;
        private readonly ITicketService _ticketService;
        private readonly User _currentUser;

        private readonly XtraTabControl _tabControl;
        private bool _isTabLoading;

        public bool LoggedOut { get; private set; }

        public CustomerMainForm(ITripService tripService, ITicketService ticketService, IAiAssistantService aiAssistantService, User currentUser)
        {
            _tripService = tripService;
            _ticketService = ticketService;
            _currentUser = currentUser;

            Text = $"Otobüs Bileti Rezervasyon Sistemi - Hoş Geldiniz, {_currentUser.FullName}";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1180, 740);
            MinimumSize = new Size(980, 640);

            var headerPanel = new PanelControl
            {
                Dock = DockStyle.Top,
                Height = 48
            };

            var lblUserInfo = new LabelControl
            {
                Text = $"Giriş yapan hesap: {_currentUser.FullName} ({_currentUser.Email})",
                Location = new Point(16, 16),
                Appearance = { Font = new Font("Segoe UI", 9f, FontStyle.Bold) }
            };

            var btnLogout = new SimpleButton
            {
                Text = "Çıkış Yap",
                Width = 110,
                Height = 30,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(ClientSize.Width - 126, 9)
            };

            btnLogout.Click += (_, _) =>
            {
                var confirm = XtraMessageBox.Show(
                    "Hesabınızdan çıkış yapmak istiyor musunuz?",
                    "Çıkış Onayı",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (confirm != DialogResult.Yes) return;

                LoggedOut = true;
                Close();
            };

            headerPanel.Controls.Add(lblUserInfo);
            headerPanel.Controls.Add(btnLogout);

            _tabControl = new XtraTabControl
            {
                Dock = DockStyle.Fill
            };

            var searchControl = new CustomerTripSearchControl(_tripService, _ticketService, _currentUser.Id);
            var searchTab = new XtraTabPage { Text = "Sefer Ara && Bilet Al" };
            searchTab.Controls.Add(searchControl);

            var myTicketsControl = new CustomerTicketsControl(_ticketService, _currentUser.Id);
            var myTicketsTab = new XtraTabPage { Text = "Biletlerim" };
            myTicketsTab.Controls.Add(myTicketsControl);

            _tabControl.TabPages.Add(searchTab);
            _tabControl.TabPages.Add(myTicketsTab);

            var aiControl = new AiAssistantControl(aiAssistantService);
            var aiTab = new XtraTabPage { Text = "Akıllı Sefer Asistanı" };
            aiTab.Controls.Add(aiControl);

            _tabControl.TabPages.Add(searchTab);
            _tabControl.TabPages.Add(myTicketsTab);
            _tabControl.TabPages.Add(aiTab);

            Controls.Add(_tabControl);
            Controls.Add(headerPanel);

            _tabControl.SelectedPageChanged += async (_, e) =>
            {
                if (_isTabLoading) return;
                _isTabLoading = true;
                try
                {
                    if (e.Page == searchTab)
                        await searchControl.LoadAllUpcomingTripsAsync();
                    else if (e.Page == myTicketsTab)
                        await myTicketsControl.LoadMyTicketsAsync();
                }
                finally
                {
                    _isTabLoading = false;
                }
            };

            Load += async (_, _) => await searchControl.LoadAllUpcomingTripsAsync();
        }
    }
}
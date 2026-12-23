using DevExpress.XtraEditors;
using DevExpress.XtraTab;
using OtobusBileti.Services.Interfaces;
using OtobusBileti.UI.Controls;

namespace OtobusBileti.UI.Forms
{
    public class MainForm : XtraForm
    {
        private readonly IBusService _busService;
        private readonly ITripService _tripService;
        private readonly ITicketService _ticketService;
        private readonly XtraTabControl _tabControl;
        public bool LoggedOut { get; private set; }

        public MainForm(IBusService busService, ITripService tripService, ITicketService ticketService)
        {
            _busService = busService;
            _tripService = tripService;
            _ticketService = ticketService;

            Text = "Otobüs Bileti Rezervasyon Sistemi";
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1200, 740);
            MinimumSize = new Size(1000, 620);

            _tabControl = new XtraTabControl
            {
                Dock = DockStyle.Fill
            };

            Controls.Add(_tabControl);

            var headerPanel = new PanelControl
            {
                Dock = DockStyle.Top,
                Height = 48,
                Padding = new Padding(12, 8, 12, 8)
            };

            var lblRoleInfo = new LabelControl
            {
                Text = "Admin Paneli",
                Dock = DockStyle.Left,
                AutoSizeMode = LabelAutoSizeMode.None,
                Width = 400,
                Appearance = { Font = new Font("Segoe UI", 9f, FontStyle.Bold) }
            };

            var btnLogout = new SimpleButton
            {
                Text = "Çıkış Yap",
                Dock = DockStyle.Right,
                Width = 110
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

            headerPanel.Controls.Add(lblRoleInfo);
            headerPanel.Controls.Add(btnLogout);

            Controls.Add(headerPanel);

            InitializePlaceholderTabs();
        }

        private void InitializePlaceholderTabs()
        {
            var tripControl = new TripManagementControl(_tripService, _busService);
            var tripTab = new XtraTabPage { Text = "Sefer Yönetimi" };
            tripTab.Controls.Add(tripControl);
            var busTab = new XtraTabPage { Text = "Otobüs Yönetimi" };
            busTab.Controls.Add(new BusManagementControl(_busService));
            var ticketSaleControl = new TicketSaleControl(_tripService, _ticketService);
            var ticketSaleTab = new XtraTabPage { Text = "Bilet Satış" };
            ticketSaleTab.Controls.Add(ticketSaleControl);
            var ticketListControl = new TicketListControl(_ticketService);
            var ticketListTab = new XtraTabPage { Text = "Bilet Listesi && İptal" };
            ticketListTab.Controls.Add(ticketListControl);

            _tabControl.TabPages.Add(tripTab);
            _tabControl.TabPages.Add(busTab);
            _tabControl.TabPages.Add(ticketSaleTab);
            _tabControl.TabPages.Add(ticketListTab);

            _tabControl.SelectedPageChanged += async (_, e) =>
            {
                if (_isTabLoading) return;
                _isTabLoading = true;
                try
                {
                    if (e.Page == tripTab)
                        await tripControl.LoadDataAsync();
                    else if (e.Page == ticketSaleTab)
                        await ticketSaleControl.LoadTripsAsync();
                    else if (e.Page == ticketListTab)
                        await ticketListControl.LoadTicketsAsync();
                }
                finally
                {
                    _isTabLoading = false;
                }
            };
            Load += async (_, _) => await tripControl.LoadDataAsync();
        }
        private bool _isTabLoading;
    }
}
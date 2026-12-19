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

            _tabControl.TabPages.Add(tripTab);
            _tabControl.TabPages.Add(busTab);
            _tabControl.TabPages.Add(ticketSaleTab);
            _tabControl.TabPages.Add(new XtraTabPage { Text = "Bilet Listesi && İptal" });

            _tabControl.SelectedPageChanged += async (_, e) =>
            {
                if (e.Page == tripTab)
                    await tripControl.LoadDataAsync();
                else if (e.Page == ticketSaleTab)
                    await ticketSaleControl.LoadTripsAsync();
            };
        }
    }
}
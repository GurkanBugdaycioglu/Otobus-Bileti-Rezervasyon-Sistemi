using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using OtobusBileti.Entities.Enums;
using OtobusBileti.Services.Exceptions;
using OtobusBileti.Services.Interfaces;

namespace OtobusBileti.UI.Controls
{
    public class CustomerTicketsControl : XtraUserControl
    {
        private readonly ITicketService _ticketService;
        private readonly int _currentUserId;

        private readonly GridControl _gridControl;
        private readonly GridView _gridView;
        private readonly SimpleButton _btnCancelSelected;
        private readonly SimpleButton _btnRefresh;

        public CustomerTicketsControl(ITicketService ticketService, int currentUserId)
        {
            _ticketService = ticketService;
            _currentUserId = currentUserId;

            Dock = DockStyle.Fill;
            Padding = new Padding(12);

            var topPanel = new PanelControl { Dock = DockStyle.Top, Height = 58 };

            _btnCancelSelected = new SimpleButton
            {
                Text = "Seçili Bileti İptal Et",
                Location = new Point(16, 15),
                Width = 150
            };

            _btnRefresh = new SimpleButton
            {
                Text = "Biletlerimi Yenile",
                Location = new Point(178, 15),
                Width = 140
            };

            topPanel.Controls.AddRange(new Control[] { _btnCancelSelected, _btnRefresh });

            _gridControl = new GridControl { Dock = DockStyle.Fill };
            _gridView = new GridView(_gridControl);
            _gridControl.MainView = _gridView;
            _gridView.OptionsBehavior.Editable = false;
            _gridView.OptionsView.ShowGroupPanel = false;
            _gridView.OptionsSelection.EnableAppearanceFocusedCell = false;
            _gridView.FocusRectStyle = DrawFocusRectStyle.RowFocus;

            Controls.Add(_gridControl);
            Controls.Add(topPanel);

            _btnCancelSelected.Click += async (_, _) => await CancelSelectedTicketAsync();
            _btnRefresh.Click += async (_, _) => await LoadMyTicketsAsync();
        }

        public async Task LoadMyTicketsAsync()
        {
            var tickets = await _ticketService.GetTicketsByUserAsync(_currentUserId);
            _gridControl.DataSource = tickets.Select(tk => new
            {
                PNR = tk.PnrCode,
                Yolcu = tk.Passenger.FullName,
                Guzergah = $"{tk.Trip.DepartureCity} -> {tk.Trip.ArrivalCity}",
                KalkisZamani = tk.Trip.DepartureTime.ToString("dd.MM.yyyy HH:mm"),
                Otobus = tk.Trip.Bus.BrandModel,
                KoltukNo = tk.SeatNumber,
                Tutar = tk.FinalPrice,
                Durum = tk.Status switch
                {
                    TicketStatus.Sold => "Aktif (Satıldı)",
                    TicketStatus.Reserved => "Rezerve",
                    TicketStatus.Cancelled => "İptal Edildi",
                    _ => tk.Status.ToString()
                },
                SatisTarihi = tk.CreatedDate.ToString("dd.MM.yyyy HH:mm")
            }).ToList();

            _gridView.PopulateColumns();
            if (_gridView.Columns["Tutar"] != null) _gridView.Columns["Tutar"].DisplayFormat.FormatString = "N2";
            _gridView.BestFitColumns();
        }

        private async Task CancelSelectedTicketAsync()
        {
            if (_gridView.FocusedRowHandle < 0)
            {
                XtraMessageBox.Show("Lütfen iptal etmek istediğiniz bileti listeden seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var pnr = _gridView.GetRowCellValue(_gridView.FocusedRowHandle, "PNR")?.ToString();
            if (string.IsNullOrWhiteSpace(pnr)) return;

            var confirm = XtraMessageBox.Show(
                $"{pnr} PNR kodlu biletinizi iptal etmek istediğinize emin misiniz?",
                "İptal Onayı",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            try
            {
                await _ticketService.CancelTicketAsync(pnr, _currentUserId);
                XtraMessageBox.Show("Biletiniz iptal edildi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                await LoadMyTicketsAsync();
            }
            catch (BusinessRuleException ex)
            {
                XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"Beklenmeyen hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
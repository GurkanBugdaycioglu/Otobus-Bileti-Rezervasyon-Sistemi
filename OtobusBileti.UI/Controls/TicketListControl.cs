using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using OtobusBileti.Entities.Enums;
using OtobusBileti.Services.Exceptions;
using OtobusBileti.Services.Interfaces;

namespace OtobusBileti.UI.Controls
{
    public class TicketListControl : XtraUserControl
    {
        private readonly ITicketService _ticketService;

        private readonly GridControl _gridControl;
        private readonly GridView _gridView;
        private readonly TextEdit _txtPnr;
        private readonly SimpleButton _btnCancelTicket;
        private readonly SimpleButton _btnRefresh;

        public TicketListControl(ITicketService ticketService)
        {
            _ticketService = ticketService;

            Dock = DockStyle.Fill;
            Padding = new Padding(12);

            var topPanel = new PanelControl
            {
                Dock = DockStyle.Top,
                Height = 60
            };

            var lblPnr = new LabelControl { Text = "PNR Kodu:", Location = new Point(16, 22) };
            _txtPnr = new TextEdit { Location = new Point(90, 18), Width = 180 };
            _txtPnr.Properties.MaxLength = 10;
            _txtPnr.Properties.CharacterCasing = CharacterCasing.Upper;

            _btnCancelTicket = new SimpleButton { Text = "Bileti İptal Et", Location = new Point(286, 17), Width = 120 };
            _btnRefresh = new SimpleButton { Text = "Listeyi Yenile", Location = new Point(416, 17), Width = 120 };

            topPanel.Controls.AddRange(new Control[]
            {
                lblPnr, _txtPnr, _btnCancelTicket, _btnRefresh
            });

            _gridControl = new GridControl { Dock = DockStyle.Fill };
            _gridView = new GridView(_gridControl);
            _gridControl.MainView = _gridView;
            _gridView.OptionsBehavior.Editable = false;
            _gridView.OptionsView.ShowGroupPanel = false;
            _gridView.OptionsView.ShowAutoFilterRow = true;
            _gridView.OptionsSelection.EnableAppearanceFocusedCell = false;
            _gridView.FocusRectStyle = DrawFocusRectStyle.RowFocus;

            Controls.Add(_gridControl);
            Controls.Add(topPanel);

            // Olaylar
            _btnCancelTicket.Click += async (_, _) => await CancelTicketAsync();
            _btnRefresh.Click += async (_, _) => await LoadTicketsAsync();
            _gridView.FocusedRowChanged += (_, _) => LoadSelectedPnr();
            Load += async (_, _) => await LoadTicketsAsync();
        }

        public async Task LoadTicketsAsync()
        {
            var tickets = await _ticketService.GetAllTicketsWithDetailsAsync();
            _gridControl.DataSource = tickets.Select(tk => new
            {
                tk.Id,
                PNR = tk.PnrCode,
                Yolcu = tk.Passenger.FullName,
                TCKimlik = tk.Passenger.NationalId,
                Guzergah = $"{tk.Trip.DepartureCity} -> {tk.Trip.ArrivalCity}",
                KalkisZamani = tk.Trip.DepartureTime.ToString("dd.MM.yyyy HH:mm"),
                Otobus = tk.Trip.Bus.PlateNumber,
                KoltukNo = tk.SeatNumber,
                Tutar = tk.FinalPrice,
                Durum = tk.Status switch
                {
                    TicketStatus.Sold => "Satıldı",
                    TicketStatus.Reserved => "Rezerve",
                    TicketStatus.Cancelled => "İptal Edildi",
                    _ => tk.Status.ToString()
                },
                SatisTarihi = tk.CreatedDate.ToString("dd.MM.yyyy HH:mm")
            }).ToList();

            _gridView.PopulateColumns();
            if (_gridView.Columns["Id"] != null) _gridView.Columns["Id"].Visible = false;
            if (_gridView.Columns["Tutar"] != null) _gridView.Columns["Tutar"].DisplayFormat.FormatString = "N2";
            _gridView.BestFitColumns();
        }

        private void LoadSelectedPnr()
        {
            if (_gridView.FocusedRowHandle < 0) return;

            var pnr = _gridView.GetRowCellValue(_gridView.FocusedRowHandle, "PNR")?.ToString();
            if (!string.IsNullOrWhiteSpace(pnr))
                _txtPnr.Text = pnr;
        }

        private async Task CancelTicketAsync()
        {
            var pnr = _txtPnr.Text.Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(pnr))
            {
                XtraMessageBox.Show("Lütfen iptal edilecek biletin PNR kodunu girin veya listeden seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var confirm = XtraMessageBox.Show(
                $"{pnr} PNR kodlu bileti iptal etmek istediğinize emin misiniz?",
                "İptal Onayı",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes) return;

            try
            {
                await _ticketService.CancelTicketAsync(pnr);
                XtraMessageBox.Show("Bilet başarıyla iptal edildi. Koltuk yeniden satışa açıldı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                await LoadTicketsAsync();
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
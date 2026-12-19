using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using OtobusBileti.Entities.Concrete;
using OtobusBileti.Entities.Enums;
using OtobusBileti.Services.Exceptions;
using OtobusBileti.Services.Interfaces;

namespace OtobusBileti.UI.Controls
{
    public class TicketSaleControl : XtraUserControl
    {
        private readonly ITripService _tripService;
        private readonly ITicketService _ticketService;

        private readonly LookUpEdit _lkpTrip;
        private readonly SimpleButton _btnRefreshTrips;
        private readonly XtraScrollableControl _seatScrollPanel;
        private readonly TableLayoutPanel _seatGrid;

        private readonly LabelControl _lblSelectedSeatValue;
        private readonly LabelControl _lblPriceValue;
        private readonly TextEdit _txtNationalId;
        private readonly TextEdit _txtFirstName;
        private readonly TextEdit _txtLastName;
        private readonly TextEdit _txtPhone;
        private readonly ComboBoxEdit _cmbGender;
        private readonly SimpleButton _btnSellTicket;

        private readonly Dictionary<int, SimpleButton> _seatButtons = new();
        private HashSet<int> _occupiedSeats = new();
        private int? _selectedTripId;
        private int? _selectedSeatNumber;

        public TicketSaleControl(ITripService tripService, ITicketService ticketService)
        {
            _tripService = tripService;
            _ticketService = ticketService;

            Dock = DockStyle.Fill;
            Padding = new Padding(12);

            var topPanel = new PanelControl
            {
                Dock = DockStyle.Top,
                Height = 60
            };

            var lblTrip = new LabelControl { Text = "Sefer Seçin:", Location = new Point(16, 22) };
            _lkpTrip = new LookUpEdit { Location = new Point(95, 18), Width = 620 };
            _lkpTrip.Properties.NullText = "Bilet satılacak seferi seçin...";
            _lkpTrip.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _lkpTrip.Properties.ShowHeader = false;
            _lkpTrip.Properties.ShowFooter = false;

            _btnRefreshTrips = new SimpleButton { Text = "Seferleri Yenile", Location = new Point(730, 17), Width = 120 };

            topPanel.Controls.AddRange(new Control[] { lblTrip, _lkpTrip, _btnRefreshTrips });

            var rightPanel = new PanelControl
            {
                Dock = DockStyle.Right,
                Width = 320,
                Padding = new Padding(12)
            };

            var lblTitle = new LabelControl
            {
                Text = "Yolcu ve Satış Bilgileri",
                Location = new Point(16, 16),
                Appearance = { Font = new Font("Segoe UI", 10f, FontStyle.Bold) }
            };

            var lblSeat = new LabelControl { Text = "Seçili Koltuk:", Location = new Point(16, 54) };
            _lblSelectedSeatValue = new LabelControl
            {
                Text = "-",
                Location = new Point(120, 54),
                Appearance = { Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) }
            };

            var lblPrice = new LabelControl { Text = "Bilet Fiyatı:", Location = new Point(16, 82) };
            _lblPriceValue = new LabelControl
            {
                Text = "-",
                Location = new Point(120, 82),
                Appearance = { Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) }
            };

            var lblTc = new LabelControl { Text = "T.C. Kimlik No:", Location = new Point(16, 122) };
            _txtNationalId = new TextEdit { Location = new Point(120, 118), Width = 180 };
            _txtNationalId.Properties.MaxLength = 11;

            var lblFirst = new LabelControl { Text = "Ad:", Location = new Point(16, 158) };
            _txtFirstName = new TextEdit { Location = new Point(120, 154), Width = 180 };

            var lblLast = new LabelControl { Text = "Soyad:", Location = new Point(16, 194) };
            _txtLastName = new TextEdit { Location = new Point(120, 190), Width = 180 };

            var lblPhone = new LabelControl { Text = "Telefon:", Location = new Point(16, 230) };
            _txtPhone = new TextEdit { Location = new Point(120, 226), Width = 180 };
            _txtPhone.Properties.NullValuePrompt = "05XXXXXXXXX";

            var lblGender = new LabelControl { Text = "Cinsiyet:", Location = new Point(16, 266) };
            _cmbGender = new ComboBoxEdit { Location = new Point(120, 262), Width = 180 };
            _cmbGender.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _cmbGender.Properties.Items.AddRange(new object[] { "Erkek (E)", "Kadın (K)" });
            _cmbGender.SelectedIndex = 0;

            _btnSellTicket = new SimpleButton
            {
                Text = "Bileti Sat",
                Location = new Point(16, 312),
                Width = 284,
                Height = 36
            };

            var lblLegend = new LabelControl
            {
                Text = "Beyaz: Boş   |   Yeşil: Seçili   |   Kırmızı: Dolu",
                Location = new Point(16, 366),
                Appearance = { ForeColor = Color.DimGray }
            };

            rightPanel.Controls.AddRange(new Control[]
            {
                lblTitle,
                lblSeat, _lblSelectedSeatValue,
                lblPrice, _lblPriceValue,
                lblTc, _txtNationalId,
                lblFirst, _txtFirstName,
                lblLast, _txtLastName,
                lblPhone, _txtPhone,
                lblGender, _cmbGender,
                _btnSellTicket,
                lblLegend
            });

            _seatScrollPanel = new XtraScrollableControl
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16)
            };

            _seatGrid = new TableLayoutPanel
            {
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(12)
            };

            _seatScrollPanel.Controls.Add(_seatGrid);

            Controls.Add(_seatScrollPanel);
            Controls.Add(rightPanel);
            Controls.Add(topPanel);

            _btnRefreshTrips.Click += async (_, _) => await LoadTripsAsync();
            _lkpTrip.EditValueChanged += async (_, _) => await LoadSelectedTripSeatsAsync();
            _btnSellTicket.Click += async (_, _) => await SellTicketAsync();
            Load += async (_, _) => await LoadTripsAsync();
        }

        public async Task LoadTripsAsync()
        {
            var previousId = _selectedTripId;
            var trips = await _tripService.GetAllTripsWithBusAsync();

            var items = trips
                .Where(t => t.DepartureTime > DateTime.Now)
                .Select(t => new
                {
                    t.Id,
                    DisplayText = $"{t.DepartureCity} -> {t.ArrivalCity} | {t.DepartureTime:dd.MM.yyyy HH:mm} | " +
                                  $"{(t.Bus.LayoutType == SeatLayoutType.TwoPlusOne ? "2+1" : "2+2")} | " +
                                  $"{Math.Round(t.BasePrice * t.Bus.CalculateComfortMultiplier(), 2):N2} ₺"
                }).ToList();

            _lkpTrip.Properties.DataSource = items;
            _lkpTrip.Properties.ValueMember = "Id";
            _lkpTrip.Properties.DisplayMember = "DisplayText";
            _lkpTrip.Properties.Columns.Clear();
            _lkpTrip.Properties.Columns.Add(new LookUpColumnInfo("DisplayText", "Sefer"));

            if (previousId.HasValue && items.Any(x => x.Id == previousId.Value))
            {
                _lkpTrip.EditValue = previousId.Value;
                await LoadSelectedTripSeatsAsync();
            }
            else if (items.Count > 0 && _lkpTrip.EditValue == null)
            {
                _lkpTrip.EditValue = items[0].Id;
            }
        }

        private async Task LoadSelectedTripSeatsAsync()
        {
            ClearSeatSelection();
            _seatGrid.Controls.Clear();
            _seatGrid.RowStyles.Clear();
            _seatGrid.ColumnStyles.Clear();
            _seatButtons.Clear();

            if (_lkpTrip.EditValue == null)
            {
                _selectedTripId = null;
                _lblPriceValue.Text = "-";
                return;
            }

            _selectedTripId = Convert.ToInt32(_lkpTrip.EditValue);

            var trip = await _tripService.GetTripWithDetailsAsync(_selectedTripId.Value);
            if (trip == null) return;

            var price = await _tripService.CalculateTicketPriceAsync(_selectedTripId.Value);
            _lblPriceValue.Text = $"{price:N2} ₺";

            var occupiedList = await _ticketService.GetOccupiedSeatsAsync(_selectedTripId.Value);
            _occupiedSeats = occupiedList.ToHashSet();

            BuildSeatLayout(trip.Bus.LayoutType, trip.Bus.SeatCapacity);
        }

        private void BuildSeatLayout(SeatLayoutType layoutType, int seatCapacity)
        {
            int totalCols = layoutType == SeatLayoutType.TwoPlusOne ? 4 : 5;
            int aisleCol = layoutType == SeatLayoutType.TwoPlusOne ? 1 : 2;
            int seatsPerRow = layoutType == SeatLayoutType.TwoPlusOne ? 3 : 4;
            int rowCount = (int)Math.Ceiling(seatCapacity / (double)seatsPerRow);

            _seatGrid.ColumnCount = totalCols;
            _seatGrid.RowCount = rowCount;

            for (int c = 0; c < totalCols; c++)
            {
                _seatGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, c == aisleCol ? 36 : 56));
            }

            int seatNo = 1;
            for (int r = 0; r < rowCount && seatNo <= seatCapacity; r++)
            {
                _seatGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
                for (int c = 0; c < totalCols && seatNo <= seatCapacity; c++)
                {
                    if (c == aisleCol) continue;

                    var btn = CreateSeatButton(seatNo);
                    _seatButtons[seatNo] = btn;
                    _seatGrid.Controls.Add(btn, c, r);
                    seatNo++;
                }
            }
        }

        private SimpleButton CreateSeatButton(int seatNumber)
        {
            bool isOccupied = _occupiedSeats.Contains(seatNumber);

            var btn = new SimpleButton
            {
                Text = seatNumber.ToString(),
                Width = 48,
                Height = 42,
                Tag = seatNumber,
                Enabled = !isOccupied,
                Margin = new Padding(4)
            };

            if (isOccupied)
            {
                btn.Appearance.BackColor = Color.IndianRed;
                btn.Appearance.ForeColor = Color.White;
                btn.Appearance.Options.UseBackColor = true;
                btn.Appearance.Options.UseForeColor = true;
            }
            else
            {
                btn.Click += (_, _) => SelectSeat(seatNumber);
            }

            return btn;
        }

        private void SelectSeat(int seatNumber)
        {
            if (_selectedSeatNumber.HasValue && _seatButtons.TryGetValue(_selectedSeatNumber.Value, out var prevBtn))
            {
                prevBtn.Appearance.Options.UseBackColor = false;
                prevBtn.Appearance.Options.UseForeColor = false;
            }

            _selectedSeatNumber = seatNumber;
            _lblSelectedSeatValue.Text = seatNumber.ToString();

            var currentBtn = _seatButtons[seatNumber];
            currentBtn.Appearance.BackColor = Color.SeaGreen;
            currentBtn.Appearance.ForeColor = Color.White;
            currentBtn.Appearance.Options.UseBackColor = true;
            currentBtn.Appearance.Options.UseForeColor = true;
        }

        private async Task SellTicketAsync()
        {
            if (_selectedTripId == null)
            {
                XtraMessageBox.Show("Lütfen önce bir sefer seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_selectedSeatNumber == null)
            {
                XtraMessageBox.Show("Lütfen koltuk haritasından boş bir koltuk seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var passenger = new Passenger
                {
                    NationalId = _txtNationalId.Text.Trim(),
                    FirstName = _txtFirstName.Text,
                    LastName = _txtLastName.Text,
                    PhoneNumber = _txtPhone.Text.Trim(),
                    Gender = _cmbGender.SelectedIndex == 0 ? "E" : "K"
                };

                var ticket = await _ticketService.SellTicketAsync(_selectedTripId.Value, _selectedSeatNumber.Value, passenger);

                XtraMessageBox.Show(
                    $"Bilet satışı tamamlandı.\n\nPNR Kodu: {ticket.PnrCode}\nKoltuk No: {ticket.SeatNumber}\nTutar: {ticket.FinalPrice:N2} ₺",
                    "Satış Başarılı",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                ClearPassengerInputs();
                await LoadSelectedTripSeatsAsync();
            }
            catch (Exception ex) when (ex is BusinessRuleException or ArgumentException)
            {
                XtraMessageBox.Show(ex.Message, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"Beklenmeyen hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ClearSeatSelection()
        {
            _selectedSeatNumber = null;
            _lblSelectedSeatValue.Text = "-";
        }

        private void ClearPassengerInputs()
        {
            _txtNationalId.Text = string.Empty;
            _txtFirstName.Text = string.Empty;
            _txtLastName.Text = string.Empty;
            _txtPhone.Text = string.Empty;
            _cmbGender.SelectedIndex = 0;
        }
    }
}
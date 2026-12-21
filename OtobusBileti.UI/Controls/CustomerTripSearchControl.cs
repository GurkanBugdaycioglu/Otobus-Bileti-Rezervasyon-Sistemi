using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using OtobusBileti.Entities.Concrete;
using OtobusBileti.Entities.Enums;
using OtobusBileti.Services.Exceptions;
using OtobusBileti.Services.Interfaces;

namespace OtobusBileti.UI.Controls
{
    public class CustomerTripSearchControl : XtraUserControl
    {
        private readonly ITripService _tripService;
        private readonly ITicketService _ticketService;
        private readonly int _currentUserId;

        private readonly TextEdit _txtDepartureCity;
        private readonly TextEdit _txtArrivalCity;
        private readonly DateEdit _dtTripDate;
        private readonly SimpleButton _btnSearch;
        private readonly SimpleButton _btnShowAll;

        private readonly GridControl _gridTrips;
        private readonly GridView _gridViewTrips;

        private readonly XtraScrollableControl _seatScrollPanel;
        private readonly TableLayoutPanel _seatGrid;

        private readonly LabelControl _lblSelectedTripInfo;
        private readonly LabelControl _lblSelectedSeatValue;
        private readonly LabelControl _lblPriceValue;
        private readonly TextEdit _txtNationalId;
        private readonly TextEdit _txtFirstName;
        private readonly TextEdit _txtLastName;
        private readonly TextEdit _txtPhone;
        private readonly ComboBoxEdit _cmbGender;
        private readonly SimpleButton _btnBuyTicket;

        private readonly Dictionary<int, SimpleButton> _seatButtons = new();
        private HashSet<int> _occupiedSeats = new();
        private int? _selectedTripId;
        private int? _selectedSeatNumber;
        private bool _isLoadingSeats;

        public CustomerTripSearchControl(ITripService tripService, ITicketService ticketService, int currentUserId)
        {
            _tripService = tripService;
            _ticketService = ticketService;
            _currentUserId = currentUserId;

            Dock = DockStyle.Fill;
            Padding = new Padding(12);

            var filterPanel = new PanelControl { Dock = DockStyle.Top, Height = 62 };

            var lblDep = new LabelControl { Text = "Kalkış:", Location = new Point(16, 22) };
            _txtDepartureCity = new TextEdit { Location = new Point(62, 18), Width = 150 };

            var lblArr = new LabelControl { Text = "Varış:", Location = new Point(228, 22) };
            _txtArrivalCity = new TextEdit { Location = new Point(268, 18), Width = 150 };

            var lblDate = new LabelControl { Text = "Tarih:", Location = new Point(434, 22) };
            _dtTripDate = new DateEdit { Location = new Point(476, 18), Width = 140 };
            _dtTripDate.Properties.Mask.EditMask = "dd.MM.yyyy";
            _dtTripDate.Properties.Mask.UseMaskAsDisplayFormat = true;
            _dtTripDate.DateTime = DateTime.Today.AddDays(1);

            _btnSearch = new SimpleButton { Text = "Sefer Ara", Location = new Point(632, 17), Width = 110 };
            _btnShowAll = new SimpleButton { Text = "Tüm Seferler", Location = new Point(752, 17), Width = 110 };

            filterPanel.Controls.AddRange(new Control[]
            {
                lblDep, _txtDepartureCity,
                lblArr, _txtArrivalCity,
                lblDate, _dtTripDate,
                _btnSearch, _btnShowAll
            });

            _gridTrips = new GridControl { Dock = DockStyle.Top, Height = 210 };
            _gridViewTrips = new GridView(_gridTrips);
            _gridTrips.MainView = _gridViewTrips;
            _gridViewTrips.OptionsBehavior.Editable = false;
            _gridViewTrips.OptionsView.ShowGroupPanel = false;
            _gridViewTrips.OptionsSelection.EnableAppearanceFocusedCell = false;
            _gridViewTrips.FocusRectStyle = DrawFocusRectStyle.RowFocus;

            var bottomContainer = new PanelControl { Dock = DockStyle.Fill };

            var rightPanel = new PanelControl
            {
                Dock = DockStyle.Right,
                Width = 320,
                Padding = new Padding(12)
            };

            _lblSelectedTripInfo = new LabelControl
            {
                Text = "Önce yukarıdan bir sefer seçin.",
                Location = new Point(16, 14),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Width = 284,
                Appearance = { Font = new Font("Segoe UI", 9f, FontStyle.Bold) }
            };

            var lblSeat = new LabelControl { Text = "Seçili Koltuk:", Location = new Point(16, 56) };
            _lblSelectedSeatValue = new LabelControl
            {
                Text = "-",
                Location = new Point(120, 56),
                Appearance = { Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) }
            };

            var lblPrice = new LabelControl { Text = "Toplam Tutar:", Location = new Point(16, 84) };
            _lblPriceValue = new LabelControl
            {
                Text = "-",
                Location = new Point(120, 84),
                Appearance = { Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) }
            };

            var lblTc = new LabelControl { Text = "T.C. Kimlik No:", Location = new Point(16, 122) };
            _txtNationalId = new TextEdit { Location = new Point(120, 118), Width = 180 };
            _txtNationalId.Properties.MaxLength = 11;

            var lblFirst = new LabelControl { Text = "Ad:", Location = new Point(16, 156) };
            _txtFirstName = new TextEdit { Location = new Point(120, 152), Width = 180 };

            var lblLast = new LabelControl { Text = "Soyad:", Location = new Point(16, 190) };
            _txtLastName = new TextEdit { Location = new Point(120, 186), Width = 180 };

            var lblPhone = new LabelControl { Text = "Telefon:", Location = new Point(16, 224) };
            _txtPhone = new TextEdit { Location = new Point(120, 220), Width = 180 };
            _txtPhone.Properties.NullValuePrompt = "05XXXXXXXXX";

            var lblGender = new LabelControl { Text = "Cinsiyet:", Location = new Point(16, 258) };
            _cmbGender = new ComboBoxEdit { Location = new Point(120, 254), Width = 180 };
            _cmbGender.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _cmbGender.Properties.Items.AddRange(new object[] { "Erkek (E)", "Kadın (K)" });
            _cmbGender.SelectedIndex = 0;

            _btnBuyTicket = new SimpleButton
            {
                Text = "Bileti Satın Al",
                Location = new Point(16, 300),
                Width = 284,
                Height = 36
            };

            var lblLegend = new LabelControl
            {
                Text = "Beyaz: Boş   |   Yeşil: Seçili   |   Kırmızı: Dolu",
                Location = new Point(16, 348),
                Appearance = { ForeColor = Color.DimGray }
            };

            rightPanel.Controls.AddRange(new Control[]
            {
                _lblSelectedTripInfo,
                lblSeat, _lblSelectedSeatValue,
                lblPrice, _lblPriceValue,
                lblTc, _txtNationalId,
                lblFirst, _txtFirstName,
                lblLast, _txtLastName,
                lblPhone, _txtPhone,
                lblGender, _cmbGender,
                _btnBuyTicket,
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

            bottomContainer.Controls.Add(_seatScrollPanel);
            bottomContainer.Controls.Add(rightPanel);

            Controls.Add(bottomContainer);
            Controls.Add(_gridTrips);
            Controls.Add(filterPanel);

            // Olaylar
            _btnSearch.Click += async (_, _) => await SearchTripsAsync();
            _btnShowAll.Click += async (_, _) => await LoadAllUpcomingTripsAsync();
            _gridViewTrips.FocusedRowChanged += async (_, _) => await OnSelectedTripChangedAsync();
            _btnBuyTicket.Click += async (_, _) => await BuyTicketAsync();
        }

        public async Task LoadAllUpcomingTripsAsync()
        {
            var trips = await _tripService.GetAllTripsWithBusAsync();
            var upcoming = trips.Where(t => t.DepartureTime > DateTime.Now).ToList();
            await BindTripsGridAsync(upcoming);
        }

        private async Task SearchTripsAsync()
        {
            if (string.IsNullOrWhiteSpace(_txtDepartureCity.Text) || string.IsNullOrWhiteSpace(_txtArrivalCity.Text))
            {
                XtraMessageBox.Show("Lütfen kalkış ve varış şehirlerini girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var trips = await _tripService.SearchTripsAsync(
                _txtDepartureCity.Text,
                _txtArrivalCity.Text,
                _dtTripDate.DateTime);

            var upcoming = trips.Where(t => t.DepartureTime > DateTime.Now).ToList();
            await BindTripsGridAsync(upcoming);

            if (upcoming.Count == 0)
            {
                XtraMessageBox.Show("Girilen kriterlere uygun gelecek sefer bulunamadı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private async Task BindTripsGridAsync(List<Trip> trips)
        {
            var rows = new List<object>();
            foreach (var t in trips)
            {
                var occupied = await _ticketService.GetOccupiedSeatsAsync(t.Id);
                int availableSeats = Math.Max(0, t.Bus.SeatCapacity - occupied.Count);

                rows.Add(new
                {
                    t.Id,
                    Kalkis = t.DepartureCity,
                    Varis = t.ArrivalCity,
                    KalkisZamani = t.DepartureTime.ToString("dd.MM.yyyy HH:mm"),
                    Otobus = t.Bus.BrandModel,
                    Duzen = t.Bus.LayoutType == SeatLayoutType.TwoPlusOne ? "2+1" : "2+2",
                    BosKoltuk = availableSeats,
                    Fiyat = Math.Round(t.BasePrice * t.Bus.CalculateComfortMultiplier(), 2)
                });
            }

            _gridTrips.DataSource = rows;
            _gridViewTrips.PopulateColumns();
            if (_gridViewTrips.Columns["Id"] != null) _gridViewTrips.Columns["Id"].Visible = false;
            if (_gridViewTrips.Columns["Fiyat"] != null) _gridViewTrips.Columns["Fiyat"].DisplayFormat.FormatString = "N2";
            _gridViewTrips.BestFitColumns();

            if (rows.Count == 0)
            {
                ClearSeatPanel();
            }
            else
            {
                await OnSelectedTripChangedAsync();
            }
        }

        private async Task OnSelectedTripChangedAsync()
        {
            if (_isLoadingSeats) return;
            if (_gridViewTrips.FocusedRowHandle < 0)
            {
                ClearSeatPanel();
                return;
            }

            var idValue = _gridViewTrips.GetRowCellValue(_gridViewTrips.FocusedRowHandle, "Id");
            if (idValue == null)
            {
                ClearSeatPanel();
                return;
            }

            _isLoadingSeats = true;
            try
            {
                _selectedTripId = Convert.ToInt32(idValue);
                _selectedSeatNumber = null;
                _lblSelectedSeatValue.Text = "-";

                var trip = await _tripService.GetTripWithDetailsAsync(_selectedTripId.Value);
                if (trip == null)
                {
                    ClearSeatPanel();
                    return;
                }

                var price = await _tripService.CalculateTicketPriceAsync(_selectedTripId.Value);
                _lblSelectedTripInfo.Text = $"{trip.DepartureCity} -> {trip.ArrivalCity} ({trip.DepartureTime:dd.MM HH:mm})";
                _lblPriceValue.Text = $"{price:N2} ₺";

                var occupiedList = await _ticketService.GetOccupiedSeatsAsync(_selectedTripId.Value);
                _occupiedSeats = occupiedList.ToHashSet();

                BuildSeatLayout(trip.Bus.LayoutType, trip.Bus.SeatCapacity);
            }
            finally
            {
                _isLoadingSeats = false;
            }
        }

        private void BuildSeatLayout(SeatLayoutType layoutType, int seatCapacity)
        {
            _seatGrid.Controls.Clear();
            _seatGrid.RowStyles.Clear();
            _seatGrid.ColumnStyles.Clear();
            _seatButtons.Clear();

            int totalCols = layoutType == SeatLayoutType.TwoPlusOne ? 4 : 5;
            int aisleCol = layoutType == SeatLayoutType.TwoPlusOne ? 1 : 2;
            int seatsPerRow = layoutType == SeatLayoutType.TwoPlusOne ? 3 : 4;
            int rowCount = (int)Math.Ceiling(seatCapacity / (double)seatsPerRow);

            _seatGrid.ColumnCount = totalCols;
            _seatGrid.RowCount = rowCount;

            for (int c = 0; c < totalCols; c++)
                _seatGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, c == aisleCol ? 36 : 56));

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

        private async Task BuyTicketAsync()
        {
            if (_selectedTripId == null)
            {
                XtraMessageBox.Show("Lütfen önce listeden bir sefer seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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

                var ticket = await _ticketService.SellTicketAsync(
                    _selectedTripId.Value,
                    _selectedSeatNumber.Value,
                    passenger,
                    _currentUserId);

                XtraMessageBox.Show(
                    $"Biletiniz başarıyla oluşturuldu.\n\nPNR Kodu: {ticket.PnrCode}\nKoltuk No: {ticket.SeatNumber}\nTutar: {ticket.FinalPrice:N2} ₺",
                    "Satın Alma Başarılı",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                ClearPassengerInputs();
                await LoadAllUpcomingTripsAsync();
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

        private void ClearSeatPanel()
        {
            _selectedTripId = null;
            _selectedSeatNumber = null;
            _lblSelectedTripInfo.Text = "Önce yukarıdan bir sefer seçin.";
            _lblSelectedSeatValue.Text = "-";
            _lblPriceValue.Text = "-";
            _seatGrid.Controls.Clear();
            _seatButtons.Clear();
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
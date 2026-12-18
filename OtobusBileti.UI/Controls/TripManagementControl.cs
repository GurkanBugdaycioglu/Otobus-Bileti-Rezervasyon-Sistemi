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
    public class TripManagementControl : XtraUserControl
    {
        private readonly ITripService _tripService;
        private readonly IBusService _busService;

        private readonly GridControl _gridControl;
        private readonly GridView _gridView;

        private readonly TextEdit _txtDepartureCity;
        private readonly TextEdit _txtArrivalCity;
        private readonly DateEdit _dtDepartureTime;
        private readonly DateEdit _dtEstimatedArrival;
        private readonly LookUpEdit _lkpBus;
        private readonly SpinEdit _spnBasePrice;

        private readonly SimpleButton _btnAdd;
        private readonly SimpleButton _btnDelete;
        private readonly SimpleButton _btnRefresh;
        private readonly SimpleButton _btnClear;

        private int? _selectedTripId;

        public TripManagementControl(ITripService tripService, IBusService busService)
        {
            _tripService = tripService;
            _busService = busService;

            Dock = DockStyle.Fill;
            Padding = new Padding(12);

            var inputPanel = new PanelControl
            {
                Dock = DockStyle.Top,
                Height = 145
            };

            var lblDeparture = new LabelControl { Text = "Kalkış Şehri:", Location = new Point(16, 20) };
            _txtDepartureCity = new TextEdit { Location = new Point(110, 16), Width = 170 };

            var lblArrival = new LabelControl { Text = "Varış Şehri:", Location = new Point(310, 20) };
            _txtArrivalCity = new TextEdit { Location = new Point(410, 16), Width = 170 };

            var lblBus = new LabelControl { Text = "Otobüs:", Location = new Point(610, 20) };
            _lkpBus = new LookUpEdit { Location = new Point(690, 16), Width = 240 };
            _lkpBus.Properties.NullText = "Otobüs seçin...";
            _lkpBus.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
            _lkpBus.Properties.ShowHeader = false;
            _lkpBus.Properties.ShowFooter = false;

            var lblDepTime = new LabelControl { Text = "Kalkış Zamanı:", Location = new Point(16, 56) };
            _dtDepartureTime = CreateDateTimeEdit(new Point(110, 52), DateTime.Today.AddDays(1).AddHours(9));

            var lblArrTime = new LabelControl { Text = "Tahmini Varış:", Location = new Point(310, 56) };
            _dtEstimatedArrival = CreateDateTimeEdit(new Point(410, 52), DateTime.Today.AddDays(1).AddHours(15));

            var lblPrice = new LabelControl { Text = "Taban Fiyat (₺):", Location = new Point(610, 56) };
            _spnBasePrice = new SpinEdit { Location = new Point(710, 52), Width = 120 };
            _spnBasePrice.Properties.MinValue = 1;
            _spnBasePrice.Properties.MaxValue = 10000;
            _spnBasePrice.Properties.Increment = 10;
            _spnBasePrice.Properties.EditMask = "N2";
            _spnBasePrice.Properties.Mask.UseMaskAsDisplayFormat = true;
            _spnBasePrice.Value = 500;

            _btnAdd = new SimpleButton { Text = "Sefer Ekle", Location = new Point(110, 96), Width = 110 };
            _btnDelete = new SimpleButton { Text = "Seferi Sil", Location = new Point(230, 96), Width = 110 };
            _btnRefresh = new SimpleButton { Text = "Yenile", Location = new Point(350, 96), Width = 100 };
            _btnClear = new SimpleButton { Text = "Temizle", Location = new Point(460, 96), Width = 100 };

            inputPanel.Controls.AddRange(new Control[]
            {
                lblDeparture, _txtDepartureCity,
                lblArrival, _txtArrivalCity,
                lblBus, _lkpBus,
                lblDepTime, _dtDepartureTime,
                lblArrTime, _dtEstimatedArrival,
                lblPrice, _spnBasePrice,
                _btnAdd, _btnDelete, _btnRefresh, _btnClear
            });

            _gridControl = new GridControl { Dock = DockStyle.Fill };
            _gridView = new GridView(_gridControl);
            _gridControl.MainView = _gridView;
            _gridView.OptionsBehavior.Editable = false;
            _gridView.OptionsView.ShowGroupPanel = false;
            _gridView.OptionsSelection.EnableAppearanceFocusedCell = false;
            _gridView.FocusRectStyle = DrawFocusRectStyle.RowFocus;

            Controls.Add(_gridControl);
            Controls.Add(inputPanel);

            _btnAdd.Click += async (_, _) => await AddTripAsync();
            _btnDelete.Click += async (_, _) => await DeleteTripAsync();
            _btnRefresh.Click += async (_, _) => await LoadDataAsync();
            _btnClear.Click += (_, _) => ClearForm();
            _gridView.FocusedRowChanged += (_, _) => LoadSelectedTripId();
            Load += async (_, _) => await LoadDataAsync();
        }

        private static DateEdit CreateDateTimeEdit(Point location, DateTime defaultValue)
        {
            var dt = new DateEdit { Location = location, Width = 170 };
            dt.Properties.CalendarTimeEditing = DevExpress.Utils.DefaultBoolean.True;
            dt.Properties.Mask.EditMask = "dd.MM.yyyy HH:mm";
            dt.Properties.Mask.UseMaskAsDisplayFormat = true;
            dt.DateTime = defaultValue;
            return dt;
        }

        public async Task LoadDataAsync()
        {
            await LoadBusesLookupAsync();
            await LoadTripsAsync();
        }

        private async Task LoadBusesLookupAsync()
        {
            var buses = await _busService.GetAllBusesAsync();
            var busItems = buses.Select(b => new
            {
                b.Id,
                DisplayText = $"{b.PlateNumber} - {b.BrandModel} ({(b.LayoutType == SeatLayoutType.TwoPlusOne ? "2+1" : "2+2")})"
            }).ToList();

            _lkpBus.Properties.DataSource = busItems;
            _lkpBus.Properties.ValueMember = "Id";
            _lkpBus.Properties.DisplayMember = "DisplayText";
            _lkpBus.Properties.Columns.Clear();
            _lkpBus.Properties.Columns.Add(new LookUpColumnInfo("DisplayText", "Otobüs"));
        }

        private async Task LoadTripsAsync()
        {
            var trips = await _tripService.GetAllTripsWithBusAsync();
            _gridControl.DataSource = trips.Select(t => new
            {
                t.Id,
                Kalkis = t.DepartureCity,
                Varis = t.ArrivalCity,
                KalkisZamani = t.DepartureTime.ToString("dd.MM.yyyy HH:mm"),
                TahminiVaris = t.EstimatedArrivalTime.ToString("dd.MM.yyyy HH:mm"),
                Otobus = $"{t.Bus.PlateNumber} ({t.Bus.BrandModel})",
                Duzen = t.Bus.LayoutType == SeatLayoutType.TwoPlusOne ? "2+1" : "2+2",
                TabanFiyat = t.BasePrice,
                NihaiFiyat = Math.Round(t.BasePrice * t.Bus.CalculateComfortMultiplier(), 2)
            }).ToList();

            _gridView.PopulateColumns();
            if (_gridView.Columns["Id"] != null) _gridView.Columns["Id"].Visible = false;
            if (_gridView.Columns["TabanFiyat"] != null) _gridView.Columns["TabanFiyat"].DisplayFormat.FormatString = "N2";
            if (_gridView.Columns["NihaiFiyat"] != null) _gridView.Columns["NihaiFiyat"].DisplayFormat.FormatString = "N2";
            _gridView.BestFitColumns();
        }

        private void LoadSelectedTripId()
        {
            if (_gridView.FocusedRowHandle < 0)
            {
                _selectedTripId = null;
                return;
            }

            _selectedTripId = Convert.ToInt32(_gridView.GetRowCellValue(_gridView.FocusedRowHandle, "Id"));
        }

        private async Task AddTripAsync()
        {
            if (string.IsNullOrWhiteSpace(_txtDepartureCity.Text) || string.IsNullOrWhiteSpace(_txtArrivalCity.Text))
            {
                XtraMessageBox.Show("Kalkış ve varış şehirleri boş bırakılamaz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (_lkpBus.EditValue == null)
            {
                XtraMessageBox.Show("Lütfen sefer için bir otobüs seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var trip = new Trip
                {
                    DepartureCity = _txtDepartureCity.Text.Trim(),
                    ArrivalCity = _txtArrivalCity.Text.Trim(),
                    DepartureTime = _dtDepartureTime.DateTime,
                    EstimatedArrivalTime = _dtEstimatedArrival.DateTime,
                    BasePrice = _spnBasePrice.Value,
                    BusId = Convert.ToInt32(_lkpBus.EditValue)
                };

                await _tripService.AddTripAsync(trip);
                XtraMessageBox.Show("Sefer başarıyla oluşturuldu.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearForm();
                await LoadTripsAsync();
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

        private async Task DeleteTripAsync()
        {
            if (_selectedTripId == null)
            {
                XtraMessageBox.Show("Lütfen listeden silinecek seferi seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var confirm = XtraMessageBox.Show("Seçili seferi silmek istediğinize emin misiniz?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            try
            {
                await _tripService.DeleteTripAsync(_selectedTripId.Value);
                XtraMessageBox.Show("Sefer silindi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                _selectedTripId = null;
                await LoadTripsAsync();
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

        private void ClearForm()
        {
            _selectedTripId = null;
            _txtDepartureCity.Text = string.Empty;
            _txtArrivalCity.Text = string.Empty;
            _dtDepartureTime.DateTime = DateTime.Today.AddDays(1).AddHours(9);
            _dtEstimatedArrival.DateTime = DateTime.Today.AddDays(1).AddHours(15);
            _lkpBus.EditValue = null;
            _spnBasePrice.Value = 500;
            _txtDepartureCity.Focus();
        }
    }
}
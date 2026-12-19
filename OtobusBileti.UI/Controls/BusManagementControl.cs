using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using OtobusBileti.Entities.Concrete;
using OtobusBileti.Entities.Enums;
using OtobusBileti.Services.Exceptions;
using OtobusBileti.Services.Interfaces;

namespace OtobusBileti.UI.Controls
{
    public class BusManagementControl : XtraUserControl
    {
        private readonly IBusService _busService;
        private readonly GridControl _gridControl;
        private readonly GridView _gridView;
        private readonly TextEdit _txtPlate;
        private readonly TextEdit _txtBrandModel;
        private readonly ComboBoxEdit _cmbLayoutType;
        private readonly SpinEdit _spnSeatCount;
        private readonly SimpleButton _btnAdd;
        private readonly SimpleButton _btnUpdate;
        private readonly SimpleButton _btnDelete;
        private readonly SimpleButton _btnClear;
        private int? _selectedBusId;

        public BusManagementControl(IBusService busService)
        {
            _busService = busService;

            Dock = DockStyle.Fill;
            Padding = new Padding(12);

            var inputPanel = new PanelControl
            {
                Dock = DockStyle.Top,
                Height = 125
            };

            var lblPlate = new LabelControl { Text = "Plaka:", Location = new Point(16, 20) };
            _txtPlate = new TextEdit { Location = new Point(110, 16), Width = 170 };

            var lblBrand = new LabelControl { Text = "Marka / Model:", Location = new Point(310, 20) };
            _txtBrandModel = new TextEdit { Location = new Point(410, 16), Width = 220 };

            var lblLayout = new LabelControl { Text = "Koltuk Düzeni:", Location = new Point(16, 54) };
            _cmbLayoutType = new ComboBoxEdit { Location = new Point(110, 50), Width = 170 };
            _cmbLayoutType.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
            _cmbLayoutType.Properties.Items.AddRange(new object[] { "2+1 (Rahat Hat)", "2+2 (Standart Hat)" });
            _cmbLayoutType.SelectedIndex = 0;

            var lblSeatCount = new LabelControl { Text = "Koltuk Sayısı:", Location = new Point(310, 54) };
            _spnSeatCount = new SpinEdit { Location = new Point(410, 50), Width = 100 };
            _spnSeatCount.Properties.IsFloatValue = false;
            _spnSeatCount.Properties.MinValue = 20;
            _spnSeatCount.Properties.MaxValue = 60;
            _spnSeatCount.Value = 40;

            _btnAdd = new SimpleButton { Text = "Ekle", Location = new Point(110, 86), Width = 100 };
            _btnUpdate = new SimpleButton { Text = "Güncelle", Location = new Point(220, 86), Width = 100 };
            _btnDelete = new SimpleButton { Text = "Sil", Location = new Point(330, 86), Width = 100 };
            _btnClear = new SimpleButton { Text = "Temizle", Location = new Point(440, 86), Width = 100 };

            inputPanel.Controls.AddRange(new Control[]
            {
                lblPlate, _txtPlate,
                lblBrand, _txtBrandModel,
                lblLayout, _cmbLayoutType,
                lblSeatCount, _spnSeatCount,
                _btnAdd, _btnUpdate, _btnDelete, _btnClear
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

            _btnAdd.Click += async (_, _) => await AddBusAsync();
            _btnUpdate.Click += async (_, _) => await UpdateBusAsync();
            _btnDelete.Click += async (_, _) => await DeleteBusAsync();
            _btnClear.Click += (_, _) => ClearForm();
            _gridView.FocusedRowChanged += (_, _) => LoadSelectedRow();
            Load += async (_, _) => await LoadBusesAsync();
        }

        public async Task LoadBusesAsync()
        {
            var buses = await _busService.GetAllBusesAsync();
            _gridControl.DataSource = buses.Select(b => new
            {
                b.Id,
                Plaka = b.PlateNumber,
                MarkaModel = b.BrandModel,
                Duzen = b.LayoutType == SeatLayoutType.TwoPlusOne ? "2+1" : "2+2",
                KoltukSayisi = b.SeatCount,
                KonforKatsayisi = b.CalculateComfortMultiplier(),
                LayoutValue = b.LayoutType
            }).ToList();

            _gridView.PopulateColumns();
            if (_gridView.Columns["Id"] != null) _gridView.Columns["Id"].Visible = false;
            if (_gridView.Columns["LayoutValue"] != null) _gridView.Columns["LayoutValue"].Visible = false;
            _gridView.BestFitColumns();
        }

        private void LoadSelectedRow()
        {
            if (_gridView.FocusedRowHandle < 0) return;

            _selectedBusId = Convert.ToInt32(_gridView.GetRowCellValue(_gridView.FocusedRowHandle, "Id"));
            _txtPlate.Text = _gridView.GetRowCellValue(_gridView.FocusedRowHandle, "Plaka")?.ToString() ?? string.Empty;
            _txtBrandModel.Text = _gridView.GetRowCellValue(_gridView.FocusedRowHandle, "MarkaModel")?.ToString() ?? string.Empty;
            _spnSeatCount.Value = Convert.ToInt32(_gridView.GetRowCellValue(_gridView.FocusedRowHandle, "KoltukSayisi"));

            var layout = (SeatLayoutType)_gridView.GetRowCellValue(_gridView.FocusedRowHandle, "LayoutValue");
            _cmbLayoutType.SelectedIndex = layout == SeatLayoutType.TwoPlusOne ? 0 : 1;
        }

        private async Task AddBusAsync()
        {
            try
            {
                var bus = BuildBusFromInputs();
                await _busService.AddBusAsync(bus);
                XtraMessageBox.Show("Otobüs başarıyla eklendi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearForm();
                await LoadBusesAsync();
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

        private async Task UpdateBusAsync()
        {
            if (_selectedBusId == null)
            {
                XtraMessageBox.Show("Lütfen listeden güncellenecek otobüsü seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var bus = BuildBusFromInputs();
                bus.Id = _selectedBusId.Value;
                await _busService.UpdateBusAsync(bus);
                XtraMessageBox.Show("Otobüs güncellendi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearForm();
                await LoadBusesAsync();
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

        private async Task DeleteBusAsync()
        {
            if (_selectedBusId == null)
            {
                XtraMessageBox.Show("Lütfen listeden silinecek otobüsü seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var confirm = XtraMessageBox.Show("Seçili otobüsü silmek istediğinize emin misiniz?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            try
            {
                await _busService.DeleteBusAsync(_selectedBusId.Value);
                XtraMessageBox.Show("Otobüs silindi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                ClearForm();
                await LoadBusesAsync();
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

        private Bus BuildBusFromInputs()
        {
            return new Bus
            {
                PlateNumber = _txtPlate.Text,
                BrandModel = _txtBrandModel.Text.Trim(),
                LayoutType = _cmbLayoutType.SelectedIndex == 0 ? SeatLayoutType.TwoPlusOne : SeatLayoutType.TwoPlusTwo,
                SeatCount = Convert.ToInt32(_spnSeatCount.Value)
            };
        }

        private void ClearForm()
        {
            _selectedBusId = null;
            _txtPlate.Text = string.Empty;
            _txtBrandModel.Text = string.Empty;
            _cmbLayoutType.SelectedIndex = 0;
            _spnSeatCount.Value = 40;
            _txtPlate.Focus();
        }
    }
}
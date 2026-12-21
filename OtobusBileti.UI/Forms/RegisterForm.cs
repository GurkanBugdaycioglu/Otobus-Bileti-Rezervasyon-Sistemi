using DevExpress.XtraEditors;
using OtobusBileti.Services.Exceptions;
using OtobusBileti.Services.Interfaces;

namespace OtobusBileti.UI.Forms
{
    public class RegisterForm : XtraForm
    {
        private readonly IAuthService _authService;

        private readonly TextEdit _txtFullName;
        private readonly TextEdit _txtEmail;
        private readonly TextEdit _txtPassword;
        private readonly TextEdit _txtPasswordConfirm;
        private readonly SimpleButton _btnRegister;
        private readonly SimpleButton _btnCancel;

        public string? RegisteredEmail { get; private set; }

        public RegisterForm(IAuthService authService)
        {
            _authService = authService;

            Text = "Müşteri Kaydı";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(380, 290);

            var lblTitle = new LabelControl
            {
                Text = "Yeni Müşteri Hesabı Oluştur",
                Location = new Point(24, 18),
                Appearance = { Font = new Font("Segoe UI", 10.5f, FontStyle.Bold) }
            };

            var lblName = new LabelControl { Text = "Ad Soyad:", Location = new Point(24, 62) };
            _txtFullName = new TextEdit { Location = new Point(135, 58), Width = 215 };

            var lblEmail = new LabelControl { Text = "E-posta:", Location = new Point(24, 100) };
            _txtEmail = new TextEdit { Location = new Point(135, 96), Width = 215 };

            var lblPass = new LabelControl { Text = "Şifre:", Location = new Point(24, 138) };
            _txtPassword = new TextEdit { Location = new Point(135, 134), Width = 215 };
            _txtPassword.Properties.UseSystemPasswordChar = true;

            var lblPassConfirm = new LabelControl { Text = "Şifre (Tekrar):", Location = new Point(24, 176) };
            _txtPasswordConfirm = new TextEdit { Location = new Point(135, 172), Width = 215 };
            _txtPasswordConfirm.Properties.UseSystemPasswordChar = true;

            _btnRegister = new SimpleButton { Text = "Kayıt Ol", Location = new Point(135, 222), Width = 104, Height = 34 };
            _btnCancel = new SimpleButton { Text = "İptal", Location = new Point(246, 222), Width = 104, Height = 34 };

            Controls.AddRange(new Control[]
            {
                lblTitle,
                lblName, _txtFullName,
                lblEmail, _txtEmail,
                lblPass, _txtPassword,
                lblPassConfirm, _txtPasswordConfirm,
                _btnRegister, _btnCancel
            });

            AcceptButton = _btnRegister;
            CancelButton = _btnCancel;

            _btnRegister.Click += async (_, _) => await RegisterAsync();
            _btnCancel.Click += (_, _) => DialogResult = DialogResult.Cancel;
        }

        private async Task RegisterAsync()
        {
            if (_txtPassword.Text != _txtPasswordConfirm.Text)
            {
                XtraMessageBox.Show("Girilen şifreler birbiriyle eşleşmiyor.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var user = await _authService.RegisterCustomerAsync(
                    _txtFullName.Text,
                    _txtEmail.Text,
                    _txtPassword.Text);

                RegisteredEmail = user.Email;
                XtraMessageBox.Show("Kayıt başarıyla oluşturuldu. Şimdi giriş yapabilirsiniz.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                DialogResult = DialogResult.OK;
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
    }
}
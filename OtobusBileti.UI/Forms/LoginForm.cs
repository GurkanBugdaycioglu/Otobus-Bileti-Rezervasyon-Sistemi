using DevExpress.XtraEditors;
using OtobusBileti.Entities.Concrete;
using OtobusBileti.Services.Exceptions;
using OtobusBileti.Services.Interfaces;

namespace OtobusBileti.UI.Forms
{
    public class LoginForm : XtraForm
    {
        private readonly IAuthService _authService;

        private readonly TextEdit _txtEmail;
        private readonly TextEdit _txtPassword;
        private readonly SimpleButton _btnLogin;
        private readonly SimpleButton _btnRegister;

        public User? AuthenticatedUser { get; private set; }

        public LoginForm(IAuthService authService)
        {
            _authService = authService;

            Text = "Otobüs Bileti Rezervasyon Sistemi - Giriş";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ClientSize = new Size(400, 270);

            var lblTitle = new LabelControl
            {
                Text = "Hoş Geldiniz",
                Location = new Point(28, 22),
                Appearance = { Font = new Font("Segoe UI", 13f, FontStyle.Bold) }
            };

            var lblSubtitle = new LabelControl
            {
                Text = "Devam etmek için hesabınızla giriş yapın.",
                Location = new Point(28, 48),
                Appearance = { ForeColor = Color.DimGray }
            };

            var lblEmail = new LabelControl { Text = "E-posta:", Location = new Point(28, 92) };
            _txtEmail = new TextEdit { Location = new Point(108, 88), Width = 260 };

            var lblPassword = new LabelControl { Text = "Şifre:", Location = new Point(28, 130) };
            _txtPassword = new TextEdit { Location = new Point(108, 126), Width = 260 };
            _txtPassword.Properties.UseSystemPasswordChar = true;

            _btnLogin = new SimpleButton { Text = "Giriş Yap", Location = new Point(108, 174), Width = 125, Height = 36 };
            _btnRegister = new SimpleButton { Text = "Kayıt Ol", Location = new Point(243, 174), Width = 125, Height = 36 };

            var lblDemoHint = new LabelControl
            {
                Text = "Admin: admin@otobusbileti.com / Admin123\nMüşteri: musteri@otobusbileti.com / Musteri123",
                Location = new Point(28, 224),
                Appearance = { ForeColor = Color.Gray, Font = new Font("Segoe UI", 7.5f) }
            };

            Controls.AddRange(new Control[]
            {
                lblTitle, lblSubtitle,
                lblEmail, _txtEmail,
                lblPassword, _txtPassword,
                _btnLogin, _btnRegister,
                lblDemoHint
            });

            AcceptButton = _btnLogin;

            _btnLogin.Click += async (_, _) => await LoginAsync();
            _btnRegister.Click += (_, _) => OpenRegisterDialog();
        }

        private async Task LoginAsync()
        {
            _btnLogin.Enabled = false;
            try
            {
                AuthenticatedUser = await _authService.LoginAsync(_txtEmail.Text, _txtPassword.Text);
                DialogResult = DialogResult.OK;
            }
            catch (BusinessRuleException ex)
            {
                XtraMessageBox.Show(ex.Message, "Giriş Başarısız", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _txtPassword.Focus();
            }
            catch (Exception ex)
            {
                XtraMessageBox.Show($"Beklenmeyen hata: {ex.Message}", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _btnLogin.Enabled = true;
            }
        }

        private void OpenRegisterDialog()
        {
            using var registerForm = new RegisterForm(_authService);
            if (registerForm.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(registerForm.RegisteredEmail))
            {
                _txtEmail.Text = registerForm.RegisteredEmail;
                _txtPassword.Text = string.Empty;
                _txtPassword.Focus();
            }
        }
    }
}
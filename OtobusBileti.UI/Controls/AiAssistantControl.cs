using DevExpress.XtraEditors;
using OtobusBileti.Services.Exceptions;
using OtobusBileti.Services.Interfaces;

namespace OtobusBileti.UI.Controls
{
    public class AiAssistantControl : XtraUserControl
    {
        private readonly IAiAssistantService _aiAssistantService;

        private readonly MemoEdit _memoConversation;
        private readonly TextEdit _txtQuestion;
        private readonly SimpleButton _btnAsk;
        private readonly SimpleButton _btnClear;

        public AiAssistantControl(IAiAssistantService aiAssistantService)
        {
            _aiAssistantService = aiAssistantService;

            Dock = DockStyle.Fill;
            Padding = new Padding(12);

            var quickPanel = new PanelControl { Dock = DockStyle.Top, Height = 56 };
            var lblQuick = new LabelControl { Text = "Hızlı Sorular:", Location = new Point(14, 19) };

            var btnQuick1 = new SimpleButton
            {
                Text = "En uygun fiyatlı sefer hangisi?",
                Location = new Point(100, 14),
                Width = 210
            };
            var btnQuick2 = new SimpleButton
            {
                Text = "2+1 rahat hat seferleri hangileri?",
                Location = new Point(320, 14),
                Width = 220
            };
            var btnQuick3 = new SimpleButton
            {
                Text = "Biletimi nasıl iptal edebilirim?",
                Location = new Point(550, 14),
                Width = 200
            };

            btnQuick1.Click += (_, _) => _txtQuestion.Text = btnQuick1.Text;
            btnQuick2.Click += (_, _) => _txtQuestion.Text = btnQuick2.Text;
            btnQuick3.Click += (_, _) => _txtQuestion.Text = btnQuick3.Text;

            quickPanel.Controls.AddRange(new Control[] { lblQuick, btnQuick1, btnQuick2, btnQuick3 });

            var bottomPanel = new PanelControl { Dock = DockStyle.Bottom, Height = 64 };

            _txtQuestion = new TextEdit
            {
                Location = new Point(14, 18),
                Width = 760,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            _txtQuestion.Properties.NullValuePrompt = "Örn: Yarın İstanbul'dan Ankara'ya 2+1 otobüste en uygun sefer hangisi?";

            _btnAsk = new SimpleButton
            {
                Text = "Sor",
                Width = 100,
                Height = 28,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(786, 16)
            };

            _btnClear = new SimpleButton
            {
                Text = "Temizle",
                Width = 90,
                Height = 28,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(896, 16)
            };

            bottomPanel.Controls.AddRange(new Control[] { _txtQuestion, _btnAsk, _btnClear });

            _memoConversation = new MemoEdit
            {
                Dock = DockStyle.Fill,
                ReadOnly = true
            };
            _memoConversation.Properties.ScrollBars = ScrollBars.Vertical;
            _memoConversation.Text = "Merhaba! Güncel seferler, boş koltuk durumu, fiyatlar ve bilet iptali hakkında soru sorabilirsiniz." + Environment.NewLine;

            Controls.Add(_memoConversation);
            Controls.Add(bottomPanel);
            Controls.Add(quickPanel);

            _btnAsk.Click += async (_, _) => await SendQuestionAsync();
            _btnClear.Click += (_, _) =>
            {
                _memoConversation.Text = "Sohbet temizlendi. Yeni bir soru sorabilirsiniz." + Environment.NewLine;
                _txtQuestion.Focus();
            };
            _txtQuestion.KeyDown += async (_, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    await SendQuestionAsync();
                }
            };
        }

        private async Task SendQuestionAsync()
        {
            string question = _txtQuestion.Text.Trim();
            if (string.IsNullOrWhiteSpace(question)) return;

            _btnAsk.Enabled = false;
            _txtQuestion.Enabled = false;

            AppendLine($"\n[Siz]: {question}");
            _txtQuestion.Text = string.Empty;

            try
            {
                string answer = await _aiAssistantService.AskAsync(question);
                AppendLine($"[Asistan]: {answer}");
            }
            catch (BusinessRuleException ex)
            {
                AppendLine($"[Uyarı]: {ex.Message}");
            }
            catch (Exception ex)
            {
                AppendLine($"[Hata]: İstek sırasında beklenmeyen bir sorun oluştu ({ex.Message}).");
            }
            finally
            {
                _btnAsk.Enabled = true;
                _txtQuestion.Enabled = true;
                _txtQuestion.Focus();
            }
        }

        private void AppendLine(string text)
        {
            _memoConversation.Text += text + Environment.NewLine;
            _memoConversation.SelectionStart = _memoConversation.Text.Length;
            _memoConversation.ScrollToCaret();
        }
    }
}
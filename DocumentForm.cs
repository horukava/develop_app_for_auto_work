using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.WinForms;

namespace NIR
{
    public sealed class DocumentForm : Form
    {
        private readonly WebView2 _webView;
        private readonly Label _pathLabel;
        private readonly Button _wordButton;
        private string _currentPath;
        private string _tempHtmlPath;

        public DocumentForm()
        {
            Text = "Просмотр документа .docx";
            ClientSize = new Size(1000, 700);
            MinimumSize = new Size(700, 450);
            StartPosition = FormStartPosition.CenterParent;

            var topPanel = new Panel { Dock = DockStyle.Top, Height = 44 };

            var openButton = new Button
            {
                Text = "Открыть docx…",
                Location = new Point(12, 10),
                Size = new Size(120, 26)
            };
            openButton.Click += async (s, e) => await OpenFileAsync();

            _wordButton = new Button
            {
                Text = "Открыть в Word",
                Location = new Point(140, 10),
                Size = new Size(120, 26),
                Enabled = false
            };
            _wordButton.Click += WordButton_Click;

            topPanel.Controls.Add(openButton);
            topPanel.Controls.Add(_wordButton);

            _pathLabel = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 24,
                AutoEllipsis = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 8, 0),
                Text = "Файл не открыт"
            };

            _webView = new WebView2 { Dock = DockStyle.Fill };

            Controls.Add(_webView);
            Controls.Add(_pathLabel);
            Controls.Add(topPanel);

            Load += async (s, e) => await InitializeWebViewAsync();
        }

        private async Task InitializeWebViewAsync()
        {
            try
            {
                await _webView.EnsureCoreWebView2Async();
                _webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
                _webView.NavigateToString(
                    "<html><body style=\"background:#d8d8d8;font-family:Segoe UI;" +
                    "text-align:center;padding-top:60px;color:#555\">Открой файл .docx кнопкой сверху</body></html>");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "Не удалось инициализировать WebView2.\n" +
                    "Установи WebView2 Runtime:\nhttps://developer.microsoft.com/microsoft-edge/webview2/\n\n" + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task OpenFileAsync()
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Выбери документ",
                Filter = "Документ Word (*.docx)|*.docx|Все файлы (*.*)|*.*"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                UseWaitCursor = true;

                string html = DocxHtmlConverter.ConvertToHtml(dialog.FileName);

                // Пишем во временный файл: NavigateToString ограничен ~2 МБ,
                // а документ с картинками может быть больше
                DeleteTempHtml();
                _tempHtmlPath = Path.Combine(Path.GetTempPath(), "nir_preview_" + Guid.NewGuid().ToString("N") + ".html");
                File.WriteAllText(_tempHtmlPath, html, Encoding.UTF8);

                await _webView.EnsureCoreWebView2Async();
                _webView.CoreWebView2.Navigate(new Uri(_tempHtmlPath).AbsoluteUri);

                _currentPath = dialog.FileName;
                _pathLabel.Text = dialog.FileName;
                _wordButton.Enabled = true;
                Text = "Просмотр документа — " + Path.GetFileName(dialog.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "Не удалось открыть файл:\n" + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                UseWaitCursor = false;
            }
        }

        private void WordButton_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(_currentPath))
                return;

            try
            {
                Process.Start(new ProcessStartInfo(_currentPath) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "Не удалось открыть файл во внешней программе:\n" + ex.Message,
                    "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DeleteTempHtml()
        {
            try
            {
                if (_tempHtmlPath != null && File.Exists(_tempHtmlPath))
                    File.Delete(_tempHtmlPath);
            }
            catch { }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            DeleteTempHtml();
            base.OnFormClosed(e);
        }
    }
}
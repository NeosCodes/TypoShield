using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace TypoShieldV2
{
    public class SetupWizard : Form
    {
        private static readonly List<DictFile> Files = new()
        {
            new("de_DE.dic", "https://raw.githubusercontent.com/NeosCodes/typoshield-dictionaries/main/de_DE.dic", "Deutsch (.dic)"),
            new("de_DE.aff", "https://raw.githubusercontent.com/NeosCodes/typoshield-dictionaries/main/de_DE.aff", "Deutsch (.aff)"),
            new("en_US.dic", "https://raw.githubusercontent.com/NeosCodes/typoshield-dictionaries/main/en_US.dic", "Englisch (.dic)"),
            new("en_US.aff", "https://raw.githubusercontent.com/NeosCodes/typoshield-dictionaries/main/en_US.aff", "Englisch (.aff)"),
        };
        private readonly string _dictDir;
        private CancellationTokenSource _cts = new();
        private ProgressBar  _totalBar     = null!;
        private Panel        _fileListPanel = null!;
        private Button       _btnDownload  = null!;
        private Button       _btnSkip      = null!;
        private Label        _detailLabel  = null!;
        private readonly Dictionary<string, (Label nameLabel, ProgressBar bar, Label statusIcon)> _rows = new();

        public bool DictionariesReady { get; private set; }

        public SetupWizard(string dictDir)
        {
            _dictDir = dictDir;
            Directory.CreateDirectory(_dictDir);
            InitializeUI();
        }

        private void InitializeUI()
        {
            Text            = "TypoShield - Einrichtung";
            Size            = new Size(480, 420);
            MinimumSize     = Size;
            MaximumSize     = Size;
            StartPosition   = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox     = false;
            BackColor       = Color.FromArgb(245, 245, 248);
            Font            = new Font("Segoe UI", 9f);

            var header = new Panel { Dock = DockStyle.Top, Height = 64, BackColor = Color.FromArgb(0, 112, 200) };
            header.Controls.Add(new Label
            {
                Text      = "TypoShield – Einrichtung",
                ForeColor = Color.White,
                Font      = new Font("Segoe UI", 13f, FontStyle.Bold),
                AutoSize  = true,
                Location  = new Point(16, 18)
            });
            Controls.Add(header);

            var intro = new Label
            {
                Text = "TypoShield benötigt Wörterbücher für Deutsch und Englisch.\n" +"Diese können jetzt automatisch heruntergeladen werden (~6 MB).",
                Location = new Point(20, 80),
                Size = new Size(440, 40),
                ForeColor = Color.FromArgb(60, 60, 80)
            };
            Controls.Add(intro);

            _fileListPanel = new Panel
            {
                Location  = new Point(20, 128),
                Size      = new Size(440, 148),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };
            Controls.Add(_fileListPanel);

            int y = 8;
            foreach (var f in Files)
            {
                var nameLabel = new Label
                {
                    Text      = f.DisplayName,
                    Location  = new Point(10, y + 4),
                    Size      = new Size(130, 20),
                    ForeColor = Color.FromArgb(50, 50, 70)
                };

                var bar = new ProgressBar
                {
                    Location = new Point(148, y + 2),
                    Size     = new Size(240, 18),
                    Minimum  = 0,
                    Maximum  = 100,
                    Value    = 0,
                    Style    = ProgressBarStyle.Continuous
                };

                var icon = new Label
                {
                    Text      = "–",
                    Location  = new Point(396, y + 2),
                    Size      = new Size(36, 20),
                    TextAlign = ContentAlignment.MiddleCenter,
                    ForeColor = Color.Gray
                };

                if (File.Exists(Path.Combine(_dictDir, f.FileName)))
                {
                    bar.Value    = 100;
                    icon.Text    = "✓";
                    icon.ForeColor = Color.FromArgb(0, 160, 60);
                }

                _fileListPanel.Controls.Add(nameLabel);
                _fileListPanel.Controls.Add(bar);
                _fileListPanel.Controls.Add(icon);
                _rows[f.FileName] = (nameLabel, bar, icon);
                y += 32;
            }

            var overallLabel = new Label
            {
                Text     = "Gesamt:",
                Location = new Point(20, 288),
                Size     = new Size(60, 20),
                ForeColor = Color.FromArgb(80, 80, 100)
            };
            Controls.Add(overallLabel);

            _totalBar = new ProgressBar
            {
                Location = new Point(84, 286),
                Size     = new Size(376, 20),
                Minimum  = 0,
                Maximum  = Files.Count * 100,
                Value    = 0
            };
            Controls.Add(_totalBar);

            _detailLabel = new Label
            {
                Text      = "Bereit.",
                Location  = new Point(20, 314),
                Size      = new Size(440, 20),
                ForeColor = Color.FromArgb(100, 100, 120),
                Font      = new Font("Segoe UI", 8.5f)
            };
            Controls.Add(_detailLabel);

            _btnDownload = new Button
            {
                Text      = "Wörterbücher herunterladen",
                Location  = new Point(20, 348),
                Size      = new Size(220, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0, 112, 200),
                ForeColor = Color.White,
                Cursor    = Cursors.Hand,
                Font      = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            _btnDownload.FlatAppearance.BorderSize = 0;
            _btnDownload.Click += OnDownloadClicked;
            Controls.Add(_btnDownload);

            _btnSkip = new Button
            {
                Text      = "Überspringen",
                Location  = new Point(252, 348),
                Size      = new Size(120, 34),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(200, 200, 210),
                ForeColor = Color.FromArgb(60, 60, 80),
                Cursor    = Cursors.Hand
            };
            _btnSkip.FlatAppearance.BorderSize = 0;
            _btnSkip.Click += (_, _) => { DictionariesReady = false; Close(); };
            Controls.Add(_btnSkip);

            RefreshTotalBar();
        }


        private async void OnDownloadClicked(object? sender, EventArgs e)
        {
            _btnDownload.Enabled = false;
            _btnSkip.Text        = "Abbrechen";
            _btnSkip.Click      -= (_, _) => { DictionariesReady = false; Close(); };
            _btnSkip.Click      += (_, _) => { _cts.Cancel(); };

            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            try
            {
                using var http = new HttpClient();
                http.Timeout   = TimeSpan.FromSeconds(60);
                http.DefaultRequestHeaders.UserAgent.ParseAdd("TypoShield/2.0");

                foreach (var f in Files)
                {
                    string dest = Path.Combine(_dictDir, f.FileName);
                    if (File.Exists(dest))
                    {
                        SetRow(f.FileName, 100, "✓", Color.FromArgb(0, 160, 60));
                        continue;
                    }

                    SetDetail($"Lade {f.DisplayName}…");
                    SetRow(f.FileName, 0, "⬇", Color.FromArgb(0, 112, 200));

                    await DownloadFileAsync(http, f.Url, dest, f.FileName, token);

                    if (token.IsCancellationRequested) break;
                }

                if (!token.IsCancellationRequested)
                {
                    SetDetail("Alle Wörterbücher erfolgreich heruntergeladen!");
                    DictionariesReady = true;
                    _btnDownload.Text     = "Fertig - TypoShield starten";
                    _btnDownload.Enabled  = true;
                    _btnDownload.BackColor = Color.FromArgb(0, 150, 60);
                    _btnDownload.Click   -= OnDownloadClicked;
                    _btnDownload.Click   += (_, _) => Close();
                    _btnSkip.Visible      = false;
                }
            }
            catch (OperationCanceledException)
            {
                SetDetail("Download abgebrochen.");
                _btnDownload.Enabled = true;
                _btnDownload.Text    = "Erneut versuchen";
                _btnSkip.Text        = "Überspringen";
            }
            catch (Exception ex)
            {
                SetDetail($"Fehler: {ex.Message}");
                _btnDownload.Enabled = true;
                _btnDownload.Text    = "Erneut versuchen";
                _btnSkip.Text        = "Überspringen";
            }
        }

        private async Task DownloadFileAsync(HttpClient http, string url, string dest,
            string fileName, CancellationToken token)
        {
            using var response = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, token);
            response.EnsureSuccessStatusCode();

            long total    = response.Content.Headers.ContentLength ?? -1;
            long received = 0;

            await using var stream = await response.Content.ReadAsStreamAsync(token);
            await using var file   = new FileStream(dest, FileMode.Create, FileAccess.Write, FileShare.None);

            var buffer = new byte[8192];
            int read;

            while ((read = await stream.ReadAsync(buffer, token)) > 0)
            {
                await file.WriteAsync(buffer.AsMemory(0, read), token);
                received += read;

                if (total > 0)
                {
                    int pct = (int)(received * 100 / total);
                    SetRow(fileName, pct, "⬇", Color.FromArgb(0, 112, 200));
                    RefreshTotalBar();
                }
            }

            SetRow(fileName, 100, "✓", Color.FromArgb(0, 160, 60));
            RefreshTotalBar();
        }

        private void SetRow(string fileName, int progress, string icon, Color iconColor)
        {
            if (InvokeRequired) { Invoke(() => SetRow(fileName, progress, icon, iconColor)); return; }
            if (!_rows.TryGetValue(fileName, out var row)) return;
            row.bar.Value        = Math.Clamp(progress, 0, 100);
            row.statusIcon.Text  = icon;
            row.statusIcon.ForeColor = iconColor;
        }

        private void RefreshTotalBar()
        {
            if (InvokeRequired) { Invoke(RefreshTotalBar); return; }
            int total = 0;
            foreach (var (_, row) in _rows)
                total += row.bar.Value;
            _totalBar.Value = total;
        }

        private void SetDetail(string text)
        {
            if (InvokeRequired) { Invoke(() => SetDetail(text)); return; }
            _detailLabel.Text = text;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _cts.Cancel();
            base.OnFormClosing(e);
        }

        private record DictFile(string FileName, string Url, string DisplayName);
    }
}
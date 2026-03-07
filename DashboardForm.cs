using System;
using System.Drawing;
using System.Windows.Forms;

namespace TypoShieldV2
{
    public class DashboardForm : Form
    {
        private readonly SpellEngine  _engine;
        private readonly SpellChecker _spellChecker;

        private Label _errorsLabel  = null!;
        private Label _fixedLabel   = null!;
        private Label _dictLabel    = null!;

        public DashboardForm(SpellEngine engine, SpellChecker spellChecker)
        {
            _engine       = engine;
            _spellChecker = spellChecker;
            InitializeUI();
        }

        private void InitializeUI()
        {
            Text            = "TypoShield – Status";
            Size            = new Size(460, 340);
            MinimumSize     = new Size(400, 300);
            StartPosition   = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox     = false;
            BackColor       = Color.FromArgb(245, 245, 248);
            Font            = new Font("Segoe UI", 9f);

            var header = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 56,
                BackColor = Color.FromArgb(0, 112, 200)
            };
            var titleLabel = new Label
            {
                Text      = "🛡️ TypoShield v2",
                ForeColor = Color.White,
                Font      = new Font("Segoe UI", 13f, FontStyle.Bold),
                AutoSize  = true,
                Location  = new Point(16, 14)
            };
            header.Controls.Add(titleLabel);
            Controls.Add(header);

            var statsPanel = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 90,
                BackColor = Color.FromArgb(235, 242, 255),
                Padding   = new Padding(16, 12, 16, 12)
            };

            _errorsLabel = MakeStatCard("Fehler heute",   "0", Color.FromArgb(220, 80,  80));
            _fixedLabel  = MakeStatCard("Korrigiert",     "0", Color.FromArgb(0,  160,  80));

            _errorsLabel.Location = new Point(16,  16);
            _fixedLabel.Location  = new Point(160, 16);

            statsPanel.Controls.Add(_errorsLabel);
            statsPanel.Controls.Add(_fixedLabel);
            Controls.Add(statsPanel);

            var dictPanel = new Panel
            {
                Dock      = DockStyle.Top,
                Height    = 80,
                BackColor = Color.White,
                Padding   = new Padding(16, 10, 16, 10)
            };

            var dictTitle = new Label
            {
                Text      = "Wörterbücher",
                Font      = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(60, 60, 80),
                AutoSize  = true,
                Location  = new Point(16, 10)
            };

            _dictLabel = new Label
            {
                AutoSize  = true,
                Location  = new Point(16, 32),
                ForeColor = Color.FromArgb(80, 80, 100),
                Font      = new Font("Segoe UI", 9f)
            };

            UpdateDictStatus();

            var btnOpenDict = new Button
            {
                Text      = "Ordner öffnen",
                Location  = new Point(16, 52),
                Size      = new Size(130, 24),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0, 112, 200),
                ForeColor = Color.White,
                Cursor    = Cursors.Hand,
                Font      = new Font("Segoe UI", 8.5f)
            };
            btnOpenDict.FlatAppearance.BorderSize = 0;
            btnOpenDict.Click += (_, _) => OpenDictionaryFolder();

            dictPanel.Controls.Add(dictTitle);
            dictPanel.Controls.Add(_dictLabel);
            dictPanel.Controls.Add(btnOpenDict);
            Controls.Add(dictPanel);

            var bottomBar = new Panel
            {
                Dock      = DockStyle.Bottom,
                Height    = 48,
                BackColor = Color.FromArgb(235, 235, 240),
                Padding   = new Padding(8)
            };

            var btnRefresh = new Button
            {
                Text      = "Aktualisieren",
                Location  = new Point(8, 10),
                Size      = new Size(130, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(100, 100, 120),
                ForeColor = Color.White,
                Cursor    = Cursors.Hand
            };
            btnRefresh.FlatAppearance.BorderSize = 0;
            btnRefresh.Click += (_, _) => RefreshStats();

            var btnClose = new Button
            {
                Text      = "Schließen",
                Size      = new Size(100, 28),
                Anchor    = AnchorStyles.Right | AnchorStyles.Top,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(0, 112, 200),
                ForeColor = Color.White,
                Cursor    = Cursors.Hand
            };
            btnClose.FlatAppearance.BorderSize = 0;
            btnClose.Location = new Point(bottomBar.Width - 116, 10);
            btnClose.Anchor   = AnchorStyles.Right | AnchorStyles.Top;
            btnClose.Click   += (_, _) => Close();

            bottomBar.Controls.AddRange(new Control[] { btnRefresh, btnClose });
            Controls.Add(bottomBar);

            RefreshStats();
        }

        private static Label MakeStatCard(string title, string value, Color valueColor)
        {
            var card = new Label
            {
                Size      = new Size(130, 60),
                BackColor = Color.White,
                Text      = $"{value}\n{title}",
                TextAlign = ContentAlignment.MiddleCenter,
                Font      = new Font("Segoe UI", 9f),
                ForeColor = valueColor,
                BorderStyle = BorderStyle.FixedSingle
            };
            return card;
        }

        private void RefreshStats()
        {
            _errorsLabel.Text = $"{_engine.TodayErrors}\nFehler heute";
            _fixedLabel.Text  = $"{_engine.TodayFixed}\nKorrigiert";
            UpdateDictStatus();
        }

        private void UpdateDictStatus()
        {
            _dictLabel.Text = _spellChecker.IsReady
                ? "Wörterbücher geladen (DE + EN)"
                : "Keine Wörterbücher gefunden - bitte .dic/.aff Dateien ablegen";
            _dictLabel.ForeColor = _spellChecker.IsReady
                ? Color.FromArgb(0, 140, 60)
                : Color.FromArgb(200, 80, 0);
        }

        private static void OpenDictionaryFolder()
        {
            string path = System.IO.Path.Combine(AppContext.BaseDirectory, "Dictionaries");
            System.IO.Directory.CreateDirectory(path);
            System.Diagnostics.Process.Start("explorer.exe", path);
        }
    }
}
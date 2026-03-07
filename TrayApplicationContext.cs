using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace TypoShieldV2
{
    public class TrayApplicationContext : ApplicationContext
    {
        private readonly NotifyIcon         _trayIcon;
        private readonly GlobalKeyboardHook _hook;
        private readonly SpellChecker       _spellChecker;
        private readonly SpellEngine        _engine;
        private readonly SecurityGuard      _security;
        private bool     _enabled = true;
        private bool     _suppressedCached;
        private DateTime _lastContextCheck = DateTime.MinValue;
        private static readonly TimeSpan ContextCheckInterval = TimeSpan.FromMilliseconds(250);
        private CursorPopup? _activePopup;
        private string       _pendingWord = "";

        public TrayApplicationContext()
        {
            EnsureDictionariesFolder();

            _spellChecker = new SpellChecker();
            _engine       = new SpellEngine(_spellChecker);
            _security     = new SecurityGuard();

            _engine.WordMisspelled += OnWordMisspelled;
            _engine.WordCorrect    += (_, _) => DismissPopup();
            _engine.StatsChanged   += (_, _) => UpdateTooltip();

            _hook = new GlobalKeyboardHook();
            _hook.KeyPressed += OnKeyPressed;
            _hook.Install();

            _trayIcon = new NotifyIcon
            {
                Icon             = CreateTrayIcon(_enabled),
                Visible          = true,
                Text             = "TypoShield – wird gestartet…",
                ContextMenuStrip = BuildMenu()
            };
            _trayIcon.DoubleClick += (_, _) => ShowStatus();

            if (!_spellChecker.IsReady)
                RunSetupWizard();

            UpdateTooltip();
        }

        private static string DictionariesPath() =>
            Path.Combine(AppContext.BaseDirectory, "Dictionaries");

        private static void EnsureDictionariesFolder() =>
            Directory.CreateDirectory(DictionariesPath());

        private void RunSetupWizard()
        {
            using var wizard = new SetupWizard(DictionariesPath());
            wizard.ShowDialog();

            if (wizard.DictionariesReady)
            {
                _spellChecker.Reload();
                _trayIcon.BalloonTipTitle = "TypoShield – Bereit!";
                _trayIcon.BalloonTipText  = "Wörterbücher geladen. Rechtschreibprüfung ist aktiv.";
                _trayIcon.BalloonTipIcon  = ToolTipIcon.Info;
                _trayIcon.ShowBalloonTip(4000);
            }
        }

        private void OnKeyPressed(object? sender, Keys key)
        {
            if (!_enabled) return;

            if (key is not (Keys.LShiftKey or Keys.RShiftKey or Keys.LMenu or Keys.RMenu
                or Keys.LControlKey or Keys.RControlKey or Keys.CapsLock))
            {
                DismissPopup();
            }

            var now = DateTime.UtcNow;
            if (now - _lastContextCheck > ContextCheckInterval)
            {
                bool wasSuppressed = _suppressedCached;
                _suppressedCached  = _security.ShouldSuppressProcessing();
                _lastContextCheck  = now;
                if (!wasSuppressed && _suppressedCached)
                    _engine.ResetBuffer();
            }

            if (_suppressedCached) return;
            _engine.ProcessKey(key);
        }

        private void OnWordMisspelled(object? sender, MisspelledWordEventArgs e)
        {
            DismissPopup();
            _pendingWord = e.Word;

            _activePopup = new CursorPopup(e.Word, e.Suggestions, e.CursorPosition);
            _activePopup.SuggestionChosen += OnSuggestionChosen;
            _activePopup.Dismissed        += (_, _) => _activePopup = null;
            _activePopup.Show();
        }

        private void OnSuggestionChosen(object? sender, string correction)
        {
            int deleteCount = _pendingWord.Length + 1;
            for (int i = 0; i < deleteCount; i++)
                SendBackspace();

            string prev = Clipboard.GetText();
            Clipboard.SetText(correction + " ");
            SendPaste();

            System.Threading.Tasks.Task.Delay(300).ContinueWith(_ =>
            {
                try { Clipboard.SetText(prev); } catch { }
            });

            _engine.RecordFixed();
            UpdateTooltip();
            _activePopup = null;
        }

        private void DismissPopup()
        {
            if (_activePopup != null && !_activePopup.IsDisposed)
                _activePopup.SafeClose();
            _activePopup = null;
        }

        private static void SendBackspace()
        {
            NativeHookMethods.keybd_event(NativeHookMethods.VK_BACK, 0, 0, UIntPtr.Zero);
            NativeHookMethods.keybd_event(NativeHookMethods.VK_BACK, 0, NativeHookMethods.KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        private static void SendPaste()
        {
            NativeHookMethods.keybd_event(NativeHookMethods.VK_CONTROL, 0, 0, UIntPtr.Zero);
            NativeHookMethods.keybd_event(NativeHookMethods.VK_V, 0, 0, UIntPtr.Zero);
            NativeHookMethods.keybd_event(NativeHookMethods.VK_V, 0, NativeHookMethods.KEYEVENTF_KEYUP, UIntPtr.Zero);
            NativeHookMethods.keybd_event(NativeHookMethods.VK_CONTROL, 0, NativeHookMethods.KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        private ContextMenuStrip BuildMenu()
        {
            var menu = new ContextMenuStrip();

            var statusItem = new ToolStripMenuItem("Aktiv – klicken zum Pausieren");
            statusItem.Click += (_, _) => ToggleEnabled(statusItem);
            menu.Items.Add(statusItem);

            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Status anzeigen",       null, (_, _) => ShowStatus()));
            menu.Items.Add(new ToolStripMenuItem("Wörterbücher öffnen",   null, (_, _) => OpenDictionaryFolder()));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Beenden",               null, (_, _) => Shutdown()));

            return menu;
        }

        private void ToggleEnabled(ToolStripMenuItem item)
        {
            _enabled       = !_enabled;
            item.Text      = _enabled
                ? "Aktiv – klicken zum Pausieren"
                : "Pausiert – klicken zum Aktivieren";
            _trayIcon.Icon = CreateTrayIcon(_enabled);
            UpdateTooltip();
            if (!_enabled) DismissPopup();
        }

        private void UpdateTooltip()
        {
            string status = _enabled ? "aktiv" : "pausiert";
            string dict   = _spellChecker.IsReady ? "" : "Wörterbücher fehlen";
            _trayIcon.Text =
                $"TypoShield – {status}{dict}\n" +
                $"Fehler heute: {_engine.TodayErrors}  |  Korrigiert: {_engine.TodayFixed}";
        }

        private void ShowStatus()
        {
            using var dlg = new DashboardForm(_engine, _spellChecker);
            dlg.ShowDialog();
        }

        private static void OpenDictionaryFolder()
        {
            string path = DictionariesPath();
            Directory.CreateDirectory(path);
            System.Diagnostics.Process.Start("explorer.exe", path);
        }

        private static Icon CreateTrayIcon(bool enabled)
        {
            var bmp = new Bitmap(16, 16);
            using var g = Graphics.FromImage(bmp);
            g.Clear(Color.Transparent);
            Color c = enabled ? Color.FromArgb(0, 112, 200) : Color.Gray;
            using var brush     = new SolidBrush(c);
            using var font      = new Font("Arial", 7f, FontStyle.Bold);
            using var textBrush = new SolidBrush(Color.White);
            g.FillEllipse(brush, 1, 1, 14, 14);
            g.DrawString("T", font, textBrush, 3f, 3f);
            return Icon.FromHandle(bmp.GetHicon());
        }

        private void Shutdown()
        {
            DismissPopup();
            _hook.Uninstall();
            _trayIcon.Visible = false;
            _spellChecker.Dispose();
            _engine.Dispose();
            Application.Exit();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _hook.Dispose();
                _trayIcon.Dispose();
                _spellChecker.Dispose();
                _engine.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
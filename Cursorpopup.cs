using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TypoShieldV2
{
    public class CursorPopup : Form
    {
        private static readonly Color BgColor        = Color.FromArgb(30, 30, 30);
        private static readonly Color HeaderColor     = Color.FromArgb(45, 45, 48);
        private static readonly Color SuggestionColor = Color.FromArgb(40, 40, 43);
        private static readonly Color HoverColor      = Color.FromArgb(0, 112, 200);
        private static readonly Color TextColor       = Color.White;
        private static readonly Color SubtleColor     = Color.FromArgb(160, 160, 160);
        private static readonly Color RedColor        = Color.FromArgb(220, 80, 80);

        private readonly string _misspelledWord;
        private readonly List<string> _suggestions;
        private readonly System.Windows.Forms.Timer _autoCloseTimer;

        public event EventHandler<string>? SuggestionChosen;
        public event EventHandler? Dismissed;

        public CursorPopup(string misspelledWord, List<string> suggestions, Point screenPos)
        {
            _misspelledWord = misspelledWord;
            _suggestions    = suggestions;

            FormBorderStyle  = FormBorderStyle.None;
            ShowInTaskbar    = false;
            TopMost          = true;
            BackColor        = BgColor;
            Padding          = new Padding(0);
            StartPosition    = FormStartPosition.Manual;

            SetStyle(ControlStyles.Selectable, false);

            BuildUI();
            AdjustSize();
            PositionNearCursor(screenPos);

            _autoCloseTimer = new System.Windows.Forms.Timer { Interval = 4000 };
            _autoCloseTimer.Tick += (_, _) => SafeClose();
            _autoCloseTimer.Start();
        }

        private void BuildUI()
        {
            int y = 0;

            var header = new Panel
            {
                Location  = new Point(0, 0),
                Height    = 28,
                BackColor = HeaderColor
            };
            var headerLabel = new Label
            {
                Text      = $"✗  {_misspelledWord}",
                ForeColor = RedColor,
                Font      = new Font("Segoe UI", 9f, FontStyle.Bold),
                AutoSize  = false,
                Height    = 28,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding   = new Padding(10, 0, 0, 0)
            };
            header.Controls.Add(headerLabel);
            Controls.Add(header);
            y += 28;

            var divider = new Panel
            {
                Location  = new Point(0, y),
                Height    = 1,
                BackColor = Color.FromArgb(60, 60, 60)
            };
            Controls.Add(divider);
            y += 1;

            if (_suggestions.Count == 0)
            {
                var noSug = new Label
                {
                    Text      = "Keine Vorschläge",
                    Location  = new Point(0, y),
                    Height    = 28,
                    ForeColor = SubtleColor,
                    Font      = new Font("Segoe UI", 9f),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Padding   = new Padding(10, 0, 0, 0)
                };
                Controls.Add(noSug);
                y += 28;
            }
            else
            {
                for (int i = 0; i < _suggestions.Count; i++)
                {
                    var suggestion = _suggestions[i];
                    var btn = new SuggestionButton(suggestion, i == 0)
                    {
                        Location = new Point(0, y)
                    };
                    btn.SuggestionClicked += (_, s) =>
                    {
                        SuggestionChosen?.Invoke(this, s);
                        SafeClose();
                    };
                    Controls.Add(btn);
                    y += SuggestionButton.ItemHeight;
                }
            }

            var footer = new Label
            {
                Text      = "Esc · ignorieren",
                Location  = new Point(0, y),
                Height    = 22,
                ForeColor = SubtleColor,
                Font      = new Font("Segoe UI", 7.5f),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = HeaderColor
            };
            Controls.Add(footer);
            y += 22;
        }

        private void AdjustSize()
        {
            int maxWidth = 200;
            foreach (Control c in Controls)
                maxWidth = Math.Max(maxWidth, c.PreferredSize.Width + 20);

            foreach (Control c in Controls)
                c.Width = maxWidth;

            Size = new Size(maxWidth, Controls[^1].Bottom);
        }

        private void PositionNearCursor(Point screenPos)
        {
            var screen  = Screen.FromPoint(screenPos).WorkingArea;
            int x       = Math.Min(screenPos.X, screen.Right  - Width  - 4);
            int y       = screenPos.Y + 20;

            if (y + Height > screen.Bottom)
                y = screenPos.Y - Height - 4;

            Location = new Point(Math.Max(screen.Left, x), Math.Max(screen.Top, y));
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x08000000;
                return cp;
            }
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape) { SafeClose(); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        public void SafeClose()
        {
            _autoCloseTimer.Stop();
            Dismissed?.Invoke(this, EventArgs.Empty);
            if (!IsDisposed) Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _autoCloseTimer.Dispose();
            base.Dispose(disposing);
        }
    }

    internal class SuggestionButton : Control
    {
        public const int ItemHeight = 30;
        private static readonly Color NormalBg  = Color.FromArgb(30, 30, 30);
        private static readonly Color HoverBg   = Color.FromArgb(0, 112, 200);
        private static readonly Color PrimaryBg = Color.FromArgb(0, 90, 170);

        private bool _hovered;
        private readonly bool _isPrimary;
        private readonly string _suggestion;

        public event EventHandler<string>? SuggestionClicked;

        public SuggestionButton(string suggestion, bool isPrimary)
        {
            _suggestion = suggestion;
            _isPrimary  = isPrimary;
            Height      = ItemHeight;
            Cursor      = Cursors.Hand;
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g  = e.Graphics;
            var bg = _hovered ? HoverBg : (_isPrimary ? PrimaryBg : NormalBg);
            g.Clear(bg);

            using var font = new Font("Segoe UI", 9.5f, _isPrimary ? FontStyle.Bold : FontStyle.Regular);
            using var brush = new SolidBrush(Color.White);
            var textRect = new Rectangle(12, 0, Width - 24, Height);
            g.DrawString(_suggestion, font, brush, textRect,
                new StringFormat { LineAlignment = StringAlignment.Center });

            if (_isPrimary)
            {
                using var hintFont  = new Font("Segoe UI", 7.5f);
                using var hintBrush = new SolidBrush(Color.FromArgb(180, 220, 255));
                var hintRect = new Rectangle(0, 0, Width - 8, Height);
                g.DrawString("↵", hintFont, hintBrush, hintRect,
                    new StringFormat
                    {
                        Alignment     = StringAlignment.Far,
                        LineAlignment = StringAlignment.Center
                    });
            }
        }

        protected override void OnMouseEnter(EventArgs e) { _hovered = true;  Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { _hovered = false; Invalidate(); }
        protected override void OnClick(EventArgs e)      { SuggestionClicked?.Invoke(this, _suggestion); }
    }

    internal static partial class NativeMethods
    {
        [DllImport("user32.dll")]
        private static extern bool GetCaretPos(out POINT lpPoint);

        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr hWnd, ref POINT lpPoint);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool GetGUIThreadInfo(uint idThread, ref GUITHREADINFO lpgui);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct GUITHREADINFO
        {
            public uint cbSize, flags;
            public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret;
            public RECT rcCaret;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        public static Point GetCaretScreenPosition()
        {
            try
            {
                IntPtr fg      = GetForegroundWindow();
                uint   tid     = GetWindowThreadProcessId(fg, out _);
                var    guiInfo = new GUITHREADINFO { cbSize = (uint)Marshal.SizeOf<GUITHREADINFO>() };

                if (GetGUIThreadInfo(tid, ref guiInfo) && guiInfo.hwndCaret != IntPtr.Zero)
                {
                    var pt = new POINT { X = guiInfo.rcCaret.Left, Y = guiInfo.rcCaret.Bottom };
                    ClientToScreen(guiInfo.hwndCaret, ref pt);
                    return new Point(pt.X, pt.Y);
                }
            }
            catch { }
            return Cursor.Position;
        }
    }
}
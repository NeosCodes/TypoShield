using System;
using System.Text;
using System.Windows.Forms;

namespace TypoShieldV2
{
    public class SpellEngine : IDisposable
    {
        private readonly SpellChecker _spellChecker;
        private readonly StringBuilder _currentWord = new();

        public event EventHandler<MisspelledWordEventArgs>? WordMisspelled;
        public event EventHandler? WordCorrect;

        public int TodayErrors   { get; private set; }
        public int TodayFixed    { get; private set; }
        public event EventHandler? StatsChanged;

        public SpellEngine(SpellChecker spellChecker)
        {
            _spellChecker = spellChecker;
        }

        public void ProcessKey(Keys key)
        {
            if (key == Keys.Back)
            {
                if (_currentWord.Length > 0)
                    _currentWord.Remove(_currentWord.Length - 1, 1);
                return;
            }

            if (IsWordBoundary(key))
            {
                CheckCurrentWord();
                _currentWord.Clear();
                return;
            }

            char? c = KeyToChar(key);
            if (c.HasValue)
                _currentWord.Append(c.Value);
        }

        public void ResetBuffer()
        {
            _currentWord.Clear();
        }

        public void RecordFixed()
        {
            TodayFixed++;
            StatsChanged?.Invoke(this, EventArgs.Empty);
        }

        private void CheckCurrentWord()
        {
            string word = _currentWord.ToString();
            if (word.Length < 2) return;

            var suggestions = _spellChecker.CheckWord(word);

            if (suggestions == null)
            {
                WordCorrect?.Invoke(this, EventArgs.Empty);
                return;
            }

            TodayErrors++;
            StatsChanged?.Invoke(this, EventArgs.Empty);

            var cursorPos = NativeMethods.GetCaretScreenPosition();

            WordMisspelled?.Invoke(this, new MisspelledWordEventArgs(
                word, suggestions, cursorPos));
        }

        private static bool IsWordBoundary(Keys key) =>
            key is Keys.Space or Keys.Return or Keys.Tab
                or Keys.OemPeriod or Keys.Oemcomma
                or Keys.OemSemicolon or Keys.OemQuestion
                or Keys.OemOpenBrackets or Keys.OemCloseBrackets;

        private static char? KeyToChar(Keys key)
        {
            if (key >= Keys.A && key <= Keys.Z)
                return (char)('a' + (key - Keys.A));
            return null;
        }

        public void Dispose() { }
    }

    public class MisspelledWordEventArgs : EventArgs
    {
        public string Word           { get; }
        public System.Collections.Generic.List<string> Suggestions { get; }
        public System.Drawing.Point CursorPosition { get; }

        public MisspelledWordEventArgs(string word,
            System.Collections.Generic.List<string> suggestions,
            System.Drawing.Point cursorPosition)
        {
            Word           = word;
            Suggestions    = suggestions;
            CursorPosition = cursorPosition;
        }
    }
}
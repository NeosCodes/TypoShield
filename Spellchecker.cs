using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using WeCantSpell.Hunspell;

namespace TypoShieldV2
{
    public class SpellChecker : IDisposable
    {
        private WordList? _german;
        private WordList? _english;
        private bool _germanAvailable;
        private bool _englishAvailable;
        private readonly Queue<string> _recentWords = new();
        private int _germanScore = 0;
        private int _englishScore = 0;
        private const int WindowSize = 20;
        public bool IsReady => _germanAvailable || _englishAvailable;
        public void Reload()
        {
            _german          = null;
            _english         = null;
            _germanAvailable = false;
            _englishAvailable = false;
            LoadDictionaries();
        }

        public SpellChecker()
        {
            LoadDictionaries();
        }

        private void LoadDictionaries()
        {
            string baseDir = AppContext.BaseDirectory;
            string dictDir = Path.Combine(baseDir, "Dictionaries");

            TryLoadLanguage(dictDir, "de_DE", ref _german, ref _germanAvailable);
            TryLoadLanguage(dictDir, "en_US", ref _english, ref _englishAvailable);
        }

        private static void TryLoadLanguage(string dictDir, string name,
            ref WordList? wordList, ref bool available)
        {
            try
            {
                string dic = Path.Combine(dictDir, $"{name}.dic");
                string aff = Path.Combine(dictDir, $"{name}.aff");
                if (File.Exists(dic) && File.Exists(aff))
                {
                    wordList  = WordList.CreateFromFiles(dic, aff);
                    available = true;
                }
            }
            catch { available = false; }
        }

        public void FeedWord(string word)
        {
            if (word.Length < 3) return;

            _recentWords.Enqueue(word);
            if (_recentWords.Count > WindowSize)
                _recentWords.Dequeue();

            _germanScore  = _recentWords.Count(w => _german?.Check(w)  == true);
            _englishScore = _recentWords.Count(w => _english?.Check(w) == true);
        }

        private Language DetectedLanguage =>
            _englishScore > _germanScore ? Language.English : Language.German;

        public List<string>? CheckWord(string word)
        {
            if (word.Length < 2) return null;
            if (IsAllCaps(word))  return null;
            if (IsNumber(word))   return null;

            var primary   = DetectedLanguage == Language.German ? _german  : _english;
            var secondary = DetectedLanguage == Language.German ? _english : _german;

            if (primary != null && primary.Check(word))
            {
                FeedWord(word);
                return null;
            }

            if (secondary != null && secondary.Check(word))
            {
                FeedWord(word);
                return null;
            }
            var suggestions = new List<string>();

            if (primary != null)
                suggestions.AddRange(primary.Suggest(word).Take(5));

            if (secondary != null)
            {
                foreach (var s in secondary.Suggest(word).Take(3))
                    if (!suggestions.Contains(s))
                        suggestions.Add(s);
            }

            return suggestions.Take(5).ToList();
        }

        private static bool IsAllCaps(string w) => w.Length > 1 && w.All(char.IsUpper);
        private static bool IsNumber(string w)  => w.All(c => char.IsDigit(c) || c == '.' || c == ',');

        public void Dispose()
        { }

        private enum Language { German, English }
    }
}
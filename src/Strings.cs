using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;

namespace KidNotepad
{
    /// <summary>
    /// Every word the app shows, in every language it knows.
    /// To add a language: add one column to the table below (and its code to
    /// <see cref="Translated"/>). The README lists the same table for contributors.
    /// </summary>
    internal static class Strings
    {
        /// <summary>Languages with a full translation, in menu order (ISO 639-1 codes).</summary>
        public static readonly string[] Translated = { "en", "kk", "ru" };

        //                          key              English                Қазақша                           Русский
        private static readonly string[][] Table =
        {
            new[] { "Draw",          "Draw",                "Сурет салу",                      "Рисовать" },
            new[] { "Write",         "Write",               "Жазу",                            "Писать" },
            new[] { "Clear",         "Clear",               "Тазалау",                         "Очистить" },
            new[] { "SavePicture",   "Save picture",        "Суретті сақтау",                  "Сохранить рисунок" },
            new[] { "Saved",         "Saved to Pictures",   "«Суреттер» қалтасына сақталды",   "Сохранено в «Изображения»" },
            new[] { "SavedShort",    "Saved",               "Сақталды",                        "Сохранено" },
            new[] { "NotSaved",      "Couldn't save the picture", "Суретті сақтау мүмкін болмады", "Не удалось сохранить рисунок" },
            new[] { "NotSavedShort", "Not saved",           "Сақталмады",                      "Не сохранено" },
            new[] { "NoTranslation", "No translation yet",  "Әзірге аудармасы жоқ",            "Перевода пока нет" },
            new[] { "LanguageName",  "English",             "Қазақша",                         "Русский" },
        };

        private static readonly Dictionary<string, string[]> _byKey = BuildIndex();
        private static int _column = 1;   // 1 = English

        /// <summary>The interface language code, e.g. "en".</summary>
        public static string Current { get { return Translated[_column - 1]; } }

        public static bool IsTranslated(string code)
        {
            return Array.IndexOf(Translated, code) >= 0;
        }

        public static void SetLanguage(string code)
        {
            int i = Array.IndexOf(Translated, code);
            if (i >= 0) _column = i + 1;
        }

        /// <summary>Starts in the Windows display language if there is a translation, else English.</summary>
        public static void PickStartLanguage()
        {
            try { SetLanguage(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName); }
            catch { }
        }

        /// <summary>The text for <paramref name="key"/> in the interface language (English if missing).</summary>
        public static string Get(string key)
        {
            string[] row;
            if (!_byKey.TryGetValue(key, out row)) return key;
            string s = _column < row.Length ? row[_column] : null;
            return string.IsNullOrEmpty(s) ? row[1] : s;
        }

        /// <summary>The short label shown in the menu, e.g. "EN", "KZ", "RU".</summary>
        public static string ShortLabel(string code)
        {
            if (code == "kk") return "KZ";   // what people in Kazakhstan expect to see
            if (code == "uk") return "UA";   // "UK" would read as English (United Kingdom)
            return code.ToUpperInvariant();
        }

        /// <summary>
        /// The languages to offer in the menu: all translated ones, then the other
        /// languages of the installed keyboards (one entry per language, so English US
        /// and English UK become one "EN"). Never more than <paramref name="max"/>.
        /// </summary>
        public static List<string> MenuLanguages(IList<InputLanguage> keyboards, int max)
        {
            var list = new List<string>(Translated);
            if (keyboards == null) return list;
            int looked = 0;
            foreach (var kb in keyboards)
            {
                if (list.Count >= max || ++looked > 64) break;   // a sane limit, whatever is installed
                try
                {
                    string code = kb.Culture.TwoLetterISOLanguageName;
                    if (code.Length >= 2 && code.Length <= 3 && !list.Contains(code)) list.Add(code);
                }
                catch { }   // a broken or unknown layout: just skip it
            }
            return list;
        }

        private static Dictionary<string, string[]> BuildIndex()
        {
            var d = new Dictionary<string, string[]>();
            foreach (var row in Table) d[row[0]] = row;
            return d;
        }
    }
}

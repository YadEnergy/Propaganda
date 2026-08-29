using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace ProjectTruth.Localization
{
    public static class LocalizedContent
    {
        public const string EnglishCode = "en";
        public const string RussianCode = "ru";
        public const string UkrainianCode = "uk";

        private static LocalizationCatalog catalog;
        private static string localeCode = EnglishCode;
        private static bool subscribed;

        public static event Action LocaleChanged;
        public static string LocaleCode => localeCode;
        public static LocalizationCatalog Catalog => catalog;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            catalog = null;
            localeCode = EnglishCode;
            subscribed = false;
            LocaleChanged = null;
        }

        public static void Initialize(LocalizationCatalog value, string savedLocaleCode)
        {
            catalog = value;
            localeCode = NormalizeCode(savedLocaleCode);
            if (catalog == null)
                return;

            if (!LocalizationSettings.HasSettings)
            {
                LocalizationSettings runtimeSettings =
                    ScriptableObject.CreateInstance<LocalizationSettings>();
                runtimeSettings.name = "Project Truth Localization Settings";
                LocalizationSettings.Instance = runtimeSettings;
            }

            LocalesProvider provider = new LocalesProvider();
            provider.AddLocale(catalog.English);
            provider.AddLocale(catalog.Russian);
            provider.AddLocale(catalog.Ukrainian);

            Locale selected = catalog.GetLocale(localeCode) ?? catalog.English;
            LocalizationSettings.AvailableLocales = provider;
            LocalizationSettings.StartupLocaleSelectors.Clear();
            if (selected != null)
            {
                LocalizationSettings.StartupLocaleSelectors.Add(
                    new SpecificLocaleSelector { LocaleId = selected.Identifier });
            }
            LocalizationSettings.ProjectLocale = catalog.English;

            if (!subscribed)
            {
                LocalizationSettings.SelectedLocaleChanged += HandleSelectedLocaleChanged;
                subscribed = true;
            }

            if (selected != null)
                LocalizationSettings.SelectedLocale = selected;
        }

        public static void SelectLocale(string code)
        {
            string nextCode = NormalizeCode(code);
            if (localeCode == nextCode)
                return;
            localeCode = nextCode;
            Locale selected = catalog == null ? null : catalog.GetLocale(localeCode);
            if (selected != null)
                LocalizationSettings.SelectedLocale = selected;
            LocaleChanged?.Invoke();
        }

        public static string Get(string table, string key, string fallback, params object[] arguments)
        {
            StringTable stringTable = catalog == null ? null : catalog.GetTable(table, localeCode);
            StringTableEntry entry = stringTable?.GetEntry(key);
            if (entry == null)
                return FormatFallback(fallback, arguments);

            string value;
            if (arguments != null && arguments.Length > 0)
            {
                // Dynamic player-facing templates use Unity Localization's SmartFormat path.
                // The metadata is enabled on the loaded locale entry, so future translations
                // can freely reorder arguments or introduce plural selectors.
                entry.IsSmart = true;
                value = entry.GetLocalizedString(GetCulture(localeCode), arguments);
            }
            else
            {
                value = entry.GetLocalizedString();
            }
            return value == null
                ? FormatFallback(fallback, arguments)
                : value;
        }

        public static bool TryResolveEnglishValue(string value, out string table, out string key)
        {
            if (catalog != null)
                return catalog.TryFindEnglishValue(value, out table, out key);

            table = null;
            key = null;
            return false;
        }

        public static string GetByEnglish(string fallback, params object[] arguments)
        {
            return TryResolveEnglishValue(fallback, out string table, out string key)
                ? Get(table, key, fallback, arguments)
                : FormatFallback(fallback, arguments, GetCulture(localeCode));
        }

        public static string NormalizeCode(string code)
        {
            return code switch
            {
                RussianCode => RussianCode,
                UkrainianCode => UkrainianCode,
                _ => EnglishCode
            };
        }

        private static void HandleSelectedLocaleChanged(Locale locale)
        {
            string nextCode = NormalizeCode(locale?.Identifier.Code);
            if (localeCode == nextCode)
                return;
            localeCode = nextCode;
            LocaleChanged?.Invoke();
        }

        private static CultureInfo GetCulture(string code)
        {
            return code switch
            {
                RussianCode => CultureInfo.GetCultureInfo("ru-RU"),
                UkrainianCode => CultureInfo.GetCultureInfo("uk-UA"),
                _ => CultureInfo.GetCultureInfo("en-US")
            };
        }

        private static string FormatFallback(
            string fallback,
            IReadOnlyList<object> arguments,
            CultureInfo culture = null)
        {
            if (string.IsNullOrEmpty(fallback) || arguments == null || arguments.Count == 0)
                return fallback ?? string.Empty;

            object[] values = arguments as object[];
            if (values == null)
            {
                values = new object[arguments.Count];
                for (int index = 0; index < arguments.Count; index++)
                    values[index] = arguments[index];
            }

            return string.Format(culture ?? GetCulture(localeCode), fallback, values);
        }
    }
}

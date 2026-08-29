using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

namespace ProjectTruth.Localization
{
    [CreateAssetMenu(fileName = "LocalizationCatalog", menuName = "Project Truth/Localization/Catalog")]
    public sealed class LocalizationCatalog : ScriptableObject
    {
        [Serializable]
        private sealed class TableSet
        {
            [SerializeField] private string collectionName;
            [SerializeField] private StringTable english;
            [SerializeField] private StringTable russian;
            [SerializeField] private StringTable ukrainian;

            public string CollectionName => collectionName;
            public StringTable English => english;

            public StringTable ForLocale(string code)
            {
                return code switch
                {
                    "ru" => russian != null ? russian : english,
                    "uk" => ukrainian != null ? ukrainian : english,
                    _ => english
                };
            }
        }

        [SerializeField] private Locale english;
        [SerializeField] private Locale russian;
        [SerializeField] private Locale ukrainian;
        [SerializeField] private List<TableSet> tables = new List<TableSet>();

        private readonly Dictionary<string, TableSet> tableLookup =
            new Dictionary<string, TableSet>(StringComparer.Ordinal);
        private readonly Dictionary<string, (string table, string key)> englishValueLookup =
            new Dictionary<string, (string table, string key)>(StringComparer.Ordinal);

        public Locale English => english;
        public Locale Russian => russian;
        public Locale Ukrainian => ukrainian;

        public Locale GetLocale(string code)
        {
            return code switch
            {
                "ru" => russian,
                "uk" => ukrainian,
                _ => english
            };
        }

        public StringTable GetTable(string collectionName, string localeCode)
        {
            EnsureLookups();
            return tableLookup.TryGetValue(collectionName, out TableSet set)
                ? set.ForLocale(localeCode)
                : null;
        }

        public bool TryFindEnglishValue(string value, out string table, out string key)
        {
            EnsureLookups();
            if (!string.IsNullOrEmpty(value) &&
                englishValueLookup.TryGetValue(value, out (string table, string key) match))
            {
                table = match.table;
                key = match.key;
                return true;
            }

            table = null;
            key = null;
            return false;
        }

        private void EnsureLookups()
        {
            if (tableLookup.Count != 0)
                return;

            foreach (TableSet set in tables)
            {
                if (set == null || string.IsNullOrEmpty(set.CollectionName))
                    continue;

                tableLookup[set.CollectionName] = set;
                if (set.English == null)
                    continue;

                foreach (StringTableEntry entry in set.English.Values)
                {
                    string value = entry?.Value;
                    string key = entry?.Key;
                    if (!string.IsNullOrEmpty(value) &&
                        !string.IsNullOrEmpty(key) &&
                        !englishValueLookup.ContainsKey(value))
                    {
                        englishValueLookup.Add(value, (set.CollectionName, key));
                    }
                }
            }
        }
    }
}

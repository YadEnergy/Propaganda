using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ProjectTruth.Localization
{
    [DisallowMultipleComponent]
    public sealed class LocalizedStaticTextBinder : MonoBehaviour
    {
        private sealed class Binding
        {
            public TMP_Text Target;
            public string Table;
            public string Key;
            public string Fallback;
        }

        private readonly List<Binding> bindings = new List<Binding>();
        private readonly HashSet<TMP_Text> boundTargets = new HashSet<TMP_Text>();

        private void OnEnable()
        {
            LocalizedContent.LocaleChanged += DiscoverAndRefresh;
        }

        private void Start()
        {
            DiscoverAndRefresh();
        }

        private void OnDisable()
        {
            LocalizedContent.LocaleChanged -= DiscoverAndRefresh;
        }

        public void DiscoverAndRefresh()
        {
            TMP_Text[] texts = FindObjectsByType<TMP_Text>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            foreach (TMP_Text target in texts)
            {
                if (target == null || boundTargets.Contains(target))
                    continue;

                string source = target.text;
                if (source == "INSIDE JOB" ||
                    !LocalizedContent.TryResolveEnglishValue(source, out string table, out string key))
                {
                    continue;
                }

                bindings.Add(new Binding
                {
                    Target = target,
                    Table = table,
                    Key = key,
                    Fallback = source
                });
                boundTargets.Add(target);
            }

            Refresh();
        }

        private void Refresh()
        {
            for (int index = bindings.Count - 1; index >= 0; index--)
            {
                Binding binding = bindings[index];
                if (binding.Target == null)
                {
                    bindings.RemoveAt(index);
                    continue;
                }

                binding.Target.text = LocalizedContent.Get(
                    binding.Table,
                    binding.Key,
                    binding.Fallback);
            }
        }
    }
}

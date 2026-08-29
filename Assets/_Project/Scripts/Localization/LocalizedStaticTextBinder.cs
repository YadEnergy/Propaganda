using System.Collections.Generic;
using ProjectTruth.UI;
using TMPro;
using UnityEngine;

namespace ProjectTruth.Localization
{
    [DisallowMultipleComponent]
    public sealed class LocalizedStaticTextBinder : MonoBehaviour
    {
        private const string EnglishFontResourcePath =
            "Fonts & Materials/Jersey25-Regular SDF";
        private const string CyrillicFontResourcePath =
            "Fonts & Materials/pixel-ultima-bold SDF";
        private const string CrtTextShaderName =
            "ProjectTruth/TextMeshPro/Main Menu Title CRT";

        private sealed class Binding
        {
            public TMP_Text Target;
            public string Table;
            public string Key;
            public string Fallback;
        }

        private readonly List<Binding> bindings = new List<Binding>();
        private readonly HashSet<TMP_Text> boundTargets = new HashSet<TMP_Text>();
        private TMP_FontAsset englishFont;
        private TMP_FontAsset cyrillicFont;
        private bool applyingFont;

        private void OnEnable()
        {
            LocalizedContent.LocaleChanged += DiscoverAndRefresh;
            TMPro_EventManager.TEXT_CHANGED_EVENT.Add(HandleTextChanged);
        }

        private void Start()
        {
            DiscoverAndRefresh();
        }

        private void OnDisable()
        {
            LocalizedContent.LocaleChanged -= DiscoverAndRefresh;
            TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(HandleTextChanged);
        }

        public void DiscoverAndRefresh()
        {
            LoadFonts();
            TMP_Text[] texts = FindObjectsByType<TMP_Text>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);
            foreach (TMP_Text target in texts)
            {
                if (target == null)
                    continue;

                ApplyLocalizedFont(target);
                if (boundTargets.Contains(target))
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

        private void HandleTextChanged(Object changedObject)
        {
            if (applyingFont || changedObject is not TMP_Text target)
                return;

            LoadFonts();
            ApplyLocalizedFont(target);
        }

        private void LoadFonts()
        {
            if (englishFont == null)
                englishFont = Resources.Load<TMP_FontAsset>(EnglishFontResourcePath);
            if (cyrillicFont == null)
                cyrillicFont = Resources.Load<TMP_FontAsset>(CyrillicFontResourcePath);
        }

        private void ApplyLocalizedFont(TMP_Text target)
        {
            if (
                target == null ||
                target.GetComponentInParent<NewspaperView>(true) != null)
            {
                return;
            }

            bool useCyrillic =
                LocalizedContent.LocaleCode == LocalizedContent.RussianCode ||
                LocalizedContent.LocaleCode == LocalizedContent.UkrainianCode;
            TMP_FontAsset selectedFont = useCyrillic ? cyrillicFont : englishFont;
            if (selectedFont == null)
                return;

            Material currentMaterial = target.fontSharedMaterial;
            bool preserveCrtMaterial =
                currentMaterial != null &&
                currentMaterial.shader != null &&
                currentMaterial.shader.name == CrtTextShaderName;
            if (
                !preserveCrtMaterial &&
                target.font == selectedFont &&
                target.fontSharedMaterial == selectedFont.material)
            {
                return;
            }

            applyingFont = true;
            try
            {
                target.font = selectedFont;
                if (preserveCrtMaterial)
                {
                    ConfigureCrtMaterial(currentMaterial, selectedFont.material);
                    target.fontSharedMaterial = currentMaterial;
                }
                else
                {
                    target.fontSharedMaterial = selectedFont.material;
                }
                target.SetAllDirty();
            }
            finally
            {
                applyingFont = false;
            }
        }

        private static void ConfigureCrtMaterial(Material target, Material fontMaterial)
        {
            if (target == null || fontMaterial == null)
                return;

            CopyTexture(fontMaterial, target, "_MainTex");
            CopyFloat(fontMaterial, target, "_GradientScale");
            CopyFloat(fontMaterial, target, "_TextureWidth");
            CopyFloat(fontMaterial, target, "_TextureHeight");
        }

        private static void CopyTexture(Material source, Material target, string property)
        {
            if (source.HasProperty(property) && target.HasProperty(property))
                target.SetTexture(property, source.GetTexture(property));
        }

        private static void CopyFloat(Material source, Material target, string property)
        {
            if (source.HasProperty(property) && target.HasProperty(property))
                target.SetFloat(property, source.GetFloat(property));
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

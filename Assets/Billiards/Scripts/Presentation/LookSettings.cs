using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Billiards.Presentation
{
    /// <summary>Colour theme and lettering of the whole interface, applied at once and remembered.</summary>
    public sealed class LookSettings : MonoBehaviour
    {
        // In the order of the buttons in Settings.uxml; the classes are in Palette.uss. "" = the default colours.
        private static readonly string[] ThemeClasses = { "", "theme-burgundy", "theme-night", "theme-contrast" };

        // Row of the weight table that UI Toolkit uses for "bold".
        private const int BoldWeight = 7;

        [SerializeField] private UIDocument document;
        [Tooltip("One entry per lettering, in the order of the buttons in Settings.uxml.")]
        [SerializeField] private Font[] textFonts;
        [Tooltip("Used wherever the style sheets ask for bold: titles, names, numbers and key caps.")]
        [SerializeField] private Font[] headingFonts;

        private VisualElement hud;
        private OptionRow themes;
        private OptionRow fonts;
        private FontAsset[] fontAssets;

        private void OnEnable()
        {
            VisualElement root = document.rootVisualElement;
            hud = root.Q<VisualElement>("hud");
            fontAssets = new FontAsset[textFonts.Length];
            LookPreview.Build(root.Q<VisualElement>("lookPreview"));

            themes = new OptionRow(root.Q<VisualElement>("themeOptions"), "Look.Theme");
            fonts = new OptionRow(root.Q<VisualElement>("fontOptions"), "Look.Font");
            themes.Changed += ApplyTheme;
            fonts.Changed += ApplyFont;
            ApplyTheme();
            ApplyFont();
        }

        private void OnDisable()
        {
            themes.Changed -= ApplyTheme;
            fonts.Changed -= ApplyFont;
            themes.Unbind();
            fonts.Unbind();
        }

        private void ApplyTheme()
        {
            for (int i = 0; i < ThemeClasses.Length; i++)
            {
                if (ThemeClasses[i] != "") hud.EnableInClassList(ThemeClasses[i], i == themes.Selected);
            }

            // Icons and the title are painted with the text colour of their element, but a new colour alone
            // does not make them paint again.
            hud.Query<VisualElement>().ForEach(element => element.MarkDirtyRepaint());
        }

        // Every text below the HUD element inherits its font.
        private void ApplyFont()
        {
            hud.style.unityFontDefinition = FontDefinition.FromSDFFont(FontAt(fonts.Selected));
        }

        private FontAsset FontAt(int index)
        {
            if (fontAssets[index] == null)
            {
                fontAssets[index] = FontAsset.CreateFontAsset(textFonts[index]);
                fontAssets[index].fontWeightTable[BoldWeight].regularTypeface =
                    FontAsset.CreateFontAsset(headingFonts[index]);
            }
            return fontAssets[index];
        }
    }
}

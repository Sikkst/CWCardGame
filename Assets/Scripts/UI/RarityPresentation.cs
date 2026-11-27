using System;
using CardGamePrototype.Cards;
using UnityEngine;

namespace CardGamePrototype.UI
{
    /// <summary>Shared rarity names and palette for cards and pact labels.</summary>
    public static class RarityPresentation
    {
        public static string GetName(ContentRarity rarity)
        {
            switch (rarity)
            {
                case ContentRarity.Common: return "Звичайна";
                case ContentRarity.Rare: return "Рідкісна";
                case ContentRarity.Epic: return "Епічна";
                case ContentRarity.Legendary: return "Легендарна";
                default: throw new ArgumentOutOfRangeException(nameof(rarity));
            }
        }

        public static Color GetAccentColor(ContentRarity rarity)
        {
            switch (rarity)
            {
                case ContentRarity.Common: return new Color(0.65f, 0.68f, 0.72f, 1f);
                case ContentRarity.Rare: return new Color(0.35f, 0.65f, 1f, 1f);
                case ContentRarity.Epic: return new Color(0.75f, 0.4f, 1f, 1f);
                case ContentRarity.Legendary: return new Color(1f, 0.7f, 0.2f, 1f);
                default: throw new ArgumentOutOfRangeException(nameof(rarity));
            }
        }

        public static Color GetCardColor(ContentRarity rarity)
        {
            return Color.Lerp(Color.black, GetAccentColor(rarity), 0.55f);
        }

        public static string Colorize(string label, ContentRarity rarity)
        {
            return "<color=#" + ColorUtility.ToHtmlStringRGB(GetAccentColor(rarity)) + ">" + label + "</color>";
        }
    }
}

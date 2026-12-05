using System.Text;
using CardGamePrototype.Battle;
using CardGamePrototype.Cards;
using UnityEngine;
using UnityEngine.UI;

namespace CardGamePrototype.UI
{
    /// <summary>Builds card visuals from definitions and live creature statistics, without executing game rules.</summary>
    public static class CardFaceView
    {
        public static string CategoryName(CardCategory category) => category == CardCategory.PhysicalAction
            ? "Фізична дія" : category == CardCategory.Spell ? "Заклинання" : "Прикликання";

        public static string RulesText(CardDefinition card)
        {
            string text = card.Description + (card.Exhausts ? "\nВиснаження." : "");
            foreach (CardEffectDefinition effect in card.Effects)
                if (effect.Effect == CardEffect.Summon && effect.Creature != null)
                    text += "\n" + effect.Creature.Attack + " АТК  /  " + effect.Creature.MaxHealth + " здоров’я";
            return text;
        }

        /// <summary>Replaces a text button face; its existing action and interactability remain owned by its controller.</summary>
        public static void ApplyCard(Button button, CardDefinition card)
        {
            RemoveOldLabel(button);
            StyleButton(button, RarityPresentation.GetAccentColor(card.Rarity));
            BuildCard((RectTransform)button.transform, card, false);
            if (!button.interactable)
                button.transform.Find("Inspect Hint").GetComponent<Text>().text = "Недоступна • наведіть для опису";
            button.gameObject.AddComponent<CardInspection>().Bind(card);
        }

        public static void ApplyCreature(Button button, CreatureState creature, bool enemy, bool selected = false)
        {
            RemoveOldLabel(button);
            Color accent = selected ? OccultTheme.Gold : enemy
                ? new Color(.77f, .35f, .31f) : new Color(.38f, .72f, .63f);
            StyleButton(button, accent);
            var root = (RectTransform)button.transform;
            if (creature == null)
            {
                Label(root, "Empty Slot", "Порожньо", 8, 66, 159, 36, 18, OccultTheme.Muted);
                return;
            }
            Label(root, "Creature Name", creature.Definition.DisplayName, 6, 3, 163, 42, 17, OccultTheme.Paper);
            Artwork(root, creature.Definition.Artwork, creature.Definition.ArtworkFocus, 8, 48, 159, 66, "ІСТОТА");
            Label(root, "Creature Stats", creature.Attack + " АТК     " + creature.Health + "/" + creature.MaxHealth + " ОЗ",
                6, 118, 163, 25, 19, OccultTheme.Paper);
            Label(root, "Creature Defence", "Блок " + creature.Block + " • Статуси " + creature.Statuses.Count,
                6, 145, 163, 20, 15, OccultTheme.Muted);
            Label(root, "Creature Readiness", enemy ? "ВОРОГ  #" + creature.Id
                : creature.CanAttack ? "ГОТОВА АТАКУВАТИ" : "ОЧІКУЄ ХОДУ", 6, 168, 163, 18, 13, accent);
            button.gameObject.AddComponent<CardInspection>().Bind(creature, enemy);
        }

        public static void BuildCard(RectTransform root, CardDefinition card, bool expanded)
        {
            float width = root.sizeDelta.x;
            Color accent = RarityPresentation.GetAccentColor(card.Rarity);
            if (expanded || BattleFrameStyle.AppliesTo(root)) OccultTheme.Frame(root, accent);
            float badgeWidth = expanded ? 49 : 38;
            GameObject badge = Box(root, "Cost Badge", card.CostResource == CardCostResource.Mana
                ? new Color(.10f, .24f, .30f) : OccultTheme.Burgundy, 7, 7, badgeWidth, 38);
            Label((RectTransform)badge.transform, "Cost Value", card.Cost.ToString(), 0, 0, badgeWidth, 24, 21, OccultTheme.Paper);
            Label((RectTransform)badge.transform, "Cost Resource", card.CostResource == CardCostResource.Mana ? "МАНА" : "КРОВ",
                0, 23, badgeWidth, 13, 10, OccultTheme.Paper);
            Text title = Label(root, "Card Name", card.DisplayName, badgeWidth + 15, 3, width - badgeWidth - 22, 44,
                expanded ? 24 : 17, OccultTheme.Paper);
            if (expanded) title.fontStyle = FontStyle.Bold;
            float artHeight = expanded ? 330 : root.sizeDelta.y - 162;
            Artwork(root, card.Artwork, card.ArtworkFocus, 8, 49, width - 16, artHeight, CategoryName(card.Category));
            Label(root, "Card Type And Rarity", CategoryName(card.Category) + "\n" + RarityPresentation.GetName(card.Rarity)
                + (!expanded && card.Exhausts ? " • Виснаж." : ""),
                8, 53 + artHeight, width - 16, expanded ? 44 : 34, expanded ? 17 : 14, accent);
            Text rules = Label(root, "Card Rules", expanded ? RulesText(card) : card.Description,
                10, (expanded ? 104 : 88) + artHeight, width - 20,
                expanded ? root.sizeDelta.y - artHeight - 120 : 58, expanded ? 21 : 16, OccultTheme.Paper);
            rules.alignment = TextAnchor.UpperLeft;
            if (!expanded) Label(root, "Inspect Hint", "Наведіть для подробиць", 8, root.sizeDelta.y - 14, width - 16, 12, 10, OccultTheme.Muted);
        }

        public static void BuildCreatureDetails(RectTransform root, CreatureState creature, bool enemy)
        {
            Color accent = enemy ? new Color(.77f, .35f, .31f) : new Color(.38f, .72f, .63f);
            OccultTheme.Frame(root, accent);
            Label(root, "Creature Name", creature.Definition.DisplayName, 12, 8, root.sizeDelta.x - 24, 42, 25, OccultTheme.Paper);
            Artwork(root, creature.Definition.Artwork, creature.Definition.ArtworkFocus, 12, 55, root.sizeDelta.x - 24, 330, "ІСТОТА");
            var details = new StringBuilder();
            details.Append(enemy ? "ВОРОЖА ІСТОТА" : "СОЮЗНА ІСТОТА").Append("  #").Append(creature.Id)
                .Append("\n\nАтака: ").Append(creature.Attack).Append("\nЗдоров’я: ").Append(creature.Health)
                .Append('/').Append(creature.MaxHealth).Append("\nБлок: ").Append(creature.Block);
            if (!enemy) details.Append(creature.CanAttack ? "\nГотова атакувати." : "\nОчікує наступного ходу.");
            foreach (CreatureAbilityDefinition ability in creature.Definition.Abilities)
                details.Append("\n\n").Append(ability.DisplayName);
            foreach (StatusState status in creature.Statuses)
                details.Append("\n\n").Append(status.Definition.DisplayName).Append(" — ").Append(status.RemainingTurns)
                    .Append(" ход.\n").Append(status.Definition.Description);
            Text text = Label(root, "Creature Details", details.ToString(), 14, 397, root.sizeDelta.x - 28, root.sizeDelta.y - 411, 20, OccultTheme.Paper);
            text.alignment = TextAnchor.UpperLeft;
        }

        private static void StyleButton(Button button, Color accent)
        {
            button.image.color = Color.white;
            var colors = button.colors;
            colors.normalColor = new Color(.065f, .060f, .065f);
            colors.highlightedColor = new Color(.16f, .13f, .12f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color(.24f, .18f, .13f);
            // Disabled cards keep legible text; the hand face adds an explicit unavailability hint.
            colors.disabledColor = new Color(.035f, .035f, .04f);
            button.colors = colors;
            OccultTheme.Frame((RectTransform)button.transform, accent);
        }

        private static void RemoveOldLabel(Button button)
        {
            Text old = button.GetComponentInChildren<Text>();
            if (old == null) return;
            old.gameObject.SetActive(false);
            if (Application.isPlaying) Object.Destroy(old.gameObject); else Object.DestroyImmediate(old.gameObject);
        }

        private static GameObject Box(Transform parent, string name, Color color, float x, float y, float width, float height)
        {
            var go = new GameObject(name, typeof(Image));
            go.transform.SetParent(parent, false);
            Place((RectTransform)go.transform, x, y, width, height);
            var image = go.GetComponent<Image>(); image.color = color; image.raycastTarget = false;
            BattleFrameStyle.Soften(image, 9);
            return go;
        }

        private static void Artwork(Transform parent, Texture2D texture, Vector2 focus, float x, float y, float width, float height, string fallback)
        {
            if (texture == null)
            {
                var box = Box(parent, "Unillustrated Art", new Color(.11f, .09f, .10f), x, y, width, height);
                Label((RectTransform)box.transform, "Art Placeholder", fallback, 4, 0, width - 8, height, 16, OccultTheme.Muted);
                return;
            }
            var go = new GameObject("Card Artwork", typeof(RawImage));
            go.transform.SetParent(parent, false);
            Place((RectTransform)go.transform, x, y, width, height);
            var image = go.GetComponent<RawImage>(); image.texture = texture; image.raycastTarget = false;
            BattleFrameStyle.Soften(image, 10);
            float ratio = width / height / ((float)texture.width / texture.height);
            float u = ratio < 1 ? ratio : 1;
            float v = ratio > 1 ? 1 / ratio : 1;
            image.uvRect = new Rect(Mathf.Clamp(focus.x - u / 2, 0, 1 - u), Mathf.Clamp(focus.y - v / 2, 0, 1 - v), u, v);
        }

        private static Text Label(Transform parent, string name, string value, float x, float y, float width, float height, int size, Color color)
        {
            var go = new GameObject(name, typeof(Text));
            go.transform.SetParent(parent, false);
            Place((RectTransform)go.transform, x, y, width, height);
            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = size;
            text.color = color; text.text = value; text.raycastTarget = false;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y); rect.sizeDelta = new Vector2(width, height);
        }
    }
}

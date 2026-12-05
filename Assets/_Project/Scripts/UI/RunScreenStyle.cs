using System;
using CardGamePrototype.Cards;
using CardGamePrototype.Dungeon;
using CardGamePrototype.Rewards;
using UnityEngine;
using UnityEngine.UI;

namespace CardGamePrototype.UI
{
    /// <summary>Shared presentation for the journey, event, shop and reward screens. No run mutations.</summary>
    public static class RunScreenStyle
    {
        public static void Background(Transform parent, string resource = "DungeonBackdrop")
        {
            var go = new GameObject("Chapel Painting", typeof(RawImage));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>("Presentation/" + resource);
            image.raycastTarget = false;
            go.AddComponent<MenuBackdrop>();
            var shade = RuntimeUIFactory.CreatePanel("Reading Shade", parent, new Color(.025f, .022f, .03f, .64f));
            shade.GetComponent<Image>().raycastTarget = false;
            OccultTheme.Frame((RectTransform)shade.transform, new Color(.5f, .36f, .21f, .6f), 24);
        }

        public static RectTransform Panel(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var go = RuntimeUIFactory.CreatePanel(name, parent, new Color(.045f, .035f, .04f, .94f));
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = anchor; rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = position; rect.sizeDelta = size;
            go.GetComponent<Image>().raycastTarget = false;
            OccultTheme.Frame(rect, OccultTheme.Gold);
            return rect;
        }

        public static Text Label(string name, string text, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, int font,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            Text label = RuntimeUIFactory.CreateLabel(name, text, parent, anchor, position, size, font, alignment);
            label.color = OccultTheme.Paper;
            label.rectTransform.pivot = new Vector2(.5f, .5f);
            return label;
        }

        public static Button Button(string name, string text, Transform parent, Vector2 anchor, Vector2 position, Vector2 size,
            UnityEngine.Events.UnityAction action, bool primary = false, int font = 24)
        {
            Button button = RuntimeUIFactory.CreateButton(name, text, parent, anchor, position, size, action, OccultTheme.Ink, font);
            OccultTheme.MenuButton(button, primary);
            // Disabled choices must retain readable requirements and failure reasons.
            var colors = button.colors; colors.disabledColor = new Color(.09f, .07f, .07f, 1); button.colors = colors;
            return button;
        }

        public static void Art(Transform parent, Texture texture, Vector2 position, Vector2 size)
        {
            var go = new GameObject("Illustration", typeof(RawImage)); go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = position; rect.sizeDelta = size;
            var image = go.GetComponent<RawImage>(); image.texture = texture; image.raycastTarget = false;
            if (texture != null)
            {
                float ratio = (float)texture.width / texture.height, view = size.x / size.y;
                image.uvRect = ratio > view ? new Rect((1 - view / ratio) / 2, 0, view / ratio, 1)
                    : new Rect(0, (1 - ratio / view) / 2, 1, ratio / view);
            }
            OccultTheme.Frame(rect, OccultTheme.Gold);
        }

        public static Texture EventArt(DungeonEventDefinition definition)
        {
            if (definition.Id == "MoonWell") return Resources.Load<Texture2D>("Presentation/MoonWell");
            if (definition.Id == "RootWhispers") return Resources.Load<CreatureDefinition>("Prototype/Creatures/RootPilgrim").Artwork;
            return Resources.Load<CardDefinition>("Prototype/Cards/Preparation").Artwork;
        }

        public static void PactFace(Button button, PactDefinition pact)
        {
            foreach (Text old in button.GetComponentsInChildren<Text>()) old.gameObject.SetActive(false);
            OccultTheme.Frame((RectTransform)button.transform, RarityPresentation.GetAccentColor(pact.Rarity), 4);
            float height = ((RectTransform)button.transform).sizeDelta.y;
            Label("Pact Type", "ПАКТ • " + RarityPresentation.GetName(pact.Rarity), button.transform,
                new Vector2(.5f, .94f), Vector2.zero, new Vector2(290, 30), 20).color = RarityPresentation.GetAccentColor(pact.Rarity);
            float artSize = Mathf.Min(240, height * .49f);
            if (pact.Artwork != null) Art(button.transform, pact.Artwork, new Vector2(0, height * .14f), new Vector2(artSize, artSize));
            else Label("Pact Seal", "◇\n✦\n◇", button.transform, new Vector2(.5f, .68f), Vector2.zero, new Vector2(160, 95), 31).color = OccultTheme.Gold;
            Label("Pact Name", pact.DisplayName, button.transform, new Vector2(.5f, .33f), Vector2.zero, new Vector2(290, 50), 23);
            Label("Pact Description", pact.Description, button.transform, new Vector2(.5f, .14f), Vector2.zero, new Vector2(280, height * .27f), 18);
        }

        public static Button ShopTile(Transform parent, ShopOffer offer, int index, bool available, string reason, UnityEngine.Events.UnityAction buy)
        {
            var button = Button("Shop Offer " + index, "", parent, new Vector2(.5f, index < 3 ? .625f : .37f),
                new Vector2((index % 3 - 1) * 490, 0), new Vector2(460, 254), buy);
            button.interactable = available;
            Color accent = offer.Type == ShopProductType.Card ? RarityPresentation.GetAccentColor(offer.Card.Rarity)
                : offer.Type == ShopProductType.Pact ? RarityPresentation.GetAccentColor(offer.Pact.Rarity) : new Color(.4f, .75f, .6f);
            OccultTheme.Frame((RectTransform)button.transform, accent, 4);
            string type = offer.Type == ShopProductType.Card ? "КАРТА • " + RarityPresentation.GetName(offer.Card.Rarity)
                : offer.Type == ShopProductType.Pact ? "ПАКТ • " + RarityPresentation.GetName(offer.Pact.Rarity) : "ЗЦІЛЕННЯ";
            Label("Product Name", offer.DisplayName, button.transform, new Vector2(.5f, .89f), Vector2.zero, new Vector2(430, 45), 24);
            Label("Product Type", type, button.transform, new Vector2(.5f, .74f), Vector2.zero, new Vector2(430, 30), 18).color = accent;
            string description = offer.Type == ShopProductType.Card ? offer.Card.Description + "\nРозіграш: " + offer.Card.Cost +
                (offer.Card.CostResource == CardCostResource.Mana ? " мани" : " здоров’я") + (offer.Card.Exhausts ? " • Виснаження" : "")
                : offer.Type == ShopProductType.Pact ? offer.Pact.Description : "Відновлює до " + offer.HealAmount + " здоров’я.\nНе перевищує максимум.";
            if (offer.Type == ShopProductType.Card || offer.Type == ShopProductType.Pact && offer.Pact.Artwork != null)
            {
                Art(button.transform, offer.Type == ShopProductType.Card ? offer.Card.Artwork : offer.Pact.Artwork, new Vector2(-148, -4), new Vector2(116, 106));
                if (offer.Type == ShopProductType.Card) button.gameObject.AddComponent<CardInspection>().Bind(offer.Card);
            }
            else Label("Product Seal", offer.Type == ShopProductType.Pact ? "◇" : "+", button.transform,
                new Vector2(.18f, .48f), Vector2.zero, new Vector2(90, 90), 70).color = accent;
            Label("Product Details", description, button.transform, new Vector2(.65f, .48f), Vector2.zero, new Vector2(270, 115), 20);
            Label("Product Price", offer.IsSoldOut ? "ПРОДАНО" : offer.Price + " ЗОЛОТА", button.transform,
                new Vector2(.5f, .18f), Vector2.zero, new Vector2(430, 30), 24).color = OccultTheme.Gold;
            Label("Product Availability", available ? "НАТИСНІТЬ, ЩОБ ПРИДБАТИ" : reason, button.transform,
                new Vector2(.5f, .065f), Vector2.zero, new Vector2(430, 28), 18).color = available ? OccultTheme.Muted : new Color(.95f, .6f, .5f);
            return button;
        }

        public static void Route(Transform parent, DungeonProgress dungeon, int floor)
        {
            var panel = Panel("Room Route", parent, new Vector2(.5f, .45f), Vector2.zero, new Vector2(1440, 260));
            Label("Route Legend", "ШЛЯХ КРІЗЬ ПІДЗЕМЕЛЛЯ   •   Поточна кімната — золота рамка   •   Пройдено — ✓", panel,
                new Vector2(.5f, .9f), Vector2.zero, new Vector2(1390, 36), 21);
            int start = (floor - 1) * DungeonProgress.RoomsPerFloor;
            for (int i = 0; i < DungeonProgress.RoomsPerFloor; i++)
            {
                int index = start + i; DungeonRoom room = dungeon.Rooms[index];
                bool passed = index < dungeon.CompletedRoomCount, current = room == dungeon.CurrentRoom;
                var node = Panel("Room " + (i + 1), panel, new Vector2(.5f, i < 5 ? .61f : .22f),
                    new Vector2((i % 5 - 2) * 278, 0), new Vector2(252, 82));
                if (current) node.GetComponent<Image>().color = OccultTheme.Burgundy;
                OccultTheme.Frame(node, current ? OccultTheme.Gold : passed ? new Color(.32f, .6f, .48f) : OccultTheme.Muted, 4);
                string type = room.Type == DungeonRoomType.Battle ? "БІЙ" : room.Type == DungeonRoomType.Event ? "ПОДІЯ"
                    : room.Type == DungeonRoomType.Shop ? "МАГАЗИН" : "БОС";
                Label("Room State", (passed ? "✓ " : current ? "► " : "") + room.RoomNumber + " • " + type +
                    (current ? "\nПОТОЧНА" : passed ? "\nПРОЙДЕНО" : ""), node, new Vector2(.5f, .5f), Vector2.zero, new Vector2(238, 70), 23);
            }
        }
    }
}

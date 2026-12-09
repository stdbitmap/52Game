using System.Collections.Generic;
using System.Linq;
using Game.Contracts;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UnityUI
{
    internal static class CardFrame
    {
        private const float FrameArtworkWidth = 598f;
        private const float FrameArtworkHeight = 844f;
        private const float CompactFramePixels = 102f;
        private const float HandFramePixels = 138f;
        private const float LargeFramePixels = 176f;
        internal const float ArtworkAspectRatio = FrameArtworkWidth / FrameArtworkHeight;
        private static readonly Font TitleFont = Resources.Load<Font>("CardTitleSans-ExtraBold");
        private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Sprite> Artworks = new Dictionary<string, Sprite>();
        private static Texture2D _defaultArtwork;

        internal static bool AddTo(VisualElement card, string scenarioId)
        {
            var texture = LoadSkin(scenarioId);
            if (!texture)
                return false;

            var backing = new VisualElement { pickingMode = PickingMode.Ignore };
            backing.AddToClassList("scenario-card-backing");
            backing.style.position = Position.Absolute;
            var inset = Length.Percent(7f);
            backing.style.left = backing.style.top = backing.style.right = backing.style.bottom = inset;

            var frame = SkinImage("card-scenario-frame", texture);
            frame.style.position = Position.Absolute;
            card.AddToClassList("has-scenario-frame");
            card.Insert(0, frame);
            card.Insert(0, backing);
            return true;
        }

        internal static VisualElement CreateIllustration(VisualElement card, CardDefinition definition,
            string titleClass, string artworkName, out Label title)
        {
            string style = definition.HasKeyword(CardKeyword.Curse) ? "curse"
                : definition.Rarity == CardRarity.Rare ? "rare" : "common";
            var window = new VisualElement { name = "card-illustration", pickingMode = PickingMode.Ignore };
            window.AddToClassList("card-illustration");

            var opening = new VisualElement { name = "card-illustration-opening", pickingMode = PickingMode.Ignore };
            opening.AddToClassList("card-illustration-opening");
            window.Add(opening);

            var image = new Image { name = artworkName, scaleMode = ScaleMode.ScaleAndCrop, pickingMode = PickingMode.Ignore };
            image.AddToClassList("card-illustration-image");
            Sprite artwork = null;
            string address = definition.ArtworkAddress;
            if (address.Length > 0 && !Artworks.TryGetValue(address, out artwork))
            {
                artwork = Resources.Load<Sprite>(address) ?? ChapterIllustration.LoadCard(address);
                Artworks.Add(address, artwork);
            }
            if (artwork)
                image.sprite = artwork;
            else
            {
                if (!_defaultArtwork)
                    _defaultArtwork = Resources.Load<Texture2D>("CardArt/Default");
                image.image = _defaultArtwork;
            }
            opening.Add(image);

            var frame = card.Q<Image>("card-scenario-frame");
            var frameMaster = frame?.image;
            var borderMaster = LoadSkin($"border_{style}");
            var bannerMaster = LoadSkin($"banner_{style}");
            var border = SkinImage("card-portrait-border", borderMaster);
            var banner = SkinImage("card-banner", bannerMaster);
            window.Add(border);
            window.Add(banner);

            var plaque = new Label(definition.Name) { pickingMode = PickingMode.Ignore };
            plaque.AddToClassList("card-illustration-title");
            plaque.AddToClassList(titleClass);
            if (TitleFont)
                plaque.style.unityFontDefinition = new StyleFontDefinition(FontDefinition.FromFont(TitleFont));
            window.Add(plaque);
            title = plaque;

            var lastCardSize = Vector2.zero;
            var lastWindowOrigin = Vector2.zero;
            float frameWidth = 0f;
            string selectedTier = null;
            card.RegisterCallback<GeometryChangedEvent>(_ => LayoutLayers());
            window.RegisterCallback<GeometryChangedEvent>(_ => LayoutLayers());
            // 同一布局尺寸下，显示器 DPI 或面板缩放仍可能改变纹理的实际输出像素。
            card.schedule.Execute(RefreshTextures).Every(200);
            return window;

            void LayoutLayers()
            {
                var windowRect = window.layout;
                var size = card.layout.size;
                if (!(windowRect.width > 0f && size.x > 0f && size.y > 0f)
                    || (size == lastCardSize && windowRect.position == lastWindowOrigin))
                    return;
                lastCardSize = size;
                lastWindowOrigin = windowRect.position;

                float scale = Mathf.Min(size.x / FrameArtworkWidth, size.y / FrameArtworkHeight);
                frameWidth = FrameArtworkWidth * scale;
                float frameHeight = FrameArtworkHeight * scale;
                float left = (size.x - frameWidth) / 2f;
                float top = (size.y - frameHeight) / 2f;
                if (frame != null)
                    Place(frame, left, top, frameWidth, frameHeight);

                // 三层复用母版的绘制矩形，预缩贴图尺寸取整时也不会改变开口和横幅的位置。
                float frameLeft = left - windowRect.x;
                float frameTop = top - windowRect.y;
                float borderWidth = 551f * scale;
                float borderHeight = 420f * scale;
                float borderLeft = frameLeft + (frameWidth - borderWidth) / 2f;
                float borderTop = frameTop + 88f * scale;
                float bannerWidth = 622f * scale;
                float bannerHeight = bannerWidth * (170f / 655f);
                float bannerLeft = frameLeft + (frameWidth - bannerWidth) / 2f;
                float bannerTop = frameTop - 6f * scale;
                float artTop = frameTop + 77f * scale;
                window.style.height = borderTop + borderHeight * 0.93f;

                Place(opening, borderLeft + borderWidth * 0.06f, artTop,
                    borderWidth * 0.88f, borderTop + borderHeight * 0.86f - artTop);
                Place(border, borderLeft, borderTop, borderWidth, borderHeight);
                Place(banner, bannerLeft, bannerTop, bannerWidth, bannerHeight);
                Place(plaque, bannerLeft + bannerWidth * 0.14f, bannerTop + bannerHeight * 0.04f,
                    bannerWidth * 0.72f, bannerHeight * 0.63f);
                RefreshTextures();
            }

            void RefreshTextures()
            {
                if (card.panel == null || !(frameWidth > 0f))
                    return;
                float pixels = frameWidth * card.scaledPixelsPerPoint;
                string tier = pixels > LargeFramePixels ? null
                    : pixels <= (CompactFramePixels + HandFramePixels) / 2f ? "Compact" : "Hand";
                if (tier == selectedTier)
                    return;

                selectedTier = tier;
                UseTexture(frame, frameMaster, tier);
                UseTexture(border, borderMaster, tier);
                UseTexture(banner, bannerMaster, tier);
            }
        }

        private static void UseTexture(Image image, Texture master, string tier)
        {
            if (image != null && master)
                image.image = tier == null ? master : LoadSkin($"{tier}/{master.name}") ?? master;
        }

        private static Texture2D LoadSkin(string name)
        {
            if (!Textures.TryGetValue(name, out var texture))
            {
                texture = Resources.Load<Texture2D>($"CardFrames/{name}");
                Textures.Add(name, texture);
            }
            return texture;
        }

        private static Image SkinImage(string name, Texture2D texture) => new Image
        {
            name = name,
            image = texture,
            scaleMode = ScaleMode.StretchToFill,
            pickingMode = PickingMode.Ignore
        };

        private static void Place(VisualElement element, float left, float top, float width, float height)
        {
            element.style.position = Position.Absolute;
            element.style.left = left;
            element.style.top = top;
            element.style.width = width;
            element.style.height = height;
        }

        internal static VisualElement CreateBrowseTile(CardDefinition card, ScenarioTerms scenario,
            string name = null, string caption = null, bool includeFlavorText = false)
        {
            var tile = new VisualElement { name = name };
            tile.AddToClassList("card-browse-tile");
            var face = new VisualElement { pickingMode = PickingMode.Ignore };
            face.AddToClassList("card-browse-face");
            CardFrame.AddTo(face, scenario.Id);
            face.Add(CreateIllustration(face, card, "card-browse-title", "browse-card-artwork", out var title));
            tile.Add(face);

            var body = new VisualElement { pickingMode = PickingMode.Ignore };
            body.AddToClassList("card-copy");
            body.AddToClassList("card-browse-body");
            var keywords = BattleScreenText.Keywords(card);
            bool rare = card.Rarity == CardRarity.Rare;
            string rarity = rare ? "稀有" : "普通";
            string tags = card.HasKeyword(CardKeyword.Curse) ? "诅咒 · 无法打出"
                : string.IsNullOrEmpty(keywords) ? rarity : $"{rarity} · {keywords}";
            var tag = new Label(tags) { pickingMode = PickingMode.Ignore };
            tag.AddToClassList("card-browse-tags");
            tag.EnableInClassList("is-rare", rare);
            body.Add(tag);

            var description = CreateDescription(card, scenario.BenefitName, "card-browse-effect");
            if (includeFlavorText && card.DescriptionAddress.Length > 0)
            {
                var flavor = Resources.Load<TextAsset>(card.DescriptionAddress);
                if (flavor && !string.IsNullOrWhiteSpace(flavor.text))
                    description.text = (description.text + "\n" + flavor.text.Trim()).Trim();
            }
            body.Add(description);
            face.Add(body);
            ScaleTypography(face, title, tag, description, 0.084f);
            tile.tooltip = BattleScreenText.Keywords(card, detailed: true);

            if (!string.IsNullOrEmpty(caption))
            {
                var footer = new Label(caption) { pickingMode = PickingMode.Ignore };
                footer.AddToClassList("card-browse-caption");
                tile.Add(footer);
            }
            return tile;
        }

        internal static Label CreateDescription(CardDefinition definition, string benefitName, string className)
        {
            var description = new Label(string.Join("\n",
                definition.Effects.Select(effect => BattleScreenText.Effect(effect, benefitName))))
            {
                name = "card-description",
                enableRichText = false,
                pickingMode = PickingMode.Ignore
            };
            description.AddToClassList("card-description");
            description.AddToClassList(className);
            return description;
        }

        internal static void ScaleTypography(VisualElement card, Label title, Label keywords, Label description,
            float descriptionSizePerWidth)
        {
            card.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                float width = evt.newRect.width;
                if (!(width > 0f) || Mathf.Approximately(width, evt.oldRect.width))
                    return;

                float size = Mathf.Max(2f, width * descriptionSizePerWidth);
                title.style.unityTextAutoSize = new TextAutoSize(TextAutoSizeMode.BestFit, 1f, size);
                if (keywords != null)
                    keywords.style.fontSize = size * 0.87f;
                description.style.unityTextAutoSize = new TextAutoSize(TextAutoSizeMode.BestFit, 1f, size);
            });
        }
    }
}

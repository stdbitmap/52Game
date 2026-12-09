using System;
using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.UnityUI
{
    internal static class ChapterIllustration
    {
        private static readonly string[] CultureCards =
        {
            "workbench", "knife", "ledger", "photo", "basket", "weave", "materials", "shipment", "backlog"
        };

        private static readonly string[] EconomyCards =
        {
            "work_order", "ledger", "gauge", "handover", "samples", "press", "shipment", "inventory", "backlog"
        };

        private static readonly Dictionary<(string Scenario, int Tile), Sprite> Endings =
            new Dictionary<(string Scenario, int Tile), Sprite>();

        internal static Sprite LoadCard(string address)
        {
            int separator = address.LastIndexOf('/');
            if (separator < 0)
                return null;

            string sheet = address.Substring(0, separator);
            var subjects = sheet switch
            {
                "CardArt/culture" => CultureCards,
                "CardArt/economy" => EconomyCards,
                _ => null
            };
            if (subjects == null)
                return null;

            int tile = Array.IndexOf(subjects, address.Substring(separator + 1));
            return tile < 0 ? null : LoadTile(sheet, tile, 3, address);
        }

        internal static Sprite LoadEnding(string scenario, RunEndingGrade grade, bool lost)
        {
            if (scenario is not ("culture" or "economy"))
                return null;

            int tile = lost ? 3 : grade switch
            {
                RunEndingGrade.S => 0,
                RunEndingGrade.A => 1,
                RunEndingGrade.B => 2,
                _ => -1
            };
            if (tile < 0)
                return null;

            var key = (scenario, tile);
            if (!Endings.TryGetValue(key, out var sprite))
            {
                sprite = LoadTile($"EndingArt/{scenario}", tile, 2, $"{scenario}-ending-{tile}");
                Endings.Add(key, sprite);
            }
            return sprite;
        }

        private static Sprite LoadTile(string sheet, int index, int columns, string name)
        {
            var texture = Resources.Load<Texture2D>(sheet);
            if (!texture)
                return null;

            // 瓦片序号按从左到右、从上到下排列。略微内缩，防止滤波采样到相邻画面。
            int column = index % columns;
            int row = index / columns;
            int left = texture.width * column / columns;
            int right = texture.width * (column + 1) / columns;
            int top = texture.height - texture.height * row / columns;
            int bottom = texture.height - texture.height * (row + 1) / columns;
            int inset = Mathf.Max(2, Mathf.Min(right - left, top - bottom) / 50);
            var area = new Rect(left + inset, bottom + inset, right - left - 2 * inset, top - bottom - 2 * inset);
            var sprite = Sprite.Create(texture, area, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }
    }
}

using Game.Core;
using UnityEngine;

namespace Game.UnityUI
{
    internal static class BattleArt
    {
        internal static Sprite CreateTechnologyBackdrop(int floor)
        {
            string scene = floor == RunMap.PhasedFloorCount ? "boss" : RunMap.StageForFloor(floor) switch
            {
                RouteStage.Middle => "middle",
                RouteStage.Late => "late",
                _ => "early"
            };
            var texture = Resources.Load<Texture2D>($"BattleArt/Technology/{scene}");
            if (!texture)
                return null;

            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = $"technology-battle-{scene}";
            return sprite;
        }

        internal static Sprite CreateBackdrop(string scenario, int floor, int floorCount, bool useNarrativeArt = false)
        {
            var atlas = useNarrativeArt ? Resources.Load<Texture2D>($"BattleArt/{scenario}-painted") : null;
            if (useNarrativeArt && !atlas)
                atlas = Resources.Load<Texture2D>($"BattleArt/{scenario}-story");
            if (!atlas)
                atlas = Resources.Load<Texture2D>($"BattleArt/{scenario}");
            if (!atlas)
                return null;

            int stage = Mathf.Clamp((floor - 1) * 3 / Mathf.Max(1, floorCount), 0, 2);
            int top = atlas.height - stage * atlas.height / 3;
            int bottom = atlas.height - (stage + 1) * atlas.height / 3;
            const int seamMargin = 6;
            // 图谱从上到下依次为前、中、后期。纹理坐标从下到上，裁掉接缝附近的像素。
            var area = new Rect(0f, bottom + seamMargin, atlas.width, top - bottom - 2 * seamMargin);
            var sprite = Sprite.Create(atlas, area, new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
            sprite.name = $"{scenario}-stage-{stage + 1}";
            return sprite;
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UnityUI
{
    /// <summary>场景交接时共用同一块幕布，加载完成前保持遮盖。</summary>
    internal static class UiCurtain
    {
        private const long StartDelay = 32;
        private const long CoverDuration = 180;
        private const long RevealDuration = 224;

        internal static void Reveal(VisualElement root)
        {
            var curtain = Add(root, covered: true);
            curtain.AddToClassList("is-revealing");
            curtain.schedule.Execute(() =>
            {
                curtain.RemoveFromClassList("is-covered");
                curtain.schedule.Execute(curtain.RemoveFromHierarchy).StartingIn(RevealDuration);
            }).StartingIn(StartDelay);
        }

        internal static void Cover(VisualElement root, Action ready, bool alreadyCovered = false)
        {
            var curtain = Add(root, alreadyCovered);
            if (alreadyCovered)
            {
                ready();
                return;
            }

            curtain.schedule.Execute(() =>
            {
                curtain.AddToClassList("is-covered");
                curtain.schedule.Execute(ready).StartingIn(CoverDuration);
            }).StartingIn(StartDelay);
        }

        private static VisualElement Add(VisualElement root, bool covered)
        {
            var curtain = new VisualElement { name = "scene-curtain", pickingMode = PickingMode.Position };
            curtain.styleSheets.Add(Resources.Load<StyleSheet>("UiCurtain"));
            curtain.AddToClassList("scene-curtain");
            curtain.EnableInClassList("is-covered", covered);
            var edge = new VisualElement { pickingMode = PickingMode.Ignore };
            edge.AddToClassList("scene-curtain-edge");
            curtain.Add(edge);
            root.Add(curtain);
            return curtain;
        }
    }
}

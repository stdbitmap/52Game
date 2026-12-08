using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UnityUI
{
    internal static class UiArt
    {
        internal static void AddFrame(VisualElement host, float inset = 5f, bool bright = false)
        {
            var frame = new VisualElement { name = "ornamental-frame", pickingMode = PickingMode.Ignore };
            frame.style.position = Position.Absolute;
            frame.style.left = inset;
            frame.style.right = inset;
            frame.style.top = inset;
            frame.style.bottom = inset;
            frame.generateVisualContent += context => DrawFrame(context, bright);
            host.Add(frame);
        }

        internal static VisualElement MenuEmblem()
        {
            var emblem = new VisualElement { name = "run-front-emblem", pickingMode = PickingMode.Ignore };
            emblem.AddToClassList("run-front-emblem");
            emblem.generateVisualContent += DrawEmblem;
            return emblem;
        }

        private static void DrawFrame(MeshGenerationContext context, bool bright)
        {
            Rect bounds = context.visualElement.contentRect;
            if (bounds.width < 34f || bounds.height < 25f)
                return;

            var painter = context.painter2D;
            var center = bounds.center;
            var half = bounds.size * 0.5f - Vector2.one;
            const float bevel = 7f;
            painter.lineWidth = 1f;
            painter.strokeColor = new Color32(185, 173, 123, bright ? (byte)107 : (byte)53);
            TracePanel(painter, center, half, bevel, 0f);
            painter.Stroke();

            painter.strokeColor = new Color32(218, 190, 127, bright ? (byte)206 : (byte)137);
            painter.lineWidth = 1.5f;
            float reach = Mathf.Min(22f, half.x * 0.38f, half.y * 0.58f);
            for (int corner = 0; corner < 4; corner++)
            {
                float x = corner % 2 == 0 ? 1f : -1f;
                float y = corner < 2 ? 1f : -1f;
                var origin = center + Vector2.Scale(half, new Vector2(-x, -y));
                painter.BeginPath();
                painter.MoveTo(origin + new Vector2((bevel + reach) * x, 0f));
                painter.LineTo(origin + new Vector2(bevel * x, 0f));
                painter.LineTo(origin + new Vector2(0f, bevel * y));
                painter.LineTo(origin + new Vector2(0f, (bevel + reach) * y));
                painter.Stroke();
            }
        }

        private static void DrawEmblem(MeshGenerationContext context)
        {
            Rect bounds = context.visualElement.contentRect;
            float radius = Mathf.Min(bounds.width, bounds.height) * 0.45f;
            if (radius < 50f)
                return;

            var painter = context.painter2D;
            var center = bounds.center;
            painter.lineWidth = 1f;
            painter.strokeColor = new Color32(210, 189, 129, 70);
            Ring(painter, center, radius, 64);
            painter.strokeColor = new Color32(157, 167, 123, 49);
            Ring(painter, center, radius * 0.85f, 64);

            painter.BeginPath();
            for (int tick = 0; tick < 48; tick++)
            {
                float angle = Mathf.PI * 2f * tick / 48f;
                var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                painter.MoveTo(center + direction * radius * (tick % 6 == 0 ? 0.89f : 0.94f));
                painter.LineTo(center + direction * radius * 0.98f);
            }
            painter.Stroke();

            var cardHalf = new Vector2(radius * 0.33f, radius * 0.52f);
            DrawEmblemCard(painter, center + new Vector2(-radius * 0.26f, radius * 0.04f), cardHalf, -0.29f, false);
            DrawEmblemCard(painter, center + new Vector2(radius * 0.26f, radius * 0.04f), cardHalf, 0.29f, false);
            DrawEmblemCard(painter, center - new Vector2(0f, radius * 0.1f), cardHalf, 0f, true);
        }

        private static void DrawEmblemCard(Painter2D painter, Vector2 center, Vector2 half, float angle, bool front)
        {
            painter.fillColor = front ? new Color32(34, 55, 54, 255) : new Color32(24, 42, 44, 255);
            painter.strokeColor = new Color32(201, 178, 117, front ? (byte)169 : (byte)96);
            painter.lineWidth = front ? 2f : 1f;
            TracePanel(painter, center, half, 8f, angle);
            painter.Fill();
            painter.Stroke();
            TracePanel(painter, center, half * 0.86f, 6f, angle);
            painter.Stroke();
            if (!front)
                return;

            float point = half.x * 0.39f;
            painter.lineWidth = 1.5f;
            painter.BeginPath();
            painter.MoveTo(center + new Vector2(0f, -point * 1.35f));
            painter.LineTo(center + new Vector2(point, 0f));
            painter.LineTo(center + new Vector2(0f, point * 1.35f));
            painter.LineTo(center + new Vector2(-point, 0f));
            painter.ClosePath();
            painter.Stroke();
            Ring(painter, center, point * 1.7f, 48);
        }

        private static void TracePanel(Painter2D painter, Vector2 center, Vector2 half, float bevel, float angle)
        {
            float c = Mathf.Cos(angle);
            float s = Mathf.Sin(angle);
            Vector2 Point(float x, float y) => center + new Vector2(x * c - y * s, x * s + y * c);
            painter.BeginPath();
            painter.MoveTo(Point(-half.x + bevel, -half.y));
            painter.LineTo(Point(half.x - bevel, -half.y));
            painter.LineTo(Point(half.x, -half.y + bevel));
            painter.LineTo(Point(half.x, half.y - bevel));
            painter.LineTo(Point(half.x - bevel, half.y));
            painter.LineTo(Point(-half.x + bevel, half.y));
            painter.LineTo(Point(-half.x, half.y - bevel));
            painter.LineTo(Point(-half.x, -half.y + bevel));
            painter.ClosePath();
        }

        private static void Ring(Painter2D painter, Vector2 center, float radius, int segments)
        {
            painter.BeginPath();
            painter.MoveTo(center + Vector2.right * radius);
            for (int index = 1; index < segments; index++)
            {
                float angle = Mathf.PI * 2f * index / segments;
                painter.LineTo(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }
            painter.ClosePath();
            painter.Stroke();
        }
    }
}

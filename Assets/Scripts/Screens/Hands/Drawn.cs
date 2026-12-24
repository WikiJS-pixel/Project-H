using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Screens
{
    /// <summary>A shape drawn by code, for the grey stage. Real pictures will replace every one of them.</summary>
    public class Drawn : VisualElement
    {
        private readonly Action<Painter2D, Vector2> _draw;

        /// <param name="draw">Gets the brush and the size of the element.</param>
        public Drawn(Action<Painter2D, Vector2> draw)
        {
            _draw = draw;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += context => _draw(context.painter2D, contentRect.size);
        }

        /// <summary>One of the four suits, as large as the element.</summary>
        public static Drawn Of(Suit suit) => new Drawn((p, size) =>
        {
            Vector2 At(float x, float y) => new Vector2(x * size.x, y * size.y);
            p.fillColor = suit == Suit.Hearts || suit == Suit.Diamonds ? new Color(0.62f, 0.16f, 0.13f) : new Color(0.16f, 0.14f, 0.12f);
            p.BeginPath();
            switch (suit)
            {
                case Suit.Hearts:
                    p.MoveTo(At(0.5f, 1));
                    p.BezierCurveTo(At(0.1f, 0.65f), At(0, 0.5f), At(0, 0.3f));
                    p.BezierCurveTo(At(0, 0), At(0.4f, -0.05f), At(0.5f, 0.25f));
                    p.BezierCurveTo(At(0.6f, -0.05f), At(1, 0), At(1, 0.3f));
                    p.BezierCurveTo(At(1, 0.5f), At(0.9f, 0.65f), At(0.5f, 1));
                    break;
                case Suit.Diamonds:
                    p.MoveTo(At(0.5f, 0));
                    p.LineTo(At(0.9f, 0.5f));
                    p.LineTo(At(0.5f, 1));
                    p.LineTo(At(0.1f, 0.5f));
                    break;
                case Suit.Spades:
                    p.MoveTo(At(0.5f, 0));
                    p.BezierCurveTo(At(0.9f, 0.3f), At(1, 0.45f), At(1, 0.6f));
                    p.BezierCurveTo(At(1, 0.85f), At(0.65f, 0.88f), At(0.54f, 0.68f));
                    p.LineTo(At(0.66f, 1));
                    p.LineTo(At(0.34f, 1));
                    p.LineTo(At(0.46f, 0.68f));
                    p.BezierCurveTo(At(0.35f, 0.88f), At(0, 0.85f), At(0, 0.6f));
                    p.BezierCurveTo(At(0, 0.45f), At(0.1f, 0.3f), At(0.5f, 0));
                    break;
                default:
                    foreach (var leaf in new[] { At(0.5f, 0.25f), At(0.25f, 0.6f), At(0.75f, 0.6f) })
                    {
                        p.Arc(leaf, size.x * 0.24f, 0, 360);
                        p.ClosePath();
                        p.Fill();
                        p.BeginPath();
                    }
                    p.MoveTo(At(0.46f, 0.4f));
                    p.LineTo(At(0.54f, 0.4f));
                    p.LineTo(At(0.66f, 1));
                    p.LineTo(At(0.34f, 1));
                    break;
            }
            p.ClosePath();
            p.Fill();
        });

        /// <summary>The teeth under the blade of a saw.</summary>
        public static Drawn Teeth(int count) => new Drawn((p, size) =>
        {
            p.fillColor = new Color(0.62f, 0.62f, 0.60f);
            p.BeginPath();
            p.MoveTo(Vector2.zero);
            for (var i = 0; i < count; i++)
            {
                p.LineTo(new Vector2((i + 0.5f) * size.x / count, size.y));
                p.LineTo(new Vector2((i + 1f) * size.x / count, 0));
            }
            p.ClosePath();
            p.Fill();
        });
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using Game.App;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Screens
{
    /// <summary>The marks over the spots: who or what is there, and a small watch if it takes the rest of the time.</summary>
    public sealed class PromptLayer
    {
        private sealed class Mark
        {
            public VisualElement Root, Bar, Hold, Twice;
            public Label Name;
            public SpotUse Use;
            public Vector2 Point;
        }

        private readonly VisualElement _layer;
        private readonly VisualTreeAsset _layout;
        private readonly GameText _text;
        private List<Mark> _marks = new List<Mark>();

        public PromptLayer(VisualElement layer, VisualTreeAsset layout, GameText text)
        {
            _layer = layer;
            _layout = layout;
            _text = text;
            _text.Changed += Name;
        }

        public void Show(IReadOnlyList<(SpotUse Use, Vector2 Point)> spots)
        {
            foreach (var old in _marks) old.Root.RemoveFromHierarchy();
            _marks = spots.Select(s => Make(s.Use, s.Point)).ToList();
            Name();
        }

        private Mark Make(SpotUse use, Vector2 point)
        {
            var root = _layout.Instantiate().Q<VisualElement>("prompt");
            Localizer.Bind(root, _text);
            foreach (var part in new[] { "watch", "main" }) root.Q<VisualElement>(part).style.display = use.Main ? DisplayStyle.Flex : DisplayStyle.None;
            _layer.Add(root);
            return new Mark { Root = root, Bar = root.Q<VisualElement>("bar"), Hold = root.Q<VisualElement>("hold"), Twice = root.Q<VisualElement>("twice"), Name = root.Q<Label>("name"), Use = use, Point = point };
        }

        private void Name()
        {
            foreach (var m in _marks) m.Name.text = string.Join(", ", m.Use.Names.Select(_text.Get));
        }

        /// <summary>Call once a frame, after the camera has moved.</summary>
        public void Place(Camera camera, Func<int, bool> isOpen, Func<int, float> progress, bool pressTwice)
        {
            for (var i = 0; i < _marks.Count; i++)
            {
                var m = _marks[i];
                m.Root.EnableInClassList("open", isOpen(i));
                m.Bar.style.width = Length.Percent(progress(i) * 100);
                m.Hold.style.display = pressTwice ? DisplayStyle.None : DisplayStyle.Flex;
                m.Twice.style.display = pressTwice ? DisplayStyle.Flex : DisplayStyle.None;
                if (_layer.panel == null) continue;
                var at = RuntimePanelUtils.CameraTransformWorldToPanel(_layer.panel, m.Point, camera);
                m.Root.style.left = at.x;
                m.Root.style.top = at.y;
            }
        }
    }
}

using System;
using Game.App;
using UnityEngine.UIElements;

namespace Game.Screens
{
    /// <summary>
    /// The frame for everything done with the hands. It lies over the place and under the words of the talk,
    /// so people can speak while the work goes on. Any part of it can be skipped, and nothing depends on it.
    /// </summary>
    public sealed class HandsView
    {
        private const long OpenAfter = 30;   // ms. It must be drawn once before it can fade in.

        private readonly Func<string, VisualTreeAsset> _layouts;
        private readonly GameText _text;
        private readonly VisualElement _root, _stage;
        private HandScene _scene;
        private string _name;
        private bool _skipped;

        /// <summary>For hands that cannot hold.</summary>
        public bool PressTwice { get; set; }

        public bool IsOpen => _scene != null;

        /// <summary>The hands have nothing to do now, and the talk goes on.</summary>
        public bool IsDone => _scene == null || _scene.Work.IsDone;

        public HandsView(VisualElement layer, Func<string, VisualTreeAsset> layouts, GameText text)
        {
            _layouts = layouts;
            _text = text;
            _root = layouts("Hands").Instantiate().Q<VisualElement>("hands");
            Localizer.Bind(_root, text);
            _stage = _root.Q<VisualElement>("stage");
            _root.Q<Label>("skip").RegisterCallback<PointerDownEvent>(e => { if (e.button == 0) _skipped = true; });
            _text.Changed += () => _scene?.Show();
            layer.Insert(0, _root);
            Close();
        }

        /// <summary>Gets a part ready. If its work is on the table already, it goes on from there.</summary>
        /// <param name="play">What stands after #play: in the scene, such as saw.1, or end to put everything away.</param>
        public void Open(string play)
        {
            if (play == HandWork.End) { Close(); return; }
            var parts = play.Split('.');
            var part = int.Parse(parts[1]);
            if (_scene == null || _name != parts[0] || _scene.Work.Part >= part)
            {
                Close();
                _name = parts[0];
                _scene = Make(_name);
                _stage.Add(_scene.Root);
                _root.style.display = DisplayStyle.Flex;
                _root.schedule.Execute(() => _root.AddToClassList("open")).StartingIn(OpenAfter);
            }
            _scene.Work.Begin(part);
            _skipped = false;
            _scene.TakeClick();
            _scene.Show();
            _root.AddToClassList("resting");
        }

        /// <summary>For somebody who comes back to the middle of a talk: the part was done before the choice he comes back to.</summary>
        public void Restore(string play)
        {
            Open(play);
            if (_scene == null) return;
            _scene.Work.Finish();
            _scene.Show();
        }

        public void Close()
        {
            _scene = null;
            _stage.Clear();
            _root.RemoveFromClassList("open");
            _root.style.display = DisplayStyle.None;
        }

        /// <summary>Call once a frame until IsDone.</summary>
        public void Tick(TalkInput input, float seconds)
        {
            if (IsDone) return;
            if (_skipped || input.Past) _scene.Work.Finish();
            else
                _scene.Work.Update(new HandInput
                {
                    Held = input.UseHeld || input.MouseHeld, Used = input.Next, Move = input.Turn, Digit = input.Digit, Clicked = _scene.TakeClick()
                }, seconds);
            _root.EnableInClassList("resting", _scene.Work.IsDone);
            _scene.Show();
        }

        private HandScene Make(string name)
        {
            switch (name)
            {
                case "saw": return new SawScene(_layouts("Saw"), _text, PressTwice);
                case "cards": return new CardScene(_layouts("Cards"), _text);
                default: throw new ArgumentException("There is nothing for the hands called '" + name + "'");
            }
        }
    }
}

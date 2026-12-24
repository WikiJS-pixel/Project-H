using UnityEngine.UIElements;

namespace Game.Screens
{
    /// <summary>The picture of something done with the hands. The rules are in its HandWork.</summary>
    public abstract class HandScene
    {
        private int _clicked = -1;

        public HandWork Work { get; }
        public VisualElement Root { get; }

        protected HandScene(HandWork work, VisualElement root)
        {
            Work = work;
            Root = root;
        }

        /// <summary>Draws what the rules say now. Called once a frame.</summary>
        public abstract void Show();

        /// <summary>The thing that was clicked since the last frame, or -1.</summary>
        public int TakeClick()
        {
            var clicked = _clicked;
            _clicked = -1;
            return clicked;
        }

        protected void ClickOn(VisualElement thing, int number) =>
            thing.RegisterCallback<PointerDownEvent>(e => { if (e.button == 0) _clicked = number; });
    }
}

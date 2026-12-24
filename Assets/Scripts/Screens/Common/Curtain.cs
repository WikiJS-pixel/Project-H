using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Screens
{
    /// <summary>The black between two places, and the card with the date on it. Runs inside the main loop.</summary>
    public sealed class Curtain
    {
        private const float Fade = 0.22f;

        private readonly VisualElement _black, _card;
        private readonly Label _date;
        private float _darkness = 1;

        /// <summary>The black goes into the layer first, so whatever the layer gets later is drawn over it.</summary>
        public Curtain(VisualElement layer, VisualTreeAsset cardLayout)
        {
            _black = new VisualElement { pickingMode = PickingMode.Ignore };   // a click on the black goes on, like a key
            _black.AddToClassList("curtain");
            layer.Add(_black);
            _card = cardLayout.Instantiate().Q<VisualElement>("day-card");
            _date = _card.Q<Label>("date");
            _card.style.display = DisplayStyle.None;
            layer.Add(_card);
            Shut();
        }

        public bool IsShut => _darkness >= 1;

        /// <summary>Black at once, without a fade.</summary>
        public void Shut()
        {
            _card.style.display = DisplayStyle.None;
            Darken(1);
        }

        public IEnumerator Close() => FadeTo(1);
        public IEnumerator Open() => FadeTo(0);

        /// <summary>Puts words on the black. An empty text takes them away.</summary>
        public void Write(string text)
        {
            _date.text = text ?? "";
            _card.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private IEnumerator FadeTo(float goal)
        {
            while (_darkness != goal)
            {
                Darken(Mathf.MoveTowards(_darkness, goal, Time.unscaledDeltaTime / Fade));
                yield return null;
            }
        }

        private void Darken(float darkness)
        {
            _darkness = darkness;
            _black.style.opacity = darkness;
            _black.style.display = darkness > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}

using Game.App;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Screens
{
    /// <summary>The log from its end: the saw goes left and right through it, and down. Nicholas is on the left.</summary>
    public sealed class SawScene : HandScene
    {
        private const float LogTop = 90, LogSize = 340, Bark = 14, Travel = 240;   // as in Hands.uss

        private readonly SawWork _saw;
        private readonly VisualElement _blade, _cut, _dust;
        private bool _shake;

        public SawScene(VisualTreeAsset layout, GameText text, bool pressOnce) : base(new SawWork { PressOnce = pressOnce }, layout.Instantiate().Q<VisualElement>("saw"))
        {
            _saw = (SawWork)Work;
            Localizer.Bind(Root, text);
            _blade = Root.Q<VisualElement>("blade");
            _cut = Root.Q<VisualElement>("cut");
            _dust = Root.Q<VisualElement>("dust");
            var teeth = Drawn.Teeth(43);
            teeth.AddToClassList("saw-teeth");
            _blade.Add(teeth);
            Root.Q<VisualElement>("keys-hold").style.display = pressOnce ? DisplayStyle.None : DisplayStyle.Flex;
            Root.Q<VisualElement>("keys-press").style.display = pressOnce ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public override void Show()
        {
            _shake = _saw.IsJammed && !_shake;
            _blade.style.left = _saw.Place * Travel + (_shake ? 3 : 0);
            _blade.style.top = LogTop + _saw.Depth * LogSize - 24;
            _cut.style.height = Mathf.Max(0, _saw.Depth * LogSize - Bark);
            _dust.style.width = 40 + _saw.Depth * 220;
            Root.EnableInClassList("my-turn", _saw.IsMyTurn);
        }
    }
}

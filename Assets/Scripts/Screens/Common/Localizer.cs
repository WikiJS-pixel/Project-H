using System.Linq;
using Game.App;
using UnityEngine.UIElements;

namespace Game.Screens
{
    /// <summary>
    /// Fills a layout with words. In UXML write the id of a text with # before it: text="#prompt.takes_time".
    /// The words follow the language for as long as the layout is on screen.
    /// </summary>
    public static class Localizer
    {
        public static void Bind(VisualElement root, GameText text)
        {
            var labels = root.Query<TextElement>().ToList().Where(l => l.text != null && l.text.StartsWith("#")).Select(l => (Label: l, Id: l.text.Substring(1))).ToList();
            if (labels.Count == 0) return;

            void Refresh() { foreach (var (label, id) in labels) label.text = text.Get(id); }
            void Follow() { text.Changed += Refresh; Refresh(); }

            // A layout that has left the screen must not be kept alive by the language.
            root.RegisterCallback<AttachToPanelEvent>(_ => Follow());
            root.RegisterCallback<DetachFromPanelEvent>(_ => text.Changed -= Refresh);
            if (root.panel != null) Follow();
            else Refresh();
        }
    }
}

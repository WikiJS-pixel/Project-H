using System.Collections.Generic;
using System.Linq;
using Ink.UnityIntegration;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.App
{
    /// <summary>Points to every file the game reads. The menu Game > Set Up Project fills it, so nothing is searched for at run time.</summary>
    public sealed class GameData : ScriptableObject
    {
        [SerializeField] private InkFile _story;
        [SerializeField] private TextAsset[] _content = new TextAsset[0];
        [SerializeField] private TextAsset[] _text = new TextAsset[0];

        [Tooltip("One prefab per person, named after the id.")]
        [SerializeField] private GameObject[] _people = new GameObject[0];
        [Tooltip("Every UXML file in Assets/UI.")]
        [SerializeField] private VisualTreeAsset[] _layouts = new VisualTreeAsset[0];

        public InkFile Story => _story;
        public GameObject Person(string id) => _people.FirstOrDefault(p => p != null && p.name == id);
        public VisualTreeAsset Layout(string name) => _layouts.FirstOrDefault(l => l != null && l.name == name)
            ?? throw new ContentException(name + ".uxml: the game does not know this layout. In the Unity menu choose Game > Set Up Project");

        // Unity drops the ending of a file's name, and the messages about mistakes need it.
        public IReadOnlyList<GameFile> Content => _content.Where(f => f != null).Select(f => new GameFile(f.name + ".json", f.text)).ToList();
        public IReadOnlyList<GameFile> Text => _text.Where(f => f != null).Select(f => new GameFile(f.name + ".csv", f.text)).ToList();

#if UNITY_EDITOR
        public void Link(InkFile story, TextAsset[] content, TextAsset[] text, GameObject[] people, VisualTreeAsset[] layouts)
        {
            _story = story;
            _content = content;
            _text = text;
            _people = people;
            _layouts = layouts;
        }
#endif
    }
}

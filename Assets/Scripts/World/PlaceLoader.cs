using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.World
{
    /// <summary>
    /// Loads the scenes of places over Game.unity. One place is seen. Its neighbours wait beside it, loaded and hidden,
    /// so that their doors open without a pause. Which place to show is decided by the main loop.
    /// </summary>
    public sealed class PlaceLoader : MonoBehaviour
    {
        public const string Folder = "Assets/Scenes/Places/";

        [SerializeField] private Walker _alexei;
        [SerializeField] private FollowCamera _camera;

        private readonly Dictionary<string, PlaceView> _loaded = new Dictionary<string, PlaceView>();
        private readonly HashSet<string> _busy = new HashSet<string>();
        private readonly HashSet<string> _failed = new HashSet<string>();

        /// <summary>The place that is seen, or null.</summary>
        public PlaceView View { get; private set; }

        /// <summary>Whether this place has been built.</summary>
        public static bool Exists(string place) => Application.CanStreamedLevelBeLoaded(Folder + place + ".unity");

        public bool IsReady(string place) => _loaded.ContainsKey(place) || _failed.Contains(place);

        /// <summary>Starts loading, unless the place is here already.</summary>
        public void Want(string place)
        {
            if (!IsReady(place) && !_busy.Contains(place)) StartCoroutine(Load(place));
        }

        /// <summary>Shows a place that is ready and puts Alexei into it. False if it could not be loaded.</summary>
        public bool Enter(string place, string spot)
        {
            if (!_loaded.TryGetValue(place, out var view)) { Leave(); return false; }
            if (View != null && View != view) View.gameObject.SetActive(false);
            View = view;
            View.gameObject.SetActive(true);

            var at = spot == null ? null : View.Spot(spot);
            if (spot != null && at == null) Debug.LogError("The place '" + place + "' has no spot '" + spot + "'.", View);
            _alexei.gameObject.SetActive(true);
            _alexei.Enter(View.Map, at == null ? View.Entrance : at.Stand);
            if (at != null) _alexei.Face((at.Position.x - at.Stand.x) * (at.IsDoor ? -1 : 1));
            _camera.Follow(_alexei.transform, View.CameraLimits);
            return true;
        }

        /// <summary>Hides the place that is seen, and Alexei.</summary>
        public void Leave()
        {
            _alexei.gameObject.SetActive(false);
            if (View != null) View.gameObject.SetActive(false);
            View = null;
        }

        /// <summary>Loads the neighbours of the place that is seen, and lets go of every place further away.</summary>
        public void KeepOnly(IReadOnlyCollection<string> neighbours)
        {
            foreach (var place in _loaded.Where(p => p.Value != View && !neighbours.Contains(p.Key)).Select(p => p.Key).ToList())
                StartCoroutine(Unload(place));
            foreach (var place in neighbours.Where(Exists)) Want(place);
        }

        private IEnumerator Load(string place)
        {
            _busy.Add(place);
            var path = Folder + place + ".unity";
            var loading = Exists(place) ? SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive) : null;
            if (loading != null) yield return loading;

            var view = loading == null ? null : Find(SceneManager.GetSceneByPath(path));
            if (view != null && !view.Map.IsEmpty) _loaded[place] = view;
            else
            {
                _failed.Add(place);
                Debug.LogError("The place '" + place + "' " + (view == null ? "has no scene with a PlaceView" : "has no WalkLine to walk on") + ". In the Unity menu choose Game > Set Up Project.", this);
            }
            _busy.Remove(place);
        }

        private IEnumerator Unload(string place)
        {
            var scene = _loaded[place].gameObject.scene;
            _loaded.Remove(place);
            _busy.Add(place);
            var unloading = SceneManager.UnloadSceneAsync(scene);
            if (unloading != null) yield return unloading;
            _busy.Remove(place);
        }

        private static PlaceView Find(Scene scene) =>
            scene.IsValid() ? scene.GetRootGameObjects().Select(o => o.GetComponentInChildren<PlaceView>(true)).FirstOrDefault(v => v != null) : null;

#if UNITY_EDITOR
        public void Link(Walker alexei, FollowCamera view) { _alexei = alexei; _camera = view; }
#endif
    }
}

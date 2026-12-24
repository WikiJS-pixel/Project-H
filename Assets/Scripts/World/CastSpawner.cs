using System;
using System.Collections.Generic;
using System.Linq;
using Game.App;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Puts everybody who is here at their spots, and takes away who is not here any more.
    /// They live in the scene of the place and disappear with it.
    /// </summary>
    public sealed class CastSpawner
    {
        private const float Apart = 0.75f;

        private readonly Func<string, GameObject> _prefabOf;
        private readonly Dictionary<string, Actor> _actors = new Dictionary<string, Actor>();
        private readonly Dictionary<string, int> _standing = new Dictionary<string, int>();   // how many at each spot
        private PlaceView _place;

        public IReadOnlyDictionary<string, Actor> Actors => _actors;

        public CastSpawner(Func<string, GameObject> prefabOf) { _prefabOf = prefabOf; }

        public void Show(PlaceView place, IReadOnlyList<Presence> people)
        {
            // The old place may only be hidden, and must be empty when somebody comes back to it.
            if (place != _place)
            {
                foreach (var actor in _actors.Values.Where(a => a != null)) UnityEngine.Object.Destroy(actor.gameObject);
                _actors.Clear();
            }
            _place = place;

            foreach (var gone in _actors.Keys.Where(id => people.All(p => p.Person != id)).ToList())
            {
                UnityEngine.Object.Destroy(_actors[gone].gameObject);
                _actors.Remove(gone);
            }

            _standing.Clear();
            foreach (var group in people.GroupBy(p => p.Spot))
            {
                var spot = place.Spot(group.Key);
                if (spot == null) { Debug.LogError(place.Id + " has no spot '" + group.Key + "' for " + string.Join(", ", group.Select(p => p.Person)) + ".", place); continue; }

                foreach (var p in group) Stand(p, spot);
            }
        }

        /// <summary>Somebody joins the others at a spot, unless he is here already.</summary>
        public void Bring(string person, string spotId)
        {
            var spot = _place == null || spotId == null ? null : _place.Spot(spotId);
            if (spot != null && !_actors.ContainsKey(person)) Stand(new Presence(person, spotId, null), spot);
        }

        private void Stand(Presence p, SpotMarker spot)
        {
            if (!_actors.TryGetValue(p.Person, out var actor))
            {
                actor = Make(p.Person, _place);
                if (actor == null) return;
                _actors[p.Person] = actor;
            }

            // Alexei comes from one side, so the others line up on the far side.
            var away = spot.StandOffset.x > 0 ? -1 : 1;
            _standing.TryGetValue(spot.Id, out var number);
            _standing[spot.Id] = number + 1;
            actor.Appear(p.Person, p.Pose);
            actor.Stop();
            actor.transform.position = new Vector3(spot.Position.x + away * Apart * number, spot.Position.y, 0);
            actor.Face(-away);
        }

        /// <summary>Where a mark over this spot should point: above the tallest person there, or where the spot itself says.</summary>
        public Vector2 MarkOver(SpotMarker spot, IReadOnlyList<Presence> people)
        {
            var heights = people.Where(p => p.Spot == spot.Id && _actors.ContainsKey(p.Person)).Select(p => _actors[p.Person].Height).ToList();
            return heights.Count == 0 ? spot.Mark : spot.Position + new Vector2(0, heights.Max() + 0.12f);
        }

        private Actor Make(string person, PlaceView place)
        {
            var prefab = _prefabOf(person);
            if (prefab == null) { Debug.LogError("There is no prefab for '" + person + "'. In the Unity menu choose Game > Set Up Project."); return null; }
            return UnityEngine.Object.Instantiate(prefab, place.transform).GetComponent<Actor>();
        }
    }
}

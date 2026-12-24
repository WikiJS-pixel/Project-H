using System;
using System.Collections.Generic;
using System.Linq;
using Game.App;
using Game.Core;
using Game.Screens;
using UnityEngine;

namespace Game.World
{
    /// <summary>
    /// Shows the state in the place that is loaded: the people, the spots that can be used, and their marks.
    /// It decides nothing. Used says what the player wants, and the main loop does it.
    /// </summary>
    [DefaultExecutionOrder(10)]   // the marks follow the camera, so they come after it
    public sealed class Stage : MonoBehaviour
    {
        [SerializeField] private PlayerControl _control;
        [SerializeField] private Camera _camera;

        /// <summary>The player's own figure is always here, and is not one of the cast.</summary>
        private const string Hero = "alexei_gorin";
        private const float HeroHeight = 1.95f;

        private Actor _lastSpeaker;

        private CastSpawner _cast;
        private string _talkingAt;
        private PlaceView _place;
        private DialogueView _dialogue;
        private FollowCamera _follow;
        private PromptLayer _prompts;
        private IReadOnlyList<SpotUse> _uses = Array.Empty<SpotUse>();

        public event Action<SpotUse> Used;

        public void Open(Func<string, GameObject> prefabOf, PromptLayer prompts, DialogueView dialogue)
        {
            _dialogue = dialogue;
            _follow = _camera.GetComponent<FollowCamera>();
            _cast = new CastSpawner(prefabOf);
            _prompts = prompts;
            _control.Used += spot => Used?.Invoke(_uses[spot]);
        }

        /// <summary>Somebody speaks who was not here when the scene began, so he comes in now.</summary>
        public void Bring(string person)
        {
            if (person != Hero) _cast.Bring(person, _talkingAt);
        }

        /// <summary>Somebody walks to a spot while the talk goes on.</summary>
        public void Walk(string person, string spotId)
        {
            var spot = _place == null ? null : _place.Spot(spotId);
            if (spot == null) Debug.LogError("#go: leads to '" + spotId + "', which is not here.", _place);
            else if (person == Hero) _control.Alexei.WalkTo(spot.Stand, false);
            else if (_cast.Actors.TryGetValue(person, out var actor)) actor.WalkTo(_place.Map, spot.Position);
        }

        /// <summary>The camera comes closer, to Alexei and whoever speaks. Without a speaker it stays with the last one.</summary>
        public void LookAt(string speaker)
        {
            var alexei = _control.Alexei.transform.position.x;
            if (speaker != null && speaker != Hero && _cast.Actors.TryGetValue(speaker, out var actor)) _lastSpeaker = actor;
            _follow.LookBetween(_lastSpeaker == null ? alexei : (alexei + _lastSpeaker.transform.position.x) / 2);
        }

        /// <summary>The talk is over, and the camera goes back.</summary>
        public void EndTalk()
        {
            _lastSpeaker = null;
            if (_follow != null) _follow.Release();
        }

        public bool IsSeen(string person) => HeadOf(person) != null;

        /// <summary>Where the words of this person hang, or null if he is not to be seen.</summary>
        private Vector2? HeadOf(string person)
        {
            if (_place == null || person == null) return null;
            if (person == Hero) return (Vector2)_control.Alexei.transform.position + new Vector2(0, HeroHeight);
            return _cast.Actors.TryGetValue(person, out var actor) && actor != null ? actor.Head : (Vector2?)null;
        }

        /// <summary>With no place nobody is here. While an activity runs nothing can be used.</summary>
        public void Show(PlaceView place, GameState state, Rules rules, GameContent content)
        {
            var next = rules.GetNext(state);
            _talkingAt = state.Spot;
            _place = place;
            var spots = new List<(SpotUse Use, SpotMarker Spot)>();
            IReadOnlyList<Presence> people = Array.Empty<Presence>();
            if (place != null)
            {
                people = StagePlan.PeopleIn(state, rules, content);
                _cast.Show(place, people);
                foreach (var use in StagePlan.Uses(state, next, content))
                {
                    var spot = place.Spot(use.Spot);
                    if (spot != null) spots.Add((use, spot));
                    else Debug.LogError(place.Id + " has no spot '" + use.Spot + "' for " + (use.Activity ?? "the door to " + use.Exit) + ".", place);
                }
                _control.Show(place.Map, spots.Select(s => (s.Spot, s.Use.Main)).ToList());
            }
            _uses = spots.Select(s => s.Use).ToList();
            _prompts.Show(spots.Select(s => (s.Use, _cast.MarkOver(s.Spot, people))).ToList());
        }

        private void LateUpdate()
        {
            _prompts?.Place(_camera, _control.IsOpen, _control.Progress, _control.PressTwice);
            _dialogue?.Place(_camera, HeadOf(_dialogue.Speaker));
        }

#if UNITY_EDITOR
        public void Link(PlayerControl control, Camera view) { _control = control; _camera = view; }
#endif
    }
}

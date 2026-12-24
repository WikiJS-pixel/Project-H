using System.Collections.Generic;
using Game.App;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Screens
{
    /// <summary>The dining table. Alexei's cards are at the bottom, hers at the top, with their backs to him.</summary>
    public sealed class CardScene : HandScene
    {
        private readonly CardWork _game;
        private readonly GameText _text;
        private readonly Dictionary<Card, (VisualElement Root, Label Rank)> _views = new Dictionary<Card, (VisualElement, Label)>();
        private readonly Dictionary<Card, CardPlace> _last = new Dictionary<Card, CardPlace>();
        private readonly Label _moment, _myTricks, _herTricks;

        public CardScene(VisualTreeAsset layout, GameText text) : base(new CardWork(), layout.Instantiate().Q<VisualElement>("cards"))
        {
            _game = (CardWork)Work;
            _text = text;
            Localizer.Bind(Root, text);
            var table = Root.Q<VisualElement>("table");
            _moment = Root.Q<Label>("moment");
            _myTricks = Root.Q<Label>("my-tricks");
            _herTricks = Root.Q<Label>("her-tricks");
            foreach (var card in _game.Cards)
            {
                var root = new VisualElement();
                root.AddToClassList("card");
                var rank = new Label { pickingMode = PickingMode.Ignore };
                rank.AddToClassList("card-rank");
                rank.EnableInClassList("card-red", card.Suit == Suit.Hearts || card.Suit == Suit.Diamonds);
                root.Add(rank);
                var suit = Drawn.Of(card.Suit);
                suit.AddToClassList("card-suit");
                root.Add(suit);
                table.Add(root);
                _views.Add(card, (root, rank));
                if (card.Place == CardPlace.MyHand) ClickOn(root, card.Index);   // the number of a card in the hand never changes
            }
        }

        public override void Show()
        {
            foreach (var card in _game.Cards)
            {
                var (root, rank) = _views[card];
                if (!_last.TryGetValue(card, out var last) || last != card.Place)
                {
                    _last[card] = card.Place;
                    root.BringToFront();   // whatever has moved lies on top
                }
                var isMarked = _game.IsMyTurn && card.Place == CardPlace.MyHand && card.Index == _game.Marked;
                var at = At(card);
                root.style.left = at.x;
                root.style.top = isMarked ? at.y - 18 : at.y;
                root.EnableInClassList("card-marked", isMarked);
                root.EnableInClassList("card-can", _game.CanBeat(card));
                root.EnableInClassList("card-back", !card.IsFaceUp);
                rank.text = NameOf(card.Rank);
            }
            var moment = _game.Moment;
            _moment.text = moment == CardMoment.Wait ? "" : _text.Get(MomentId(moment));
            _myTricks.text = _text.Get(UiText.CardsMyTricks) + ": " + _game.MyTricks;
            _herTricks.text = _text.Get(UiText.CardsHerTricks) + ": " + _game.HerTricks;
        }

        private static Vector2 At(Card card)
        {
            switch (card.Place)
            {
                case CardPlace.MyHand: return new Vector2(310 + card.Index * 124, 420);
                case CardPlace.HerHand: return new Vector2(393 + card.Index * 70, -76);
                case CardPlace.MyTable: return new Vector2(560, 226);
                case CardPlace.HerTable: return new Vector2(430, 176);
                case CardPlace.MyPile: return new Vector2(950 + card.Index * 5, 400);
                case CardPlace.HerPile: return new Vector2(36 + card.Index * 5, 44);
                default: return new Vector2(498, -260);
            }
        }

        private static string MomentId(CardMoment moment)
        {
            switch (moment)
            {
                case CardMoment.Lead: return UiText.CardsLead;
                case CardMoment.Beat: return UiText.CardsBeat;
                case CardMoment.CannotBeat: return UiText.CardsCannotBeat;
                case CardMoment.ITake: return UiText.CardsITake;
                default: return UiText.CardsSheTakes;
            }
        }

        private string NameOf(Rank rank)
        {
            switch (rank)
            {
                case Rank.Seven: return "7";
                case Rank.Eight: return "8";
                case Rank.Nine: return "9";
                case Rank.Ten: return "10";
                case Rank.Jack: return _text.Get(UiText.CardJack);
                case Rank.Queen: return _text.Get(UiText.CardQueen);
                case Rank.King: return _text.Get(UiText.CardKing);
                default: return _text.Get(UiText.CardAce);
            }
        }
    }
}

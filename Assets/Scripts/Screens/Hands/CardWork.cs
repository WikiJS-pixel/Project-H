using System.Collections.Generic;
using System.Linq;

namespace Game.Screens
{
    public enum Suit { Hearts, Diamonds, Clubs, Spades }
    public enum Rank { Seven, Eight, Nine, Ten, Jack, Queen, King, Ace }
    public enum CardPlace { Sleeve, MyHand, HerHand, MyTable, HerTable, MyPile, HerPile }

    public sealed class Card
    {
        public Suit Suit { get; }
        public Rank Rank { get; }
        public CardPlace Place { get; internal set; }

        /// <summary>Its number in the hand or in the pile.</summary>
        public int Index { get; internal set; }

        public bool IsFaceUp => Place == CardPlace.MyHand || Place == CardPlace.MyTable || Place == CardPlace.HerTable;

        public Card(Suit suit, Rank rank, CardPlace place, int index)
        {
            Suit = suit;
            Rank = rank;
            Place = place;
            Index = index;
        }

        public override string ToString() => Rank + " of " + Suit;
    }

    /// <summary>What the player should do now, or see.</summary>
    public enum CardMoment { Wait, Lead, Beat, CannotBeat, ITake, SheTakes }

    /// <summary>
    /// Four tricks against Anastasia, one in each part. The higher card of the same suit takes, and hearts beat the other suits.
    /// They lead in turn, she first. The cards are always the same: hers are bad, so the four tricks are honest and can be won.
    /// The last one Alexei wins whatever he plays, and in the fifth part she takes her card back and puts down the queen of hearts.
    /// </summary>
    public sealed class CardWork : HandWork
    {
        public const int Tricks = 4, Parts = Tricks + 1;
        private const float Think = 0.9f, LookAtCards = 1.7f, Take = 0.6f, Hesitate = 0.8f;

        private enum Stage { SheLeads, IPlay, SheAnswers, Looking, Taking, TakesBack, PutsQueen, LooksAtMe }

        private readonly List<Card> _cards = new List<Card>
        {
            new Card(Suit.Spades, Rank.King, CardPlace.MyHand, 0),
            new Card(Suit.Clubs, Rank.Queen, CardPlace.MyHand, 1),
            new Card(Suit.Diamonds, Rank.Ten, CardPlace.MyHand, 2),
            new Card(Suit.Hearts, Rank.Eight, CardPlace.MyHand, 3),
            // In the order in which she plays them
            new Card(Suit.Spades, Rank.Nine, CardPlace.HerHand, 0),
            new Card(Suit.Diamonds, Rank.Ace, CardPlace.HerHand, 1),
            new Card(Suit.Clubs, Rank.Jack, CardPlace.HerHand, 2),
            new Card(Suit.Clubs, Rank.Seven, CardPlace.HerHand, 3)
        };

        private readonly Card _queen = new Card(Suit.Hearts, Rank.Queen, CardPlace.Sleeve, 0);
        private Card _mine, _hers;
        private Stage _stage;
        private float _wait;

        public IReadOnlyList<Card> Cards => _cards;
        public int Marked { get; private set; }
        public int MyTricks => _cards.Count(c => c.Place == CardPlace.MyPile) / 2;
        public int HerTricks => _cards.Count(c => c.Place == CardPlace.HerPile) / 2;
        public bool IsMyTurn => !IsDone && _stage == Stage.IPlay;

        public CardMoment Moment
        {
            get
            {
                if (_mine != null && _hers != null && _stage != Stage.Taking) return IWin ? CardMoment.ITake : CardMoment.SheTakes;
                if (!IsMyTurn) return CardMoment.Wait;
                return _hers == null ? CardMoment.Lead : MyHand().Any(CanBeat) ? CardMoment.Beat : CardMoment.CannotBeat;
            }
        }

        public CardWork() { _cards.Add(_queen); }

        /// <summary>Whether this card in Alexei's hand beats the one she has led.</summary>
        public bool CanBeat(Card card) => IsMyTurn && _hers != null && card.Place == CardPlace.MyHand && SecondTakes(_hers, card);

        private bool ILead => Part % 2 == 0;

        protected override void Start()
        {
            if (Part > Tricks) Then(Stage.TakesBack, Hesitate);
            else if (ILead) BeginMyTurn();
            else Then(Stage.SheLeads, Think);
        }

        /// <summary>Plays for Alexei: the first card that takes, or else the first one he has.</summary>
        protected override void Complete()
        {
            while (!IsDone)
            {
                if (_stage == Stage.IPlay) Marked = (MyHand().FirstOrDefault(CanBeat) ?? MyHand()[0]).Index;
                Update(new HandInput { Digit = -1, Clicked = -1, Used = true }, 10);
            }
        }

        public override void Update(HandInput input, float seconds)
        {
            if (IsDone) return;
            if (_stage == Stage.IPlay)
            {
                Choose(input);
                return;
            }
            if ((_wait -= seconds) > 0) return;
            switch (_stage)
            {
                case Stage.SheLeads:
                    PutHers(_cards.First(c => c.Place == CardPlace.HerHand && c.Index == Part - 1));
                    BeginMyTurn();
                    break;

                case Stage.SheAnswers:
                    PutHers(_cards.First(c => c.Place == CardPlace.HerHand && c.Index == Part - 1));
                    Then(Stage.Looking, LookAtCards);
                    break;

                case Stage.Looking:
                    // The last two cards stay on the table: it is not over yet.
                    if (Part == Tricks) IsDone = true;
                    else TakeTrick();
                    break;

                case Stage.Taking:
                    _mine = _hers = null;
                    IsDone = true;
                    break;

                case Stage.TakesBack:
                    _hers.Place = CardPlace.HerHand;
                    _hers = null;
                    Then(Stage.PutsQueen, Hesitate);
                    break;

                case Stage.PutsQueen:
                    PutHers(_queen);
                    Then(Stage.LooksAtMe, Hesitate);
                    break;

                case Stage.LooksAtMe:
                    IsDone = true;
                    break;
            }
        }

        private void Choose(HandInput input)
        {
            var hand = MyHand();
            if (input.Move != 0)
            {
                var at = hand.FindIndex(c => c.Index == Marked);
                Marked = hand[(at + input.Move + hand.Count) % hand.Count].Index;
            }
            var chosen = input.Clicked >= 0 ? input.Clicked : input.Digit >= 0 && input.Digit < hand.Count ? hand[input.Digit].Index : input.Used ? Marked : -1;
            var card = hand.FirstOrDefault(c => c.Index == chosen);
            if (card == null) return;

            _mine = card;
            _mine.Place = CardPlace.MyTable;
            if (_hers == null) Then(Stage.SheAnswers, Think);
            else Then(Stage.Looking, LookAtCards);
        }

        private void PutHers(Card card)
        {
            _hers = card;
            card.Place = CardPlace.HerTable;
        }

        private void BeginMyTurn()
        {
            _stage = Stage.IPlay;
            Marked = MyHand()[0].Index;
        }

        private void Then(Stage stage, float wait)
        {
            _stage = stage;
            _wait = wait;
        }

        /// <summary>The first card takes, unless the second is higher in the same suit, or a heart on another suit.</summary>
        private static bool SecondTakes(Card first, Card second) =>
            second.Suit == first.Suit ? second.Rank > first.Rank : second.Suit == Suit.Hearts;

        private bool IWin => ILead || Part > Tricks ? !SecondTakes(_mine, _hers) : SecondTakes(_hers, _mine);

        private void TakeTrick()
        {
            var pile = IWin ? CardPlace.MyPile : CardPlace.HerPile;
            foreach (var card in new[] { _mine, _hers })
            {
                card.Index = _cards.Count(c => c.Place == pile);
                card.Place = pile;
            }
            Then(Stage.Taking, Take);
        }

        private List<Card> MyHand() => _cards.Where(c => c.Place == CardPlace.MyHand).OrderBy(c => c.Index).ToList();
    }
}

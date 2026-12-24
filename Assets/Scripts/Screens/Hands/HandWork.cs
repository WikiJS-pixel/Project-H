using System.Linq;

namespace Game.Screens
{
    /// <summary>What the hands did in one frame, the same for the mouse, keys and a gamepad.</summary>
    public struct HandInput
    {
        /// <summary>The use key or the mouse button is down.</summary>
        public bool Held;

        /// <summary>The use key was pressed in this frame.</summary>
        public bool Used;

        /// <summary>-1 for left, 1 for right.</summary>
        public int Move;

        /// <summary>The number that was pressed, counted from 0, or -1. For cards it counts those that are left.</summary>
        public int Digit;

        /// <summary>The thing that was clicked, or -1.</summary>
        public int Clicked;

        public static HandInput Nothing => new HandInput { Digit = -1, Clicked = -1 };
    }

    /// <summary>
    /// Something Alexei does with his hands while a talk goes on. A line with #play:saw.1 opens it: first the line is read, then the hands
    /// do the first part. The picture stays there for the lines and answers that follow, until #play:saw.2 goes on or #play:end puts it away.
    /// The story never hears how it went: a result that matters must be an answer in the scene. Uses no Unity types.
    /// </summary>
    public abstract class HandWork
    {
        public const string End = "end";

        /// <summary>What may stand after #play:.</summary>
        public static string[] Names => Enumerable.Range(1, SawWork.Parts).Select(p => "saw." + p)
            .Concat(Enumerable.Range(1, CardWork.Parts).Select(p => "cards." + p)).Append(End).ToArray();

        /// <summary>The part that was begun last, counted from 1.</summary>
        public int Part { get; private set; }

        /// <summary>This part is over, and the talk goes on.</summary>
        public bool IsDone { get; protected set; } = true;

        /// <summary>Goes on to a part. Parts that were left out, because the game has just been loaded, are done at once.</summary>
        public void Begin(int part)
        {
            while (Part < part)
            {
                Finish();
                Part++;
                IsDone = false;
                Start();
            }
        }

        /// <summary>Does the rest of this part at once: it was skipped, or done before the game was loaded.</summary>
        public void Finish()
        {
            if (!IsDone) Complete();
            IsDone = true;
        }

        /// <summary>Call once a frame until IsDone.</summary>
        public abstract void Update(HandInput input, float seconds);

        protected abstract void Start();
        protected abstract void Complete();
    }
}

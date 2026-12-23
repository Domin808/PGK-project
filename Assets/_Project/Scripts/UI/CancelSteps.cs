using System;
using System.Collections.Generic;

namespace PGK.UI
{
    /// <summary>What Esc can do, from the first thing to try to the last.</summary>
    public enum CancelStep
    {
        /// <summary>Answer "no" to a question, e.g. about leaving the game.</summary>
        Question,

        /// <summary>Go on with a paused game.</summary>
        Resume,

        /// <summary>Stop placing a building.</summary>
        Placing,

        /// <summary>Close the window of a building.</summary>
        Window,

        /// <summary>Nothing is open: pause the game.</summary>
        Pause
    }

    /// <summary>
    /// Everything Esc does, in one place. The parts of the interface add their steps in any order. A press does one step:
    /// the first one on the list of <see cref="CancelStep"/> that has something to cancel.
    /// </summary>
    public class CancelSteps
    {
        private readonly SortedDictionary<CancelStep, Func<bool>> actions = new();

        /// <param name="tryCancel">Returns false when there is nothing to cancel, and then the next step is tried.</param>
        public void Set(CancelStep step, Func<bool> tryCancel) => actions[step] = tryCancel;

        public void Cancel()
        {
            foreach (Func<bool> tryCancel in actions.Values)
            {
                if (tryCancel())
                    return;
            }
        }
    }
}

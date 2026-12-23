namespace PGK
{
    /// <summary>
    /// The work loop shared by every target: CanWork, wait GetWorkSeconds, Work, and again while Work returns true.
    /// It does not know about walking, so it needs no scene. <see cref="Hero"/> brings him to the target first.
    /// </summary>
    public class WorkLoop
    {
        private readonly Hero hero;

        private IInteractable target;
        private float secondsLeft;
        private int changes;

        public WorkLoop(Hero hero)
        {
            this.hero = hero;
        }

        public bool IsRunning => target != null;

        /// <summary>Starts the first cycle.</summary>
        /// <returns>False when the target refused. The reason has been reported.</returns>
        public bool Begin(IInteractable newTarget)
        {
            Cancel();
            target = newTarget;
            return BeginCycle();
        }

        /// <summary>Ends the work. The unfinished cycle is lost.</summary>
        public void Cancel()
        {
            target = null;
            secondsLeft = 0f;
            changes++;
        }

        /// <summary>Lets the time pass. When it completes a cycle, the target does its work.</summary>
        public WorkResult Advance(float seconds)
        {
            secondsLeft -= seconds;
            if (secondsLeft > 0f)
            {
                return WorkResult.Continues;
            }

            int changesBefore = changes;
            bool isMoreToDo = target.Work(hero) && target.IsUsable();

            // The effect of the work may have given the hero a new order. That order counts, not the old target.
            if (changes != changesBefore)
            {
                return WorkResult.Continues;
            }

            if (!isMoreToDo)
            {
                Cancel();
                return WorkResult.Finished;
            }

            return BeginCycle() ? WorkResult.Continues : WorkResult.Refused;
        }

        private bool BeginCycle()
        {
            Refusal refusal = target.CanWork(hero);
            if (!refusal.IsNone)
            {
                Cancel();
                hero.Refuse(refusal);
                return false;
            }

            // Added, not set: the bit of time by which the last frame overshot counts towards this cycle.
            secondsLeft += target.GetWorkSeconds(hero);
            return true;
        }
    }
}

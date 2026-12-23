namespace PGK.UI
{
    /// <summary>
    /// The only place with the words about objects under the pointer. The verb comes from the hero's activity,
    /// so a new kind of object gets one without changes here.
    /// </summary>
    public static class TargetText
    {
        /// <summary>What the right button does with this object.</summary>
        public static string ActionFor(IInteractable target, bool isHeroSelected)
        {
            string action = $"PPM: {VerbFor(target)}";

            // Without a selected hero the right button does nothing, so the hint must not promise that it does.
            return isHeroSelected ? action : $"Zaznacz bohatera, potem {action}";
        }

        /// <summary>Why the hero cannot do it now. Empty when nothing stands in the way.</summary>
        public static string ProblemFor(Refusal refusal)
        {
            string name = RefusalText.NameOf(refusal.Subject);
            return refusal.Reason == RefusalReason.MissingTool && name != null
                ? $"Wymaga: {RefusalText.StartLowercase(name)}"
                : RefusalText.For(refusal);
        }

        private static string VerbFor(IInteractable target)
        {
            // The hero reaches into the chest with the same movement as into the grass, but nobody "gathers" a chest.
            if (target is SupplyChest)
                return "otwórz";

            switch (target.Activity)
            {
                case HeroActivity.Chop:
                    return "ścinaj";
                case HeroActivity.Mine:
                    return "rozbijaj";
                case HeroActivity.Gather:
                    return "zbieraj";
                case HeroActivity.Fish:
                    return "łów ryby";
                case HeroActivity.Build:
                    return "buduj";
                case HeroActivity.Idle:
                    // Nothing to work on, e.g. a finished building.
                    return "otwórz";
                default:
                    return "użyj";
            }
        }
    }
}

using UnityEngine;

namespace PGK
{
    /// <summary>
    /// Anything the hero can walk up to and work on. The hero knows only this interface, so a new kind of target
    /// (a tree, a building, a chest) needs no changes in <see cref="Hero"/>.
    /// Order of calls: CanWork, wait GetWorkSeconds, Work, and again while Work returns true. Then FindNext.
    /// </summary>
    public interface IInteractable
    {
        string DisplayName { get; }

        /// <summary>False when there is nothing to do here, e.g. the tree is already cut down.</summary>
        bool IsAvailable { get; }

        Vector3 Position { get; }

        /// <summary>How far from <see cref="Position"/> the hero can stand, in metres.</summary>
        float InteractionRange { get; }

        /// <summary>Animation played while working.</summary>
        HeroActivity Activity { get; }

        /// <summary>Null when bare hands are enough.</summary>
        ToolKind RequiredTool { get; }

        /// <summary><see cref="Refusal.None"/> means the hero can work.</summary>
        Refusal CanWork(Hero hero);

        /// <summary>Length of one work cycle.</summary>
        float GetWorkSeconds(Hero hero);

        /// <summary>Applies the effect of a finished cycle. True means the hero should start another one.</summary>
        bool Work(Hero hero);

        /// <summary>The target to go to after this one is finished, or null.</summary>
        IInteractable FindNext(Hero hero);
    }
}

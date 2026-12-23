using System;
using System.Collections.Generic;

namespace PGK
{
    /// <summary>
    /// The answer to "can the hero do this?". Rules return it, the UI turns it into a message, so no rule contains text.
    /// </summary>
    public readonly struct Refusal
    {
        private readonly IReadOnlyList<ItemAmount> missing;

        public Refusal(RefusalReason reason, GameDefinition subject = null, IReadOnlyList<ItemAmount> missing = null)
        {
            Reason = reason;
            Subject = subject;
            this.missing = missing;
        }

        /// <summary>Nothing stands in the way.</summary>
        public static Refusal None => default;

        public RefusalReason Reason { get; }

        /// <summary>The thing the refusal is about, or null. See <see cref="RefusalReason"/>.</summary>
        public GameDefinition Subject { get; }

        /// <summary>Items the hero lacks. Empty, never null, for other reasons than MissingItems.</summary>
        public IReadOnlyList<ItemAmount> Missing => missing ?? Array.Empty<ItemAmount>();

        public bool IsNone => Reason == RefusalReason.None;
    }
}

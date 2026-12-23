using UnityEngine;

namespace PGK
{
    /// <summary>
    /// A family of tools that do the same job, e.g. every axe. Resource nodes ask for a kind, so a better tool of that kind works too.
    /// </summary>
    [CreateAssetMenu(menuName = "PGK/Tool Kind", fileName = "NewToolKind")]
    public class ToolKind : GameDefinition
    {
    }
}

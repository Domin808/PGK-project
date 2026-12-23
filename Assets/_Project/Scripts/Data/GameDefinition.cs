using UnityEngine;

namespace PGK
{
    /// <summary>
    /// Base of every data file loaded by <see cref="GameCatalog"/>. A new file in Data/Resources adds a new thing to the game.
    /// </summary>
    public abstract class GameDefinition : ScriptableObject
    {
        [Tooltip("Unique name used by the code. Leave empty to use the file name. Fill it in only to keep the old id after renaming the file.")]
        [SerializeField] private string id = "";
        [Tooltip("Name shown to the player.")]
        [SerializeField] private string displayName = "";
        [SerializeField, TextArea] private string description = "";
        [Tooltip("Optional.")]
        [SerializeField] private Sprite icon;
        [Tooltip("Position on lists, lowest first. Leave gaps (10, 20, 30) so new files fit in between.")]
        [SerializeField] private int sortOrder;

        public string Id => string.IsNullOrEmpty(id) ? name : id;
        public string DisplayName => displayName;
        public string Description => description;
        public Sprite Icon => icon;
        public int SortOrder => sortOrder;
    }
}

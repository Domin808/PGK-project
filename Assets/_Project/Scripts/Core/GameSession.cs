using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PGK
{
    /// <summary>
    /// The single starting point of a running game: it creates the shared parts and hands them out to the UI and other systems.
    /// It wakes up before other scripts, so everything here is ready in their Start.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameSession : MonoBehaviour
    {
        [SerializeField] private HeroInput input;
        [SerializeField] private BuildingPlacer placer;

        private float timeScaleBeforePause = 1f;

        /// <summary>True when the game has just been paused, false when resumed.</summary>
        public event Action<bool> PausedChanged;

        /// <summary>The only hero in the scene.</summary>
        public Hero Hero { get; private set; }

        public GameCatalog Catalog { get; private set; }
        public BuildingRegistry Buildings { get; private set; }
        public ObjectiveTracker Objectives { get; private set; }
        public BuildingPlacer Placer => placer;
        public HeroInput Input => input;
        public bool IsPaused { get; private set; }

        private void Awake()
        {
            Catalog = GameCatalog.Load();
            Buildings = new BuildingRegistry();
            Hero = FindAnyObjectByType<Hero>();
            if (Hero == null)
            {
                Debug.LogError("GameSession needs a Hero in the scene. Add Prefabs/Hero/Hero.prefab.", this);
                return;
            }

            Objectives = new ObjectiveTracker(Catalog.Objectives, Hero.Inventory, Buildings);
        }

        private void OnDestroy()
        {
            // The time scale outlives the scene, so a paused game must not freeze the next one.
            if (IsPaused)
            {
                Time.timeScale = timeScaleBeforePause;
            }
        }

        public void SetPaused(bool paused)
        {
            if (paused == IsPaused)
            {
                return;
            }

            IsPaused = paused;
            if (paused)
            {
                timeScaleBeforePause = Time.timeScale;
                Time.timeScale = 0f;
            }
            else
            {
                Time.timeScale = timeScaleBeforePause;
            }

            PausedChanged?.Invoke(paused);
        }

        /// <summary>Starts the current scene from the beginning.</summary>
        public void Restart()
        {
            SetPaused(false);
            SceneManager.LoadScene(gameObject.scene.buildIndex);
        }
    }
}

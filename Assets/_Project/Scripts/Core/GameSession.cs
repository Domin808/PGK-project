using System;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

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

        /// <summary>The camera of the player, or null in a scene without one.</summary>
        public CameraRig CameraRig { get; private set; }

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
            CameraRig = FindAnyObjectByType<CameraRig>();
            Hero = FindAnyObjectByType<Hero>();
            if (Hero == null)
            {
                Debug.LogError("GameSession needs a Hero in the scene. Add Prefabs/Hero/Hero.prefab.", this);
                return;
            }

            Objectives = new ObjectiveTracker(Catalog.Objectives, Hero.Inventory, Buildings);
        }

        // The camera sets itself up in Awake, so it can be used only now.
        private void Start()
        {
            if (CameraRig != null && Hero != null)
            {
                CameraRig.SetFocus(Hero.transform);
            }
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
            Scene scene = gameObject.scene;
#if UNITY_EDITOR
            // Test scenes are not on the build list. They have no index and only the editor can load them.
            if (scene.buildIndex < 0)
            {
                EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
#endif
            SceneManager.LoadScene(scene.buildIndex);
        }
    }
}

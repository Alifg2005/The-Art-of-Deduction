using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArtOfDeduction
{
    public enum GameMode { Loading, Cinematic, Explore, Panel, Paused, Ended }

    /// <summary>Owns the flow inside the mansion: modes, collection, saving, endings.</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] CaseDatabase database;
        [SerializeField] FirstPersonController player;
        [SerializeField] PlayerInteractor interactor;
        [SerializeField] CinematicDirector cinematics;
        [SerializeField] InspectionStage stage;
        [SerializeField] Vector3 spawnPosition;
        [SerializeField] float spawnYaw;

        EvidenceInteractable[] worldEvidence;
        bool dirty;
        string pendingScene;

        public CaseDatabase Database => database;
        public FirstPersonController Player => player;
        public PlayerInteractor Interactor => interactor;
        public InspectionStage Stage => stage;
        public CinematicDirector Cinematics => cinematics;
        public GameState State => GameSession.State;
        public GameMode Mode { get; private set; } = GameMode.Loading;
        public Verdict LastVerdict { get; private set; }

        void Awake() { Instance = this; }

        IEnumerator Start()
        {
            Time.timeScale = 1f;
            if (GameSession.State == null) GameSession.StartNew();
            worldEvidence = FindObjectsByType<EvidenceInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            RefreshWorld();
            LocalizedPapers.RefreshScene();
            State.Changed += OnStateChanged;
            Loc.Changed += LocalizedPapers.RefreshScene;
            var ui = UIManager.Instance;
            ui.Hud.SetFade(1f);
            ui.Hud.SetObjective(ObjectiveTracker.Current(database, State));
            if (!State.HasFlag(GameState.FlagIntroSeen))
            {
                player.Teleport(spawnPosition, spawnYaw);
                SetMode(GameMode.Cinematic);
                yield return cinematics.PlayOpening();
                State.SetFlag(GameState.FlagIntroSeen);
                ui.Hud.Toast("Getting around", "W A S D to walk, mouse to look, E to use or talk", 9f);
            }
            else
            {
                if (State.Data.hasPosition) player.Teleport(State.Data.position, State.Data.yaw);
                else player.Teleport(spawnPosition, spawnYaw);
                yield return null;
                ui.Hud.FadeFromBlack(1.2f);
            }
            SetMode(GameMode.Explore);
        }

        void Update()
        {
            if (Mode == GameMode.Explore || Mode == GameMode.Panel) State.Data.playSeconds += Time.deltaTime;
        }

        void LateUpdate()
        {
            if (!dirty) return;
            dirty = false;
            Save();
        }

        void OnDestroy()
        {
            if (GameSession.State != null) GameSession.State.Changed -= OnStateChanged;
            Loc.Changed -= LocalizedPapers.RefreshScene;
            if (Instance == this) Instance = null;
        }

        void OnApplicationQuit() { if (Mode != GameMode.Loading && Mode != GameMode.Cinematic) Save(); }

        public void SetMode(GameMode mode)
        {
            Mode = mode;
            bool explore = mode == GameMode.Explore;
            player.ControlEnabled = explore;
            interactor.ControlEnabled = explore;
            bool free = mode == GameMode.Panel || mode == GameMode.Paused || mode == GameMode.Ended;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
            Time.timeScale = mode == GameMode.Paused ? 0f : 1f;
            UIManager.Instance.Hud.SetExploring(explore);
        }

        void OnStateChanged()
        {
            dirty = true;
            UIManager.Instance.Hud.SetObjective(ObjectiveTracker.Current(database, State));
        }

        void RefreshWorld()
        {
            foreach (var e in worldEvidence) e.Refresh(State);
        }

        public void Save()
        {
            if (State == null) return;
            State.Data.position = player.transform.position;
            State.Data.yaw = player.Yaw;
            State.Data.hasPosition = State.HasFlag(GameState.FlagIntroSeen);
            SaveSystem.Write(State.Data);
        }

        public bool CollectEvidence(EvidenceData e)
        {
            if (!State.AddEvidence(e.id)) return false;
            AudioManager.Play(Sfx.Collect);
            RefreshWorld();
            UIManager.Instance.Hud.Toast("Evidence recorded", e.displayName);
            if (e.id == "watch" && !State.HasFlag(GameState.FlagWatchSceneSeen)) pendingScene = "watch";
            return true;
        }

        /// <summary>Called when the last panel closes.</summary>
        public void ReturnToExploring()
        {
            if (pendingScene == "watch")
            {
                pendingScene = null;
                StartCoroutine(WatchScene());
                return;
            }
            SetMode(GameMode.Explore);
            if (FinalDeductionEvaluator.IsUnlocked(database, State) && State.SetFlag(GameState.FlagConclusionAnnounced))
                UIManager.Instance.Hud.Toast("The case can be closed", "Present your conclusion from the deduction board");
        }

        IEnumerator WatchScene()
        {
            SetMode(GameMode.Cinematic);
            State.SetFlag(GameState.FlagWatchSceneSeen);
            UIManager.Instance.SnapClosedPanels();
            AudioManager.Play(Sfx.Chime, 0.8f);
            yield return cinematics.PlayWatchDiscovery();
            SetMode(GameMode.Explore);
        }

        public void SubmitConclusion(FinalAnswer answer)
        {
            LastVerdict = FinalDeductionEvaluator.Evaluate(database, State, answer);
            State.Data.ending = LastVerdict.correct ? "solved" : "unresolved";
            Save();
            StartCoroutine(Ending());
        }

        IEnumerator Ending()
        {
            UIManager.Instance.HideAllPanels();
            UIManager.Instance.SnapClosedPanels();
            SetMode(GameMode.Cinematic);
            AudioManager.Play(LastVerdict.correct ? Sfx.Success : Sfx.Contradiction);
            yield return LastVerdict.correct ? cinematics.PlayFinale() : cinematics.PlayUnresolved();
            SetMode(GameMode.Ended);
            UIManager.Instance.OpenEnding(LastVerdict);
        }

        /// <summary>After an unresolved ending the player may go back and look again.</summary>
        public void ReopenCase()
        {
            State.Data.ending = "";
            UIManager.Instance.HideAllPanels();
            SetMode(GameMode.Explore);
        }

        public void ReturnToMenu()
        {
            Save();
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(GameSession.MenuScene);
        }
    }
}

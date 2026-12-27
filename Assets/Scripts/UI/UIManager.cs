using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace ArtOfDeduction
{
    /// <summary>Creates the in-game screens and decides what Esc, Tab and B do.</summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(UIDocument))]
    public class UIManager : MonoBehaviour
    {
        public static UIManager Instance { get; private set; }

        [SerializeField] StyleSheet styles;

        InspectionView inspection;
        NotebookView notebook;
        BoardView board;
        DialogueView dialogue;
        FinalView final;
        EndingView ending;
        PauseView pause;
        SettingsView settings;
        InfoView info;
        readonly List<UIPanel> open = new List<UIPanel>();

        public HudView Hud { get; private set; }
        public VisualElement Root { get; private set; }
        public DialogueView Dialogue => dialogue;
        public InspectionView Inspection => inspection;
        public SuspectInteractable Speaker { get; private set; }

        void Awake()
        {
            Instance = this;
            Root = GetComponent<UIDocument>().rootVisualElement;
            Root.styleSheets.Add(styles);
            Root.AddToClassList("root");
            var layer = UIBuild.Box("layer", Root);
            layer.pickingMode = PickingMode.Ignore;
            Hud = new HudView(layer, this);
            var panels = UIBuild.Box("layer", Root);
            panels.pickingMode = PickingMode.Ignore;
            inspection = new InspectionView(panels, this);
            notebook = new NotebookView(panels, this);
            board = new BoardView(panels, this);
            dialogue = new DialogueView(panels, this);
            final = new FinalView(panels, this);
            ending = new EndingView(panels);
            pause = new PauseView(panels, this);
            settings = new SettingsView(panels, CloseSettings);
            info = new InfoView(panels);
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            var input = GameInput.Shared;
            switch (gm.Mode)
            {
                case GameMode.Explore:
                    if (input.Pause) Pause();
                    else if (input.Notebook) OpenNotebook();
                    else if (input.Board) OpenBoard();
                    break;
                case GameMode.Panel:
                    if (input.Pause) CloseTopPanel();
                    else if (input.Notebook && notebook.IsOpen && Top == notebook) CloseTopPanel();
                    else if (input.Board && board.IsOpen && Top == board) CloseTopPanel();
                    break;
                case GameMode.Paused:
                    if (!input.Pause) break;
                    if (info.IsOpen) info.Hide();
                    else if (settings.IsOpen) CloseSettings();
                    else Resume();
                    break;
            }
        }

        UIPanel Top => open.Count == 0 ? null : open[open.Count - 1];

        void Push(UIPanel panel)
        {
            open.Remove(panel);
            open.Add(panel);
            if (GameManager.Instance.Mode != GameMode.Panel) GameManager.Instance.SetMode(GameMode.Panel);
        }

        public void OpenInspection(EvidenceData e) { inspection.Open(e); Push(inspection); }
        public void OpenNotebook() { notebook.Open(); Push(notebook); }
        public void OpenBoard() { board.Open(); Push(board); }
        public void OpenFinal() { final.Open(); Push(final); }

        public void OpenDialogue(SuspectInteractable s)
        {
            GameManager.Instance.Player.FaceToward(s.HeadPosition + Vector3.down * 0.30f);
            Speaker = s;
            dialogue.Open(s.Suspect);
            Push(dialogue);
        }

        public void OpenEnding(Verdict v) => ending.Open(v);

        public void CloseTopPanel()
        {
            var top = Top;
            if (top == null) return;
            open.RemoveAt(open.Count - 1);
            top.Hide();
            if (open.Count == 0) GameManager.Instance.ReturnToExploring();
        }

        public void HideAllPanels()
        {
            foreach (var p in new UIPanel[] { inspection, notebook, board, dialogue, final, ending, pause, settings, info }) p.Hide();
            open.Clear();
        }

        /// <summary>Drops closing panels at once, so none of them lingers over a cinematic.</summary>
        public void SnapClosedPanels()
        {
            foreach (var p in new UIPanel[] { inspection, notebook, board, dialogue, final, ending, pause, settings, info }) p.Snap();
        }

        public void Pause()
        {
            GameManager.Instance.SetMode(GameMode.Paused);
            pause.Show();
        }

        public void Resume()
        {
            pause.Hide();
            GameManager.Instance.SetMode(GameMode.Explore);
        }

        public void OpenControls() => info.OpenControls();
        public void OpenSettings() => settings.Open();
        void CloseSettings() => settings.Hide();
    }
}

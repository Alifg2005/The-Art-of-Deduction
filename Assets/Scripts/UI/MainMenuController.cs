using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace ArtOfDeduction
{
    [RequireComponent(typeof(UIDocument))]
    public class MainMenuController : MonoBehaviour
    {
        [SerializeField] StyleSheet styles;
        [SerializeField] Transform menuCamera;
        [SerializeField] Vector3 drift = new Vector3(0.35f, 0.06f, 0f);

        SettingsView settings;
        InfoView info;
        VisualElement confirm, fade;
        Vector3 origin;
        bool leaving, rebuild;

        public VisualElement Root { get; private set; }

        void Start()
        {
            Time.timeScale = 1f;
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            if (menuCamera != null) origin = menuCamera.position;

            Root = GetComponent<UIDocument>().rootVisualElement;
            Root.styleSheets.Add(styles);
            Root.AddToClassList("root");
            Build();
            LocalizedPapers.RefreshScene();
            Loc.Changed += OnLanguageChanged;

            fade = UIBuild.Box("fade fade--slow", Root);
            fade.pickingMode = PickingMode.Ignore;
            fade.schedule.Execute(() => fade.style.opacity = 0f).ExecuteLater(60);
        }

        void OnDestroy() => Loc.Changed -= OnLanguageChanged;
        void OnLanguageChanged() => rebuild = true;

        void Build()
        {
            Loc.Apply(Root);
            var shade = UIBuild.Box("menu-shade", Root);
            shade.pickingMode = PickingMode.Ignore;
            var col = UIBuild.Box("menu-col", Root);
            var head = UIBuild.Box("menu-head", Root);
            head.pickingMode = PickingMode.Ignore;
            UIBuild.Text("The Art of Deduction", "game-title", head);
            UIBuild.Text("Case 001: The Missing Hour", "game-subtitle", head);
            UIBuild.Button("New investigation", NewGame, "menu-btn", col, "menu-new");
            if (SaveSystem.Read() != null) UIBuild.Button("Continue", Continue, "menu-btn", col, "menu-continue");
            UIBuild.Button("Settings", () => settings.Open(), "menu-btn", col, "menu-settings");
            UIBuild.Button("How to play", () => info.OpenControls(), "menu-btn", col, "menu-controls");
            UIBuild.Button("Credits", () => info.OpenCredits(), "menu-btn", col, "menu-credits");
            UIBuild.Button("Quit", Quit, "menu-btn", col, "menu-quit");
            var other = UIBuild.Button(Loc.IsArabic ? "English" : "\u0627\u0644\u0639\u0631\u0628\u064A\u0629", Loc.Toggle, Loc.IsArabic ? "menu-btn menu-btn--language" : "menu-btn menu-btn--language arabic-word", col, "menu-language");
            other.languageDirection = Loc.IsArabic ? LanguageDirection.LTR : LanguageDirection.RTL;

            confirm = UIBuild.Box("panel panel--open dim pause", Root);
            var box = UIBuild.Box("menu-box", confirm);
            UIBuild.Text("Start again?", "head-title head-title--big", box);
            UIBuild.Text("A new investigation replaces your saved one.", "side-text", box);
            UIBuild.Button("Start a new investigation", () => Load(true), "menu-btn", box, "menu-confirm");
            UIBuild.Button("Keep my save", () => confirm.style.display = DisplayStyle.None, "menu-btn", box, "menu-cancel");
            confirm.style.display = DisplayStyle.None;
            settings = new SettingsView(Root, () => settings.Hide());
            info = new InfoView(Root);
        }

        void Update()
        {
            if (rebuild) Rebuild();
            if (GameInput.Shared.Pause)
            {
                if (info.IsOpen) info.Hide();
                else if (settings.IsOpen) { PlayerPrefs.Save(); settings.Hide(); }
                else confirm.style.display = DisplayStyle.None;
            }
            if (menuCamera == null) return;
            float t = Time.time * 0.11f;
            menuCamera.position = origin + menuCamera.right * (Mathf.Sin(t) * drift.x) + Vector3.up * (Mathf.Sin(t * 1.7f) * drift.y);
        }

        void Rebuild()
        {
            rebuild = false;
            bool inSettings = settings.IsOpen;
            Root.Clear();
            Build();
            LocalizedPapers.RefreshScene();
            Root.Add(fade);
            if (inSettings) settings.Open();
        }

        void NewGame()
        {
            if (SaveSystem.Read() != null) confirm.style.display = DisplayStyle.Flex;
            else Load(true);
        }

        void Continue() => Load(false);

        void Load(bool fresh)
        {
            if (leaving) return;
            if (fresh) { SaveSystem.Delete(); GameSession.StartNew(); }
            else if (!GameSession.TryContinue()) return;
            leaving = true;
            fade.style.opacity = 1f;
            fade.schedule.Execute(() => SceneManager.LoadScene(GameSession.MansionScene)).ExecuteLater(700);
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}

#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace ArtOfDeduction
{
    /// <summary>
    /// Plays the whole case through a virtual keyboard and mouse, and writes what it found to PlaytestResults.
    /// Development only: this file is compiled out of the release build.
    /// </summary>
    public class PlaytestBot : MonoBehaviour
    {
        Keyboard keyboard;
        Mouse mouse;
        readonly List<string> lines = new List<string>();
        readonly HashSet<Key> held = new HashSet<Key>();
        Vector2 pointer;
        bool pressed;
        int failures, errors, shot, unfocused, clicks;
        string folder;
        bool arabicRun;
        GameLanguage languageBefore;
        readonly List<string> layout = new List<string>();
        float worstFrame, frameSum;
        int frames;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Launch()
        {
            bool run = Array.IndexOf(Environment.GetCommandLineArgs(), "-playtest") >= 0;
#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool("aod.playtest", false)) { run = true; UnityEditor.SessionState.SetBool("aod.playtest", false); }
#endif
            if (!run) return;
            var g = new GameObject("Playtest Bot");
            DontDestroyOnLoad(g);
            g.AddComponent<PlaytestBot>();
        }

        void Awake()
        {
            SaveSystem.FileName = "playtest_save.json";
            SaveSystem.Delete();
            Application.runInBackground = true;
            var args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-lang");
            arabicRun = at >= 0 && at + 1 < args.Length && args[at + 1] == "ar";
#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool("aod.playtest.arabic", false)) { arabicRun = true; UnityEditor.SessionState.SetBool("aod.playtest.arabic", false); }
#endif
            languageBefore = Loc.Language;
            Loc.Language = arabicRun ? GameLanguage.Arabic : GameLanguage.English;
            folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", arabicRun ? "PlaytestResults_Arabic" : "PlaytestResults"));
            Directory.CreateDirectory(folder);
            foreach (var f in Directory.GetFiles(folder)) File.Delete(f);
            Application.logMessageReceived += OnLog;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            foreach (var d in new List<InputDevice>(InputSystem.devices)) if (d is Mouse || d is Keyboard) InputSystem.DisableDevice(d);
            keyboard = InputSystem.AddDevice<Keyboard>("PlaytestKeyboard");
            mouse = InputSystem.AddDevice<Mouse>("PlaytestMouse");
        }

        void OnDestroy()
        {
            Application.logMessageReceived -= OnLog;
            Loc.Language = languageBefore;
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (mouse != null) InputSystem.RemoveDevice(mouse);
            foreach (var d in InputSystem.devices) if (!d.enabled) InputSystem.EnableDevice(d);
        }

        void OnLog(string text, string stack, LogType type)
        {
            if (type == LogType.Log || type == LogType.Warning) return;
            errors++;
            Note("ERROR " + type + ": " + text + "\n      " + stack.Replace("\n", "\n      "));
        }

        void Update()
        {
            if (GameManager.Instance == null || GameManager.Instance.Mode != GameMode.Explore || Time.timeSinceLevelLoad < 3f) return;
            frames++;
            frameSum += Time.unscaledDeltaTime;
            worstFrame = Mathf.Max(worstFrame, Time.unscaledDeltaTime);
        }

        void Note(string text)
        {
            lines.Add(text);
            File.WriteAllLines(Path.Combine(folder, "report.txt"), lines);
        }

        void Check(string what, bool ok, string extra = "")
        {
            if (!ok) failures++;
            Note((ok ? "PASS  " : "FAIL  ") + what + (extra.Length > 0 ? "   [" + extra + "]" : ""));
        }

        // ---- input

        void SendKeys()
        {
            var k = new Key[held.Count];
            held.CopyTo(k);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(k));
        }

        IEnumerator Tap(Key key)
        {
            held.Add(key); SendKeys();
            yield return null; yield return null;
            held.Remove(key); SendKeys();
            yield return null; yield return null;
        }

        IEnumerator Hold(float seconds, params Key[] keys)
        {
            foreach (var k in keys) held.Add(k);
            SendKeys();
            for (float t = 0; t < seconds; t += Time.deltaTime) yield return null;
            foreach (var k in keys) held.Remove(k);
            SendKeys();
            yield return Wait(0.35f);
        }

        void SendMouse(Vector2 delta = default)
        {
            var s = new MouseState { position = pointer, delta = delta };
            InputSystem.QueueStateEvent(mouse, pressed ? s.WithButton(MouseButton.Left) : s);
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }

        static VisualElement UIRoot()
        {
            if (UIManager.Instance != null) return UIManager.Instance.Root;
            var m = FindFirstObjectByType<MainMenuController>();
            return m == null ? null : m.Root;
        }

        static bool Visible(VisualElement e)
        {
            for (var p = e; p != null; p = p.parent) if (p.resolvedStyle.display == DisplayStyle.None) return false;
            return true;
        }

        static Button Find(string name)
        {
            var root = UIRoot();
            if (root == null) return null;
            Button found = null;
            root.Query<Button>(name).ForEach(b => { if (found == null && Visible(b)) found = b; });
            return found;
        }

        IEnumerator Click(string name, bool required = true)
        {
            Button b = null;
            for (float t = 0; t < 2.5f && (b == null || !b.enabledInHierarchy); t += Time.unscaledDeltaTime) { b = Find(name); yield return null; }
            if (b == null || !b.enabledInHierarchy)
            {
                if (required) Check("button '" + name + "' can be clicked", false, b == null ? "not found" : "disabled");
                yield break;
            }
            var scroll = b.GetFirstAncestorOfType<ScrollView>();
            if (scroll != null) { scroll.ScrollTo(b); yield return Wait(0.1f); }
            var root = b.panel.visualTree;
            Vector2 c = b.worldBound.center;
            pointer = new Vector2(c.x / root.worldBound.width * Screen.width, (1f - c.y / root.worldBound.height) * Screen.height);
            bool fired = false;
            Action mark = () => fired = true;
            b.clicked += mark;
            pressed = false; SendMouse();
            yield return null; yield return null;
            pressed = true; SendMouse();
            yield return null; yield return null;
            pressed = false; SendMouse();
            yield return null; yield return null; yield return null;
            b.clicked -= mark;
            clicks++;
            if (!fired && !Application.isFocused)
            {
                // Unity's UI drops pointer events for a window without focus. That is not a game fault, so press the button directly.
                unfocused++;
                using (var e = NavigationSubmitEvent.GetPooled()) { e.target = b; b.SendEvent(e); }
                yield return null;
            }
            else if (!fired)
            {
                var hit = b.panel.Pick(c);
                Check("mouse click reaches '" + name + "'", false, "element under pointer: " + (hit == null ? "none" : hit.name + "/" + string.Join(".", hit.GetClasses())));
                using (var e = NavigationSubmitEvent.GetPooled()) { e.target = b; b.SendEvent(e); }
                yield return null;
            }
            yield return Wait(0.3f);
        }

        IEnumerator Picture(string name)
        {
            yield return Wait(0.3f);
            yield return new WaitForEndOfFrame();
            string file = Path.Combine(folder, (++shot).ToString("00") + "_" + name + ".png");
            CheckLayout(name);
            ScreenCapture.CaptureScreenshot(file);
            yield return null; yield return null;
        }

        /// <summary>Looks for text that is cut off or outside the screen. Text inside a scroll view may run on below.</summary>
        void CheckLayout(string where)
        {
            var root = UIRoot();
            if (root == null) return;
            var screen = root.worldBound;
            root.Query<TextElement>().ForEach(e =>
            {
                if (string.IsNullOrEmpty(e.text) || !Visible(e) || Opacity(e) < 0.5f) return;
                var r = e.worldBound;
                bool scrolls = e.GetFirstAncestorOfType<ScrollView>() != null;
                bool outside = r.xMin < screen.xMin - 1f || r.xMax > screen.xMax + 1f || (!scrolls && (r.yMin < screen.yMin - 1f || r.yMax > screen.yMax + 1f));
                bool wraps = e.resolvedStyle.whiteSpace == WhiteSpace.Normal;
                var box = e.contentRect;
                var need = e.MeasureTextSize(e.text, box.width, wraps ? VisualElement.MeasureMode.AtMost : VisualElement.MeasureMode.Undefined, 0f, VisualElement.MeasureMode.Undefined);
                bool cut = need.x > box.width + 4f || need.y > box.height + 4f;
                if (!outside && !cut) return;
                string line = where + ": " + (outside ? "outside the screen" : "needs " + need.x.ToString("0") + "x" + need.y.ToString("0") + ", has " + box.width.ToString("0") + "x" + box.height.ToString("0")) + "  (" + string.Join(".", e.GetClasses()) + ")  " + e.text.Replace("\n", " ");
                layout.Add(line);
                Note("LAYOUT  " + line);
            });
        }

        static float Opacity(VisualElement e)
        {
            float o = 1f;
            for (var p = e; p != null; p = p.parent) o *= p.resolvedStyle.opacity;
            return o;
        }

        static Label TextOf(string cls) => UIRoot()?.Q<Label>(null, cls);

        /// <summary>Changes the language and back again, and checks that the screens follow.</summary>
        IEnumerator SwitchLanguage(string where, string button, string cls)
        {
            string before = TextOf(cls)?.text;
            bool wasArabic = Loc.IsArabic;
            string saved = SavedText(), progress = Progress();
            yield return Click(button);
            yield return Wait(0.3f);
            string after = TextOf(cls)?.text;
            Check(where + ": the language changes", Loc.IsArabic != wasArabic && !string.IsNullOrEmpty(after) && after != before, before + " / " + after);
            Check(where + ": the layout direction follows", UIRoot().ClassListContains("lang-ar") == Loc.IsArabic);
            Check(where + ": the choice is saved for the next start", PlayerPrefs.GetString("aod.language", "en") == (Loc.IsArabic ? "ar" : "en"));
            yield return Picture("language_" + (Loc.IsArabic ? "arabic" : "english"));
            yield return Click(button);
            yield return Wait(0.3f);
            Check(where + ": the language changes back", Loc.IsArabic == wasArabic && TextOf(cls)?.text == before);
            Check(where + ": progress and save file are untouched by the language", SavedText() == saved && Progress() == progress, saved.Length == 0 ? "no save file yet" : saved.Length + " characters in the save");
        }

        /// <summary>A save written by the released version 1.0.0, copied from its folder without changes.</summary>
        const string ReleaseSave = @"{
    ""version"": 1,
    ""caseId"": ""case_001"",
    ""evidence"": [
        ""statement""
    ],
    ""deductions"": [],
    ""contradictions"": [],
    ""statements"": [],
    ""askedQuestions"": [],
    ""flags"": [
        ""intro_seen""
    ],
    ""hasPosition"": true,
    ""position"": {
        ""x"": -1.401749610900879,
        ""y"": 0.009999899193644524,
        ""z"": 1.182633638381958
    },
    ""yaw"": -24.225000381469728,
    ""playSeconds"": 66.7389144897461,
    ""ending"": """"
}";

        IEnumerator BackToMenu()
        {
            for (float t = 0; t < 12f && (SceneManager.GetActiveScene().name != GameSession.MenuScene || Find("menu-new") == null); t += Time.unscaledDeltaTime) yield return null;
            GameSession.State = null;
            yield return Wait(1f);
        }

        /// <summary>Continues a 1.0.0 save, changes the language in it, saves, and continues it again.</summary>
        IEnumerator OldSave()
        {
            File.WriteAllText(SaveSystem.FilePath, ReleaseSave);
            SceneManager.LoadScene(GameSession.MenuScene);
            yield return Wait(0.5f);
            yield return BackToMenu();
            for (int round = 1; round <= 2; round++)
            {
                yield return Click("menu-continue");
                for (float t = 0; t < 15f && GM == null; t += Time.unscaledDeltaTime) yield return null;
                yield return WaitMode(GameMode.Explore, 6f);
                var d = GM.State.Data;
                Check("1.0.0 save, load " + round + ": progress is kept", d.evidence.Count == 1 && d.evidence[0] == "statement" && d.flags.Count == 1 && d.flags[0] == "intro_seen" && d.playSeconds > 66f && d.playSeconds < 90f, Progress());
                Check("1.0.0 save, load " + round + ": the player stands where the save left off", Vector2.Distance(new Vector2(GM.Player.transform.position.x, GM.Player.transform.position.z), new Vector2(-1.4017f, 1.1826f)) < 0.3f, GM.Player.transform.position.ToString());
                yield return Tap(Key.Escape);
                yield return Wait(0.3f);
                if (round == 1)
                {
                    yield return Click("pause-settings");
                    yield return SwitchLanguage("1.0.0 save", "language-up", "objective__text");
                    yield return Click("settings-done");
                }
                yield return Click("pause-menu");
                yield return Wait(0.3f);
                yield return BackToMenu();
            }
            SaveSystem.Delete();
            SceneManager.LoadScene(GameSession.MenuScene);
            yield return Wait(0.5f);
            yield return BackToMenu();
            Check("the menu has no Continue once the save is gone", Find("menu-continue") == null);
        }

        static string SavedText() => File.Exists(SaveSystem.FilePath) ? File.ReadAllText(SaveSystem.FilePath) : "";

        /// <summary>Everything the save would hold, apart from the running clock.</summary>
        static string Progress()
        {
            if (GM == null) return "";
            var d = GM.State.Data;
            return string.Join(",", d.evidence) + "|" + string.Join(",", d.deductions) + "|" + string.Join(",", d.contradictions) + "|" + string.Join(",", d.statements) + "|" + string.Join(",", d.askedQuestions) + "|" + string.Join(",", d.flags) + "|" + d.ending;
        }

        // ---- game helpers

        static GameManager GM => GameManager.Instance;

        IEnumerator WaitMode(GameMode mode, float limit)
        {
            for (float t = 0; t < limit; t += Time.unscaledDeltaTime)
            {
                if (GM != null && GM.Mode == mode) yield break;
                yield return null;
            }
            Check("game reaches " + mode, false, GM == null ? "no manager" : GM.Mode.ToString());
        }

        void Stand(Vector3 feet, Vector3 look)
        {
            Vector3 d = look - (feet + Vector3.up * 1.64f);
            GM.Player.Teleport(feet, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        }

        /// <summary>Checks that a person could stand here, looks at the target and confirms the prompt.</summary>
        IEnumerator Approach(string what, Vector3 feet, Vector3 look, string promptStart)
        {
            promptStart = promptStart == "Talk to" ? Loc.F("Talk to {0}", "").Trim() : Loc.T(promptStart);
            feet.y = 0.03f;
            bool blocked = Physics.CheckCapsule(feet + Vector3.up * 0.40f, feet + Vector3.up * 1.45f, 0.25f, ~0, QueryTriggerInteraction.Ignore);
            // Our own controller is a collider as well, so move it first and test against the world only.
            Stand(feet, look);
            yield return null;
            GM.Player.GetComponent<CharacterController>().enabled = false;
            Physics.SyncTransforms();
            blocked = Physics.CheckCapsule(feet + Vector3.up * 0.40f, feet + Vector3.up * 1.45f, 0.25f, ~0, QueryTriggerInteraction.Ignore);
            GM.Player.GetComponent<CharacterController>().enabled = true;
            yield return Wait(0.3f);
            Stand(GM.Player.transform.position, look);
            yield return Wait(0.2f);
            string p = UIManager.Instance.Hud.PromptText ?? "";
            Check(what, p.StartsWith(promptStart) && !blocked, (blocked ? "standing point blocked; " : "") + "prompt: " + p + (p.StartsWith(promptStart) ? "" : "; aim " + GM.Interactor.DescribeAim()));
        }

        IEnumerator Collect(string id, Vector3 feet, string promptStart, bool picture = true)
        {
            Vector3 target = Vector3.zero;
            foreach (var e in FindObjectsByType<EvidenceInteractable>(FindObjectsSortMode.None)) if (e.Evidence.id == id) target = e.GetComponent<Collider>().bounds.center;
            yield return Approach("evidence '" + id + "' shows its prompt", feet, target, promptStart);
            if (picture) yield return Picture("world_" + id);
            yield return Tap(Key.E);
            Check("evidence '" + id + "' opens the inspection screen", UIManager.Instance.Inspection.IsOpen && UIManager.Instance.Inspection.Current.id == id);
            yield return Click("detail-0");
            if (picture) yield return Picture("inspect_" + id);
            int before = GM.State.EvidenceCount;
            yield return Click("inspect-collect");
            Check("evidence '" + id + "' is recorded once", GM.State.HasEvidence(id) && GM.State.EvidenceCount == before + 1);
            Check("evidence '" + id + "' cannot be recorded twice", !GM.CollectEvidence(GM.Database.FindEvidence(id)) && GM.State.EvidenceCount == before + 1);
            yield return Click("inspect-close");
            yield return Wait(0.3f);
        }

        IEnumerator Talk(string id, Vector3 feet)
        {
            SuspectInteractable s = null;
            foreach (var x in FindObjectsByType<SuspectInteractable>(FindObjectsSortMode.None)) if (x.Suspect.id == id) s = x;
            yield return Approach("can approach " + id, feet, s.transform.position + Vector3.up * 1.4f, "Talk to");
            yield return Tap(Key.E);
            yield return Wait(0.8f);
            Check("dialogue opens with " + id, UIManager.Instance.Dialogue.IsOpen && UIManager.Instance.Dialogue.Suspect.id == id);
            Check("statement recorded for " + id, GM.State.HasStatement(id));
        }

        IEnumerator AskAll(string id)
        {
            var s = GM.Database.FindSuspect(id);
            for (int i = 0; i < s.questions.Length; i++)
            {
                bool unlocked = string.IsNullOrEmpty(s.questions[i].requiredEvidence) || GM.State.HasEvidence(s.questions[i].requiredEvidence);
                if (!unlocked) { Check(id + " question " + i + " stays locked without its evidence", Find("question-" + i) == null); continue; }
                yield return Click("question-" + i);
                Check(id + " answers question " + i, UIManager.Instance.Dialogue.BodyText == Loc.T(s.questions[i].response));
            }
        }

        IEnumerator Confront(string id, string wrong)
        {
            var s = GM.Database.FindSuspect(id);
            yield return Click("dialogue-confront");
            yield return Click("confront-" + wrong);
            Check(id + " stays neutral when shown '" + wrong + "'", Array.Exists(s.neutralResponses, n => Loc.T(n) == UIManager.Instance.Dialogue.BodyText) && !GM.State.HasContradiction(id));
            yield return Click("confront-" + s.contradictingEvidence);
            Check(id + " breaks when shown '" + s.contradictingEvidence + "'", UIManager.Instance.Dialogue.BodyText == Loc.T(s.contradictionResponse) && GM.State.HasContradiction(id));
        }

        IEnumerator Connect(string a, string b, bool expect)
        {
            int before = GM.State.DeductionCount;
            yield return Click("board-clear");
            yield return Click("card-" + a);
            yield return Click("card-" + b);
            yield return Click("board-connect");
            Check("board: " + a + " + " + b + (expect ? " makes a deduction" : " makes no deduction"), GM.State.DeductionCount == before + (expect ? 1 : 0));
        }

        IEnumerator Answer(string account, string person, string time, string hand, string inside)
        {
            yield return Click("account-" + account);
            yield return Click("person-" + person);
            yield return Click("proof-time-" + time);
            yield return Click("proof-hand-" + hand);
            yield return Click("proof-inside-" + inside);
        }

        // ---- the run

        IEnumerator Start()
        {
            Note("Automated playtest, " + DateTime.Now + ", " + (Application.isEditor ? "editor" : "player") + ", " + SystemInfo.graphicsDeviceName);
            yield return Wait(2f);
            Note("Screen " + Screen.width + "x" + Screen.height + ", language " + Loc.Language);

            // main menu
            yield return Picture("menu");
            Check("main menu has no Continue without a save", Find("menu-continue") == null && Find("menu-new") != null);
            yield return Click("menu-settings");
            yield return Picture("settings");
            yield return SwitchLanguage("settings in the main menu", "language-up", "game-title");
            int q = GameSettings.Quality;
            yield return Click("quality-down");
            Check("graphics quality changes", GameSettings.Quality == Mathf.Max(0, q - 1) && QualitySettings.GetQualityLevel() == GameSettings.Quality);
            yield return Click("quality-up");
            GameSettings.Quality = q;
            yield return Click("settings-done");
            yield return Click("menu-controls");
            yield return Picture("how_to_play");
            yield return Click("info-done");
            yield return Click("menu-credits");
            yield return Picture("credits");
            yield return Tap(Key.Escape);
            yield return Wait(0.4f);
            Check("Esc closes the credits", Find("info-done") == null);
            yield return OldSave();
            yield return Click("menu-new");
            for (float t = 0; t < 15f && GM == null; t += Time.unscaledDeltaTime) yield return null;
            Check("New investigation loads the mansion", GM != null);
            yield return Wait(1f);

            // opening, watched in full
            for (int i = 0; i < 9 && GM.Mode == GameMode.Cinematic; i++) { yield return Picture("intro_" + i); yield return Wait(4.6f); }
            yield return WaitMode(GameMode.Explore, 30f);
            yield return Wait(1.2f);
            yield return Picture("hall_start");

            // movement
            var p = GM.Player.transform;
            Vector3 a = p.position;
            yield return Hold(1.2f, Key.W);
            float walked = Vector3.Distance(a, p.position);
            Check("W walks forward", p.position.z > a.z + 1.2f, walked.ToString("0.00") + " m");
            a = p.position;
            yield return Hold(1.2f, Key.S);
            Check("S walks back", p.position.z < a.z - 1.2f);
            Stand(new Vector3(0f, 0.03f, 1.4f), new Vector3(0f, 1.6f, 9f)); a = p.position;
            yield return Hold(1.2f, Key.W, Key.LeftShift);
            Check("Shift runs", Vector3.Distance(a, p.position) > walked * 1.4f, Vector3.Distance(a, p.position).ToString("0.00") + " m");
            Stand(new Vector3(0f, 0.03f, 4.0f), new Vector3(0f, 1.6f, 9f));
            yield return Hold(2.6f, Key.A);
            Check("A strafes and the wall stops the player", p.position.x < -1.5f && p.position.x > -2.2f, "x " + p.position.x.ToString("0.00"));
            yield return Hold(3.4f, Key.D);
            Check("D strafes and the wall stops the player", p.position.x > 1.5f && p.position.x < 2.2f, "x " + p.position.x.ToString("0.00"));
            Check("player stands on the floor", Mathf.Abs(p.position.y) < 0.08f, "y " + p.position.y.ToString("0.000"));
            Stand(new Vector3(0f, 0.03f, 3f), new Vector3(0f, 1.6f, 9f));
            float yaw = GM.Player.Yaw;
            for (int i = 0; i < 20; i++) { SendMouse(new Vector2(12f, 0f)); yield return null; }
            SendMouse(); yield return null;
            Check("mouse turns the view", Mathf.Abs(Mathf.DeltaAngle(yaw, GM.Player.Yaw)) > 8f, Mathf.DeltaAngle(yaw, GM.Player.Yaw).ToString("0.0") + " degrees");
            Stand(new Vector3(0f, 0.03f, 6.2f), new Vector3(0f, 1.6f, 9f));
            yield return Hold(2.0f, Key.W);
            Check("stairs can be climbed", p.position.y > 0.8f, "y " + p.position.y.ToString("0.00"));

            // hall
            yield return Approach("front door remark", new Vector3(0f, 0f, 1.4f), new Vector3(0f, 1.3f, 0f), "Examine the front door");
            yield return Tap(Key.E);
            Check("remark text appears", UIManager.Instance.Hud.ThoughtText.Length > 10);
            Stand(new Vector3(0f, 0.03f, 1.5f), new Vector3(0f, 3.2f, 6f));
            yield return Wait(0.3f);
            Check("prompt hides when looking away", UIManager.Instance.Hud.PromptText == null);
            yield return Approach("archive door is locked", new Vector3(-1.2f, 0f, 6.15f), new Vector3(-2.5f, 1.2f, 6.15f), "Try the archive door");
            yield return Tap(Key.E);
            Check("locked door gives a reason", UIManager.Instance.Hud.ThoughtText.StartsWith(Loc.IsArabic ? "\u0645\u0642\u0641\u0644" : "Locked"));
            yield return Collect("statement", new Vector3(-1.2f, 0f, 2.55f), "Read the witness statement");
            yield return Talk("thomas", new Vector3(0.5f, 0f, 2.3f));
            yield return Picture("talk_thomas");
            yield return AskAll("thomas");
            yield return Click("dialogue-leave");

            // walk into the study through the door, on foot
            yield return Approach("study door", new Vector3(1.2f, 0f, 4.95f), new Vector3(2.5f, 1.2f, 4.95f), "Open the study door");
            yield return Tap(Key.E);
            yield return Wait(1.3f);
            Stand(new Vector3(1.2f, 0.03f, 4.95f), new Vector3(9f, 1.4f, 5.0f));
            yield return Picture("study_from_door");
            yield return Hold(1.6f, Key.W);
            Check("the player can walk into the study", p.position.x > 3.2f, "x " + p.position.x.ToString("0.00"));
            yield return Picture("study_inside");
            Stand(new Vector3(8.6f, 0.03f, 3.4f), new Vector3(4.2f, 1.2f, 8.4f));
            yield return Picture("study_hearth");
            Stand(new Vector3(4.4f, 0.03f, 5.8f), new Vector3(6.4f, 1.2f, 2.2f));
            yield return Picture("study_books");
            yield return Collect("watch", new Vector3(5.6f, 0f, 4.3f), "Pick up the pocket watch");
            yield return WaitMode(GameMode.Cinematic, 3f);
            yield return Wait(2f);
            yield return Picture("watch_scene");
            yield return Tap(Key.Space);
            yield return WaitMode(GameMode.Explore, 4f);
            Check("Space skips a cinematic", GM.Mode == GameMode.Explore && !GM.Cinematics.Playing);
            yield return Collect("cup", new Vector3(6.35f, 0f, 5.2f), "Examine the coffee cup");
            yield return Collect("latch", new Vector3(8.95f, 0f, 4.6f), "Inspect the window latch");
            yield return Collect("letter", new Vector3(5.2f, 0f, 7.95f), "Examine the torn letter");
            yield return Approach("study clock remark", new Vector3(8.05f, 0f, 7.6f), new Vector3(8.05f, 1.7f, 8.7f), "Inspect the antique clock");
            yield return Picture("study_clock");
            yield return Tap(Key.E);

            // board before the case is ready
            yield return Tap(Key.B);
            yield return Wait(0.4f);
            yield return Connect("cup", "latch", false);
            yield return Connect("watch", "statement", true);
            yield return Picture("board_first");
            Check("conclusion is still locked", Find("board-conclude") != null && !Find("board-conclude").enabledInHierarchy);
            yield return Tap(Key.B);
            yield return Wait(0.3f);
            Check("B closes the board", GM.Mode == GameMode.Explore);

            // key, then archive on foot
            yield return Talk("thomas", new Vector3(0.5f, 0f, 2.3f));
            yield return AskAll("thomas");
            Check("Reed hands over the archive key", GM.State.HasFlag(GameState.FlagArchiveKey));
            yield return Confront("thomas", "cup");
            yield return Picture("confront_thomas");
            yield return Tap(Key.Escape);
            yield return Wait(0.3f);
            Check("Esc leaves a conversation", GM.Mode == GameMode.Explore);
            yield return Approach("archive door unlocked", new Vector3(-1.2f, 0f, 6.15f), new Vector3(-2.5f, 1.2f, 6.15f), "Open the archive door");
            yield return Tap(Key.E);
            yield return Wait(1.3f);
            Stand(new Vector3(-1.2f, 0.03f, 6.15f), new Vector3(-8f, 1.5f, 5.4f));
            yield return Hold(1.5f, Key.W);
            Check("the player can walk into the archive", p.position.x < -3.1f, "x " + p.position.x.ToString("0.00"));
            yield return Picture("archive");
            yield return Collect("record", new Vector3(-5.6f, 0f, 5.4f), "Read the archive register");

            // save in the middle, leave, and continue
            int ev = GM.State.EvidenceCount, de = GM.State.DeductionCount, asked = GM.State.Data.askedQuestions.Count, con = GM.State.ContradictionCount;
            Vector3 savedAt = p.position;
            yield return Tap(Key.Escape);
            yield return Wait(0.3f);
            Check("Esc pauses", GM.Mode == GameMode.Paused && Time.timeScale == 0f);
            yield return Picture("pause");
            yield return Click("pause-settings");
            yield return SwitchLanguage("paused game", "language-up", "objective__text");
            Check("the game stays paused while the language changes", GM.Mode == GameMode.Paused && Time.timeScale == 0f);
            yield return Click("settings-done");
            yield return Click("pause-menu");
            for (float t = 0; t < 12f && (SceneManager.GetActiveScene().name != GameSession.MenuScene || Find("menu-new") == null); t += Time.unscaledDeltaTime) yield return null;
            GameSession.State = null;
            yield return Wait(1.5f);
            Check("save file exists", SaveSystem.Exists);
            yield return Picture("menu_with_continue");
            yield return Click("menu-settings");
            yield return SwitchLanguage("menu with a saved game", "language-up", "game-title");
            yield return Click("settings-done");
            yield return Click("menu-continue");
            for (float t = 0; t < 12f && GM == null; t += Time.unscaledDeltaTime) yield return null;
            yield return WaitMode(GameMode.Explore, 6f);
            p = GM.Player.transform;
            Check("Continue restores progress", GM.State.EvidenceCount == ev && GM.State.DeductionCount == de && GM.State.Data.askedQuestions.Count == asked && GM.State.ContradictionCount == con && GM.State.HasFlag(GameState.FlagArchiveKey),
                "evidence " + GM.State.EvidenceCount + ", deductions " + GM.State.DeductionCount + ", questions " + GM.State.Data.askedQuestions.Count);
            Check("Continue restores the position", Vector3.Distance(p.position, savedAt) < 0.3f);
            bool ghost = false;
            foreach (var e in FindObjectsByType<EvidenceInteractable>(FindObjectsSortMode.None)) if (GM.State.HasEvidence(e.Evidence.id) && e.Evidence.id != "latch" && e.Evidence.id != "cup") ghost = true;
            Check("collected evidence stays collected after loading", !ghost);

            yield return Collect("ink", new Vector3(-4.95f, 0f, 5.4f), "Examine the ink mark");
            yield return Approach("cabinet drawer", new Vector3(-5.6f, 0f, 5.1f), new Vector3(-5.75f, 0.87f, 4.18f), "Open drawer");
            yield return Tap(Key.E);
            yield return Wait(0.9f);
            yield return Collect("photo", new Vector3(-5.6f, 0f, 5.25f), "Examine the photograph");
            Check("all eight pieces of evidence can be collected", GM.State.EvidenceCount == 8);
            yield return Talk("arthur", new Vector3(-5.6f, 0f, 7.35f));
            yield return Picture("talk_arthur");
            yield return AskAll("arthur");
            yield return Confront("arthur", "letter");
            yield return Picture("confront_arthur");
            yield return Click("dialogue-leave");
            yield return Talk("elena", new Vector3(4.55f, 0f, 6.1f));
            yield return Picture("talk_elena");
            yield return AskAll("elena");
            yield return Confront("elena", "latch");
            yield return Click("dialogue-leave");

            // notebook
            yield return Tap(Key.Tab);
            yield return Wait(0.4f);
            int entries = 0;
            foreach (var e in GM.Database.evidence) if (Find("entry-" + e.id) != null) entries++;
            Check("notebook lists all eight pieces of evidence", entries == 8, entries.ToString());
            yield return Picture("notebook_evidence");
            yield return Click("tab-1");
            yield return Picture("notebook_testimony");
            yield return Click("tab-2");
            yield return Tap(Key.Tab);
            yield return Wait(0.3f);
            Check("Tab closes the notebook", GM.Mode == GameMode.Explore);

            // remaining deductions
            yield return Tap(Key.B);
            yield return Wait(0.4f);
            yield return Connect("photo", "watch", false);
            yield return Connect("photo", "statement", false);
            yield return Connect("letter", "record", true);
            yield return Connect("photo", "watch", true);
            yield return Connect("photo", "watch", false);
            yield return Picture("board_complete");
            Check("conclusion unlocks after three deductions", FinalDeductionEvaluator.IsUnlocked(GM.Database, GM.State) && Find("board-conclude").enabledInHierarchy);

            // wrong answer first
            yield return Click("board-conclude");
            yield return Wait(0.4f);
            Check("an incomplete answer cannot be submitted", !Find("final-submit").enabledInHierarchy);
            yield return Answer("intruder", "arthur", "watch", "record", "latch");
            yield return Picture("final_wrong");
            yield return Click("final-submit");
            yield return Wait(3f);
            yield return Picture("ending_b_scene");
            yield return Tap(Key.Space);
            yield return WaitMode(GameMode.Ended, 12f);
            Check("wrong reasoning gives ending B", !GM.LastVerdict.correct && GM.LastVerdict.flaws.Count == 2, GM.LastVerdict.flaws.Count + " flaws");
            yield return Wait(0.6f);
            yield return Picture("ending_b");
            yield return Click("ending-reopen");
            yield return WaitMode(GameMode.Explore, 4f);

            // evaluator: every single wrong part must fail
            int slips = 0, tried = 0;
            foreach (var x in GM.Database.explanations)
                foreach (var y in GM.Database.culprits)
                    foreach (var t1 in GM.Database.evidence)
                        foreach (var t2 in GM.Database.evidence)
                            foreach (var t3 in GM.Database.evidence)
                            {
                                var fa = new FinalAnswer { explanation = x.id, culprit = y.id };
                                fa.proofs["time"] = t1.id; fa.proofs["hand"] = t2.id; fa.proofs["inside"] = t3.id;
                                bool should = x.id == "clock" && y.id == "arthur" && (t1.id == "watch" || t1.id == "photo") && t2.id == "ink" && (t3.id == "latch" || t3.id == "cup");
                                tried++;
                                if (FinalDeductionEvaluator.Evaluate(GM.Database, GM.State, fa).correct != should) slips++;
                            }
            Check("every possible conclusion is judged correctly", slips == 0, tried + " combinations");

            // right answer
            yield return Tap(Key.B);
            yield return Wait(0.4f);
            yield return Click("board-conclude");
            yield return Wait(0.4f);
            yield return Answer("clock", "arthur", "photo", "ink", "cup");
            yield return Picture("final_right");
            yield return Click("final-submit");
            for (int i = 0; i < 5 && GM.Mode == GameMode.Cinematic; i++) { yield return Wait(2.6f); yield return Picture("ending_a_scene_" + i); yield return Wait(1.6f); }
            yield return WaitMode(GameMode.Ended, 25f);
            Check("sound reasoning gives ending A", GM.LastVerdict.correct);
            yield return Wait(0.8f);
            yield return Picture("ending_a");
            float fps = frames / Mathf.Max(0.01f, frameSum);
            Note("Frame rate while exploring: average " + fps.ToString("0") + " fps, slowest frame " + (worstFrame * 1000f).ToString("0") + " ms");
            yield return Click("ending-menu");
            for (float t = 0; t < 12f && SceneManager.GetActiveScene().name != GameSession.MenuScene; t += Time.unscaledDeltaTime) yield return null;
            Check("ending returns to the main menu", SceneManager.GetActiveScene().name == GameSession.MenuScene);
            yield return Wait(1f);

            Note("Text that does not fit: " + layout.Count);
            if (arabicRun)
            {
                Check("all visible Arabic text fits", layout.Count == 0, layout.Count + " places");
                Check("every line shown has an Arabic translation", Loc.Missing.Count == 0, string.Join(" | ", Loc.Missing));
            }
            Check("no errors or exceptions were logged", errors == 0, errors + " logged");
            SaveSystem.Delete();
            Note("Clicks: " + clicks + ", of which " + unfocused + " were pressed directly because the window had no focus");
            Note("DONE  " + failures + " failures");
            Debug.Log("AOD playtest finished with " + failures + " failures");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
#endif

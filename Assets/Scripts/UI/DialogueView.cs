using UnityEngine;
using UnityEngine.UIElements;

namespace ArtOfDeduction
{
    /// <summary>Interview screen: questions, answers, and confronting a statement with evidence.</summary>
    public class DialogueView : UIPanel
    {
        readonly Label name, role, body, statement, note;
        readonly VisualElement options, noteBox;
        readonly ScrollView bodyScroll;
        SuspectData suspect;
        int neutralIndex;

        public SuspectData Suspect => suspect;
        public string BodyText => body.text;

        public DialogueView(VisualElement parent, UIManager ui) : base(parent, "dialogue")
        {
            var frame = UIBuild.Box("dialogue__frame", Root);
            var left = UIBuild.Box("dialogue__left", frame);
            var head = UIBuild.Box("dialogue__head", left);
            name = UIBuild.Text("", "dialogue__name", head);
            role = UIBuild.Text("", "dialogue__role", head);
            bodyScroll = UIBuild.Scroll("dialogue__scroll", left);
            body = UIBuild.Text("", "dialogue__body", bodyScroll);
            noteBox = UIBuild.Box("dialogue__note", left);
            note = UIBuild.Text("", "dialogue__note-text", noteBox);
            statement = UIBuild.Text("", "dialogue__statement", left);
            var right = UIBuild.Box("dialogue__right", frame);
            options = UIBuild.Scroll("dialogue__options", right).contentContainer;
            UIBuild.Button("Leave", () => ui.CloseTopPanel(), "btn", right, "dialogue-leave");
        }

        public void Open(SuspectData s)
        {
            suspect = s;
            neutralIndex = 0;
            var st = GameManager.Instance.State;
            name.text = Loc.T(s.displayName);
            role.text = Loc.T(s.role);
            bool first = st.AddStatement(s.id);
            Say(first ? s.introduction : st.HasContradiction(s.id) ? s.afterContradiction : s.returnGreeting);
            statement.text = Loc.F("Statement: \u201C{0}\u201D", Loc.T(s.statement));
            SetNote(first ? Loc.F("Statement noted. If you find evidence against it, confront {0}.", Loc.T(s.displayName)) : null);
            ShowQuestions();
            Show();
        }

        void Say(string text)
        {
            body.text = Loc.T(text);
            bodyScroll.scrollOffset = Vector2.zero;
            body.RemoveFromClassList("dialogue__body--in");
            body.schedule.Execute(() => body.AddToClassList("dialogue__body--in")).ExecuteLater(20);
        }

        void SetNote(string text)
        {
            noteBox.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
            note.text = Loc.T(text) ?? "";
        }

        void ShowQuestions()
        {
            options.Clear();
            var gm = GameManager.Instance;
            for (int i = 0; i < suspect.questions.Length; i++)
            {
                var q = suspect.questions[i];
                bool unlocked = string.IsNullOrEmpty(q.requiredEvidence) || gm.State.HasEvidence(q.requiredEvidence);
                if (!unlocked)
                {
                    UIBuild.Text("A further question will come with more evidence", "option option--locked", options);
                    continue;
                }
                int n = i;
                bool asked = gm.State.HasAsked(GameState.QuestionKey(suspect, i));
                UIBuild.Button(q.prompt, () => Ask(n), asked ? "option option--asked" : "option", options, "question-" + i);
            }
            if (gm.State.HasContradiction(suspect.id)) return;
            var c = UIBuild.Button("Confront with evidence", ShowEvidence, "option option--confront", options, "dialogue-confront");
            c.SetEnabled(gm.State.EvidenceCount > 0);
        }

        void Ask(int index)
        {
            var q = suspect.questions[index];
            var st = GameManager.Instance.State;
            Say(q.response);
            bool fresh = st.AddAsked(GameState.QuestionKey(suspect, index));
            if (!string.IsNullOrEmpty(q.setsFlag) && st.SetFlag(q.setsFlag)) SetNote(q.notebookLine);
            else SetNote(fresh && !string.IsNullOrEmpty(q.notebookLine) ? Loc.F("Noted: {0}", Loc.T(q.notebookLine)) : null);
            ShowQuestions();
        }

        void ShowEvidence()
        {
            options.Clear();
            UIBuild.Text("Which exhibit contradicts the statement?", "options__title", options);
            var gm = GameManager.Instance;
            foreach (var e in gm.Database.evidence)
            {
                if (!gm.State.HasEvidence(e.id)) continue;
                string id = e.id;
                var b = UIBuild.Button("", () => Confront(id), "option option--exhibit", options, "confront-" + id);
                UIBuild.Image(e.thumbnail, "option__thumb", b);
                UIBuild.Text(e.displayName, "option__label", b);
            }
            UIBuild.Button("Back to questions", ShowQuestions, "option option--asked", options, "confront-back");
        }

        void Confront(string evidenceId)
        {
            var gm = GameManager.Instance;
            if (evidenceId == suspect.contradictingEvidence)
            {
                AudioManager.Play(Sfx.Contradiction);
                Say(suspect.contradictionResponse);
                gm.State.AddContradiction(suspect.id);
                SetNote(Loc.F("Contradiction exposed. {0}", Loc.T(suspect.revelation)));
                ShowQuestions();
                return;
            }
            string[] n = suspect.neutralResponses;
            Say(n.Length == 0 ? "I don't see what that has to do with me." : n[neutralIndex++ % n.Length]);
            SetNote(null);
        }
    }
}

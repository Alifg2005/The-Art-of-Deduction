using UnityEngine.UIElements;

namespace ArtOfDeduction
{
    /// <summary>Two plain reading screens: how to play, and the credits.</summary>
    public class InfoView : UIPanel
    {
        static readonly string[,] Keys =
        {
            { "W A S D", "Walk" }, { "Mouse", "Look around" }, { "Shift", "Walk faster" }, { "E", "Use, read, open, talk" },
            { "Tab", "Notebook" }, { "B", "Deduction board" }, { "Esc", "Pause, or close a screen" }, { "Space", "Skip a scene" }
        };

        readonly Label title;
        readonly VisualElement body;

        public InfoView(VisualElement parent) : base(parent, "dim info")
        {
            var frame = UIBuild.Box("settings__frame info__frame", Root);
            title = UIBuild.Text("", "head-title head-title--big", frame);
            body = UIBuild.Scroll("info__body", frame).contentContainer;
            var row = UIBuild.Box("row row--end", frame);
            UIBuild.Button("Done", Hide, "btn btn--seal", row, "info-done");
        }

        public void OpenControls()
        {
            title.text = Loc.T("How to play");
            body.Clear();
            for (int i = 0; i < Keys.GetLength(0); i++)
            {
                var row = UIBuild.Box("info__row", body);
                UIBuild.Text(Keys[i, 0], "info__key", row);
                UIBuild.Text(Keys[i, 1], "info__text", row);
            }
            Heading("Solving the case");
            Line("Search the hall and the study. Take a close look at anything that seems out of place, and add it to your notebook.");
            Line("Talk to everyone. If an exhibit contradicts what they told you, confront them with it.");
            Line("On the deduction board, connect two exhibits that change each other's meaning. Three deductions let you present a conclusion.");
            Line("The game saves by itself.");
            Show();
        }

        public void OpenCredits()
        {
            title.text = Loc.T("Credits");
            body.Clear();
            Line("The Art of Deduction\nCase 001: The Missing Hour");
            Heading("Developer / Project Creator: ali.stacktrace");
            Heading("Made for this game");
            Line("Story, dialogue, code, rooms, furniture, textures, sound effects and music.");
            Line("Created with extensive use of generative AI: Claude by Anthropic.");
            Heading("Characters");
            Line("Built on the MakeHuman base mesh and targets, released under CC0 1.0.");
            Heading("Typefaces");
            Line("IM Fell DW Pica and EB Garamond, SIL Open Font License 1.1. Special Elite and Homemade Apple, Apache License 2.0.");
            Heading("Engine");
            Line("Made with Unity.");
            Line("The full licence texts are in the file Credits and Licences.txt, next to the game.");
            Show();
        }

        void Heading(string t) => UIBuild.Text(t, "info__heading", body);
        void Line(string t) => UIBuild.Text(t, "info__line", body);
    }
}

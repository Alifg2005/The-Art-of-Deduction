using UnityEngine.UIElements;

namespace ArtOfDeduction
{
    public class PauseView : UIPanel
    {
        public PauseView(VisualElement parent, UIManager ui) : base(parent, "dim pause")
        {
            var box = UIBuild.Box("menu-box", Root);
            UIBuild.Text("Paused", "head-title head-title--big", box);
            UIBuild.Button("Resume", ui.Resume, "menu-btn", box, "pause-resume");
            UIBuild.Button("Notebook", () => { ui.Resume(); ui.OpenNotebook(); }, "menu-btn", box, "pause-notebook");
            UIBuild.Button("How to play", ui.OpenControls, "menu-btn", box, "pause-controls");
            UIBuild.Button("Settings", ui.OpenSettings, "menu-btn", box, "pause-settings");
            UIBuild.Button("Save and return to menu", () => GameManager.Instance.ReturnToMenu(), "menu-btn", box, "pause-menu");
        }
    }
}

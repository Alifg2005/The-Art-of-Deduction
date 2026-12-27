using UnityEngine;
using UnityEngine.InputSystem;

namespace ArtOfDeduction
{
    /// <summary>All gameplay controls, on Unity's Input System only.</summary>
    public class GameInput
    {
        static GameInput shared;
        public static GameInput Shared => shared ?? (shared = new GameInput());

        readonly InputAction move, look, run, interact, pause, notebook, board, skip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetOnPlay() { shared = null; }

        GameInput()
        {
            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            look = new InputAction("Look", InputActionType.PassThrough, "<Mouse>/delta");
            run = new InputAction("Run", InputActionType.Button, "<Keyboard>/shift");
            interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
            pause = new InputAction("Pause", InputActionType.Button, "<Keyboard>/escape");
            notebook = new InputAction("Notebook", InputActionType.Button, "<Keyboard>/tab");
            board = new InputAction("Board", InputActionType.Button, "<Keyboard>/b");
            skip = new InputAction("Skip", InputActionType.Button, "<Keyboard>/space");
            foreach (var a in new[] { move, look, run, interact, pause, notebook, board, skip }) a.Enable();
        }

        public Vector2 Move => move.ReadValue<Vector2>();
        public Vector2 Look => look.ReadValue<Vector2>();
        public bool Run => run.IsPressed();
        public bool Interact => interact.WasPressedThisFrame();
        public bool Pause => pause.WasPressedThisFrame();
        public bool Notebook => notebook.WasPressedThisFrame();
        public bool Board => board.WasPressedThisFrame();
        public bool Skip => skip.WasPressedThisFrame();
    }
}

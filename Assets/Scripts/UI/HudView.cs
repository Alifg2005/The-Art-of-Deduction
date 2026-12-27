using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace ArtOfDeduction
{
    /// <summary>Crosshair, prompt, objective, remarks, notices, and the cinema overlay.</summary>
    public class HudView
    {
        readonly MonoBehaviour runner;
        readonly VisualElement hud, crosshair, prompt, thought, toast, fade, barTop, barBottom;
        readonly Label promptText, objective, thoughtText, toastTitle, toastText, caption, card, skipHint;
        Coroutine thoughtRoutine, toastRoutine, fadeRoutine;
        string currentPrompt;

        public string PromptText => currentPrompt;
        public string ThoughtText => thoughtText.text;

        public HudView(VisualElement root, MonoBehaviour runner)
        {
            this.runner = runner;
            hud = UIBuild.Box("hud", root);
            hud.pickingMode = PickingMode.Ignore;
            crosshair = UIBuild.Box("crosshair", hud);
            prompt = UIBuild.Box("prompt", hud);
            UIBuild.Text("E", "prompt__key", prompt);
            promptText = UIBuild.Text("", "prompt__text", prompt);
            var obj = UIBuild.Box("objective", hud);
            UIBuild.Text("Objective", "objective__label", obj);
            objective = UIBuild.Text("", "objective__text", obj);
            var keys = UIBuild.Box("keys", hud);
            UIBuild.Text("[Tab]  Notebook", "keys__item", keys);
            UIBuild.Text("[B]  Deduction board", "keys__item", keys);
            UIBuild.Text("[Esc]  Pause", "keys__item", keys);

            thought = UIBuild.Box("thought", root);
            thoughtText = UIBuild.Text("", "thought__text", thought);
            toast = UIBuild.Box("toast", root);
            toastTitle = UIBuild.Text("", "toast__title", toast);
            toastText = UIBuild.Text("", "toast__text", toast);

            fade = UIBuild.Box("fade", root);
            barTop = UIBuild.Box("bar bar--top", root);
            barBottom = UIBuild.Box("bar bar--bottom", root);
            caption = UIBuild.Text("", "caption", root);
            card = UIBuild.Text("", "card", root);
            skipHint = UIBuild.Text("[Space]  Skip", "skip", root);
            foreach (var e in new VisualElement[] { crosshair, prompt, obj, keys, thought, toast, fade, barTop, barBottom }) e.pickingMode = PickingMode.Ignore;
            EndCinema();
            SetPrompt(null);
            SetExploring(false);
        }

        public void SetExploring(bool on)
        {
            hud.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (on) return;
            SetPrompt(null);
            thought.RemoveFromClassList("thought--on");
        }

        public void SetPrompt(string text)
        {
            if (text == currentPrompt) return;
            currentPrompt = text;
            bool on = !string.IsNullOrEmpty(text);
            prompt.EnableInClassList("prompt--on", on);
            crosshair.EnableInClassList("crosshair--on", on);
            if (on) promptText.text = text;
        }

        public void SetObjective(string text) { objective.text = Loc.T(text); }

        public void ShowThought(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            text = Loc.T(text);
            thoughtText.text = text;
            Restart(ref thoughtRoutine, HoldClass(thought, "thought--on", Mathf.Clamp(text.Length * 0.055f, 3f, 9f)));
        }

        public void Toast(string title, string text, float seconds = 4.2f)
        {
            toastTitle.text = Loc.T(title);
            toastText.text = Loc.T(text);
            Restart(ref toastRoutine, HoldClass(toast, "toast--on", seconds));
        }

        IEnumerator HoldClass(VisualElement e, string cls, float seconds)
        {
            e.AddToClassList(cls);
            yield return new WaitForSecondsRealtime(seconds);
            e.RemoveFromClassList(cls);
        }

        void Restart(ref Coroutine slot, IEnumerator routine)
        {
            if (slot != null) runner.StopCoroutine(slot);
            slot = runner.StartCoroutine(routine);
        }

        // ---- cinema

        public void BeginCinema()
        {
            thought.RemoveFromClassList("thought--on");
            foreach (var e in new VisualElement[] { barTop, barBottom, skipHint }) e.style.display = DisplayStyle.Flex;
        }

        public void EndCinema()
        {
            foreach (var e in new VisualElement[] { barTop, barBottom, skipHint }) e.style.display = DisplayStyle.None;
            SetCaption(null);
            SetCard(null);
        }

        public void SetCaption(string text) => SetOptional(caption, text);
        public void SetCard(string text) => SetOptional(card, text);

        static void SetOptional(Label l, string text)
        {
            l.text = Loc.T(text) ?? "";
            l.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        public void SetFade(float a)
        {
            if (fadeRoutine != null) { runner.StopCoroutine(fadeRoutine); fadeRoutine = null; }
            ApplyFade(a);
        }

        void ApplyFade(float a)
        {
            fade.style.opacity = a;
            fade.style.display = a <= 0.001f ? DisplayStyle.None : DisplayStyle.Flex;
        }

        public void FadeFromBlack(float seconds) => Restart(ref fadeRoutine, FadeTo(1f, 0f, seconds));

        IEnumerator FadeTo(float from, float to, float seconds)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
            {
                ApplyFade(Mathf.Lerp(from, to, t));
                yield return null;
            }
            ApplyFade(to);
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace ArtOfDeduction
{
    /// <summary>Small helpers so every screen is built the same way. Text and buttons are translated here.</summary>
    public static class UIBuild
    {
        public static VisualElement Box(string classes, VisualElement parent = null)
        {
            var e = new VisualElement();
            AddClasses(e, classes);
            parent?.Add(e);
            return e;
        }

        public static Label Text(string text, string classes, VisualElement parent = null)
        {
            var l = new Label(Loc.T(text)) { pickingMode = PickingMode.Ignore };
            AddClasses(l, classes);
            parent?.Add(l);
            return l;
        }

        public static Button Button(string text, Action onClick, string classes = "btn", VisualElement parent = null, string name = null)
        {
            var b = new Button { text = Loc.T(text), focusable = false, name = name };
            b.RemoveFromClassList("unity-button");
            b.RemoveFromClassList("unity-text-element");
            AddClasses(b, classes);
            b.clicked += () => { AudioManager.Play(Sfx.UiClick); onClick?.Invoke(); };
            b.RegisterCallback<PointerEnterEvent>(_ => { if (b.enabledSelf) AudioManager.Play(Sfx.UiHover); });
            parent?.Add(b);
            return b;
        }

        public static VisualElement Image(Texture2D texture, string classes, VisualElement parent = null)
        {
            var e = Box(classes, parent);
            e.pickingMode = PickingMode.Ignore;
            if (texture != null) e.style.backgroundImage = new StyleBackground(texture);
            return e;
        }

        public static ScrollView Scroll(string classes, VisualElement parent = null)
        {
            var s = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, mouseWheelScrollSize = 60f };
            AddClasses(s, classes);
            parent?.Add(s);
            return s;
        }

        public static void AddClasses(VisualElement e, string classes)
        {
            foreach (var c in classes.Split(' ')) if (c.Length > 0) e.AddToClassList(c);
        }
    }

    /// <summary>A full screen layer that fades in and out.</summary>
    public abstract class UIPanel
    {
        public VisualElement Root { get; }
        public bool IsOpen { get; private set; }

        protected UIPanel(VisualElement parent, string classes)
        {
            Root = UIBuild.Box("panel " + classes, parent);
            Root.style.display = DisplayStyle.None;
        }

        public void Show()
        {
            if (IsOpen) return;
            IsOpen = true;
            Root.BringToFront();
            Root.style.display = DisplayStyle.Flex;
            // The class goes on one tick later, otherwise there is nothing to transition from.
            Root.schedule.Execute(() => { if (IsOpen) Root.AddToClassList("panel--open"); }).ExecuteLater(16);
        }

        /// <summary>Skips what is left of the closing fade.</summary>
        public void Snap() { if (!IsOpen) Root.style.display = DisplayStyle.None; }

        public virtual void Hide()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Root.RemoveFromClassList("panel--open");
            Root.schedule.Execute(() => { if (!IsOpen) Root.style.display = DisplayStyle.None; }).ExecuteLater(200);
        }
    }
}

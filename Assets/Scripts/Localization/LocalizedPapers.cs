using System.Collections.Generic;
using UnityEngine;

namespace ArtOfDeduction
{
    /// <summary>
    /// The statement, the letter, the register and the archive labels have writing painted on them.
    /// In Arabic they get an Arabic picture. The materials themselves are never changed.
    /// </summary>
    public static class LocalizedPapers
    {
        static readonly string[] Names = { "Statement", "Letter", "Register", "Label" };
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        static readonly List<Material> Materials = new List<Material>();

        /// <summary>Updates every paper in the loaded scene.</summary>
        public static void RefreshScene()
        {
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Refresh(r);
        }

        public static void Refresh(GameObject model)
        {
            foreach (var r in model.GetComponentsInChildren<Renderer>(true)) Refresh(r);
        }

        static void Refresh(Renderer r)
        {
            r.GetSharedMaterials(Materials);
            for (int i = 0; i < Materials.Count; i++)
            {
                var m = Materials[i];
                if (m == null || !m.HasProperty(BaseMap)) continue;
                var picture = m.GetTexture(BaseMap);
                if (picture == null || System.Array.IndexOf(Names, picture.name) < 0) continue;
                var translated = Loc.IsArabic ? Resources.Load<Texture2D>("Localization/" + picture.name + "_ar") : null;
                if (translated == null) { r.SetPropertyBlock(null, i); continue; }
                var block = new MaterialPropertyBlock();
                block.SetTexture(BaseMap, translated);
                r.SetPropertyBlock(block, i);
            }
        }
    }
}

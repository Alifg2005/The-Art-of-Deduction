using System.IO;
using UnityEditor;
using UnityEngine;

namespace ArtOfDeduction.EditorTools
{
    /// <summary>Copies a finished build, the documents and the source archive into Release/. Refuses to run without a real EXE.</summary>
    public static class ReleasePackager
    {
        [MenuItem("Deduction/6. Prepare Release Folder")]
        public static void Run()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            string build = Path.Combine(root, "Builds", "Windows");
            if (!File.Exists(Path.Combine(build, "The Art of Deduction.exe"))) { Debug.LogError("There is no Windows build yet. Run 4. Build Windows first."); return; }
            string release = Path.Combine(root, "Release"), game = Path.Combine(release, "Windows");
            foreach (var file in Directory.GetFiles(build, "*", SearchOption.AllDirectories))
            {
                string rel = file.Substring(build.Length + 1);
                if (rel.Contains("DoNotShip") || rel.Contains("BackUpThisFolder")) continue;
                string to = Path.Combine(game, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(to));
                File.Copy(file, to, true);
            }
            foreach (var name in new[] { "README.md", "RELEASE_NOTES.md", "QA_REPORT.md" }) File.Copy(Path.Combine(root, name), Path.Combine(release, name), true);
            if (!EditorApplication.ExecuteMenuItem("Deduction/Dev/Back Up Project")) { Debug.LogError("The source archive could not be made."); return; }
            string zip = File.ReadAllLines(Path.Combine(root, "Logs", "aod_backup.txt"))[0];
            Directory.CreateDirectory(Path.Combine(release, "Source"));
            File.Copy(zip, Path.Combine(release, "Source", "THE_ART_OF_DEDUCTION_Unity_Project.zip"), true);
            Debug.Log("AOD release folder prepared: " + release);
        }
    }
}

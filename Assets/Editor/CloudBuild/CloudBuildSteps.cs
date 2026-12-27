using System.IO;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ArtOfDeduction.EditorTools
{
    /// <summary>Puts the credits and licence texts next to the finished game, as the in-game Credits screen says.</summary>
    public class CloudBuildSteps : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            const string credits = "Assets/Credits and Licences.txt";
            string output = report.summary.outputPath;
            string folder = Directory.Exists(output) ? output : Path.GetDirectoryName(output);
            if (File.Exists(credits) && !string.IsNullOrEmpty(folder)) File.Copy(credits, Path.Combine(folder, "Credits and Licences.txt"), true);
            Debug.Log("Build steps done for " + report.summary.platform + " in " + folder);
        }
    }
}

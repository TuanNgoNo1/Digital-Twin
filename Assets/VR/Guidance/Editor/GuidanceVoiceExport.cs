using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;

namespace PDTwin.Guidance.Editor
{
    public static class GuidanceVoiceExport
    {
        public const string OutputPath = "Assets/VR/Guidance/Documentation/GuidanceVoice.csv";

        [MenuItem("Tools/Digital Twin/Guidance/Export active guidance voice CSV")]
        public static void Export()
        {
            var rows = AssetDatabase.FindAssets("t:GuidanceContent", new[] { "Assets/VR/Guidance/Resources/Guidance" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path, StringComparer.Ordinal)
                .Select(path => new { path, content = AssetDatabase.LoadAssetAtPath<GuidanceContent>(path) })
                .Where(row => row.content.mode == GuidanceMode.Introduction && Phase(row.path) != null)
                .ToArray();
            if (rows.Any(row => string.IsNullOrWhiteSpace(row.content.id)) ||
                rows.Select(row => row.content.id).Distinct().Count() != rows.Length)
                throw new InvalidOperationException("Guidance voice IDs must be non-empty and unique.");
            var csv = new StringBuilder("Content ID,Title,Spoken content,Trigger phase,Proposed audio file,Source asset\r\n");
            foreach (var row in rows)
                csv.AppendLine(string.Join(",", new[] { row.content.id, row.content.title, row.content.body,
                    Phase(row.path), row.content.id + ".wav", row.path }.Select(Quote)));
            File.WriteAllText(OutputPath, csv.ToString(), new UTF8Encoding(true));
            AssetDatabase.ImportAsset(OutputPath);
        }

        static string Quote(string text) => "\"" + (text ?? "").Replace("\"", "\"\"") + "\"";
        static string Phase(string path)
        {
            if (path.Contains("/Onboarding/")) return "T2.1 – controller tutorial";
            if (path.Contains("/WiringDemo/")) return path.EndsWith("/Retry.asset", StringComparison.Ordinal)
                ? "T2.2 – wrong demo socket (conditional)" : "T2.2 – wiring demo / practice introduction";
            if (path.Contains("/T3/")) return "T3 – first entry to step 1";
            if (path.Contains("/T4/")) return "T4 – first entry to step 4";
            // Legacy T1 examples and the return navigation screen are not spoken tutorials.
            return null;
        }
    }
}

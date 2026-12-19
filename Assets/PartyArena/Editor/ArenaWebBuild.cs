using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class ArenaWebBuild
{
    const string Output = "Builds/PartyArena-WebGL.zip";

    [MenuItem("Party Arena/Exportar ZIP para itch.io")]
    public static void Build()
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            throw new BuildFailedException("Instala Web Build Support para esta versão do Unity.");
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            throw new BuildFailedException("Em File > Build Profiles, seleciona Web e usa Switch Platform antes de exportar.");

        var scenes = EditorBuildSettings.scenes
            .Where(s => s.enabled && s.path.StartsWith("Assets/PartyArena/Scenes/", StringComparison.Ordinal))
            .Select(s => s.path).ToArray();
        if (scenes.Length < 3 || Path.GetFileNameWithoutExtension(scenes[0]) != "Hub" || scenes.Any(p => !File.Exists(p)))
            throw new BuildFailedException("Verifica a lista de cenas do Party Arena. O Hub tem de ser a primeira cena.");

        // Pasta nova para impedir que ficheiros de builds anteriores entrem no ZIP.
        string folder = "Builds/Web-" + Guid.NewGuid().ToString("N");
        Directory.CreateDirectory(folder);
        var compression = PlayerSettings.WebGL.compressionFormat;
        try
        {
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = folder,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("A compilação Web falhou. Consulta a consola do Unity.");

            Pack(folder, Output);
            Debug.Log("ZIP pronto para o itch.io em " + Path.GetFullPath(Output));
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(Output);
        }
        finally
        {
            PlayerSettings.WebGL.compressionFormat = compression;
        }
    }

    internal static void Pack(string folder, string output)
    {
        string build = Path.Combine(folder, "Build");
        if (!File.Exists(Path.Combine(folder, "index.html")) || !Directory.Exists(build) ||
            new[] { "*.loader.js", "*.framework.js", "*.data", "*.wasm" }
                .Any(pattern => !Directory.EnumerateFiles(build, pattern).Any()))
            throw new InvalidDataException("A exportação Web está incompleta.");

        string temp = Path.Combine(folder, "upload.zip");
        using (var zip = ZipFile.Open(temp, ZipArchiveMode.Create))
        {
            zip.CreateEntryFromFile(Path.Combine(folder, "index.html"), "index.html");
            foreach (string name in new[] { "Build", "TemplateData", "StreamingAssets" })
            {
                string path = Path.Combine(folder, name);
                if (!Directory.Exists(path)) continue;
                foreach (string file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                    zip.CreateEntryFromFile(file, file.Substring(folder.Length + 1).Replace('\\', '/'));
            }
        }
        if (File.Exists(output)) File.Replace(temp, output, null);
        else File.Move(temp, output);
    }
}

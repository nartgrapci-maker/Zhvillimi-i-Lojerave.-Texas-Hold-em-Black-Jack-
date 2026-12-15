#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Turns the demo into a normal app (an .exe, a Mac app or a Linux program) at your screen's full resolution.
/// Menu: Demo > ... . The game builds everything at runtime, so the only things a build needs are one scene and the
/// shaders the game looks up by name (Shader.Find), which Unity would otherwise leave out of the build.
/// From the command line: Unity -batchmode -quit -projectPath . -executeMethod BuildDemo.BuildWindows
/// </summary>
public static class BuildDemo
{
    const string SceneFolder = "Assets/Scenes";
    const string ScenePath = "Assets/Scenes/Demo.unity";
    const string AppName = "Poker dhe Blackjack";

    static readonly string[] ShaderNames =
    {
        "Universal Render Pipeline/Lit", "Universal Render Pipeline/Simple Lit", "Universal Render Pipeline/Unlit",
        "Standard", "HDRP/Lit", "Sprites/Default", "Unlit/Color", "UI/Default"
    };

    [MenuItem("Demo/Ndërto aplikacionin për Windows (.exe)")]
    public static void BuildWindows() { Build(BuildTarget.StandaloneWindows64, "Windows", AppName + ".exe"); }

    [MenuItem("Demo/Ndërto aplikacionin për Mac")]
    public static void BuildMac() { Build(BuildTarget.StandaloneOSX, "Mac", AppName + ".app"); }

    [MenuItem("Demo/Ndërto aplikacionin për Linux")]
    public static void BuildLinux() { Build(BuildTarget.StandaloneLinux64, "Linux", "PokerDemo.x86_64"); }

    /// <summary>
    /// For a browser, to put on a free static host (GitHub Pages, itch.io): Builds/WebGL/index.html + Build/ + TemplateData.
    /// No threads (they need COOP/COEP headers a static host does not send), Gzip with the decompression fallback
    /// (GitHub Pages does not send Content-Encoding for .gz/.br files, so the loader unpacks them itself), the Albanian
    /// template in Assets/WebGLTemplates/Shqip. Command line: Unity -batchmode -quit -buildTarget WebGL -projectPath . -executeMethod BuildDemo.BuildWebGL
    /// </summary>
    [MenuItem("Demo/Ndërto për shfletues (WebGL)")]
    public static void BuildWebGL()
    {
        PlayerSettings.WebGL.threadsSupport = false;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;              // the second visit loads from the browser's cache
        // Full exceptions: a C# fault shows up in the browser console instead of running on silently. (The missing houses and
        // characters of 2026-12-08 turned out to be lit materials left on Unity's default texture, see Mats.Lit.)
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.FullWithoutStacktrace;
        PlayerSettings.WebGL.template = "PROJECT:Shqip";
        Build(BuildTarget.WebGL, "WebGL", null);
    }

    /// <summary>
    /// The same browser build for finding faults, into Builds/WebGLDiag: a development build (log in the browser console),
    /// full exceptions with stack traces, and strict shader variant matching (a missing variant logs an error and draws
    /// magenta instead of nothing). Not for hosting: it is bigger and slower. The normal settings are put back afterwards.
    /// </summary>
    [MenuItem("Demo/Ndërto për shfletues (diagnostikë)")]
    public static void BuildWebGLDiag()
    {
        bool strict = PlayerSettings.strictShaderVariantMatching;
        PlayerSettings.WebGL.threadsSupport = false;
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = false;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.FullWithStacktrace;
        PlayerSettings.WebGL.template = "PROJECT:Shqip";
        PlayerSettings.strictShaderVariantMatching = true;
        try { Build(BuildTarget.WebGL, "WebGLDiag", null, BuildOptions.Development); }
        finally
        {
            PlayerSettings.strictShaderVariantMatching = strict;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.FullWithoutStacktrace;
            PlayerSettings.WebGL.dataCaching = true;
            AssetDatabase.SaveAssets();
        }
    }

    [MenuItem("Demo/Vetëm përgatit projektin (skena, shader-at, cilësimet)")]
    public static void PrepareOnly()
    {
        Prepare();
        Tell("Projekti u përgatit. Tani mund të përdorësh File > Build Settings, ose menunë Demo për të ndërtuar aplikacionin.");
    }

    static void Build(BuildTarget target, string folder, string fileName, BuildOptions extra = BuildOptions.None)
    {
        // Building for a platform the editor is not on (WebGL right after a Windows build) strips the URP Lit variants the game needs:
        // the build succeeds, but the table, the people and the houses are invisible.
        if (EditorUserBuildSettings.activeBuildTarget != target)
        {
            if (Application.isBatchMode)
            {
                Debug.LogError("[Demo] Editori është te platforma " + EditorUserBuildSettings.activeBuildTarget + ". Shto te komanda: -buildTarget " + target);
                EditorApplication.Exit(1);
                return;
            }
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildPipeline.GetBuildTargetGroup(target), target);
            Tell("Projekti po kalon te platforma " + target + ". Kur të mbarojë, zgjidhe edhe një herë të njëjtën komandë te menuja Demo.");
            return;
        }
        Prepare();
        string dir = Path.Combine("Builds", folder);
        Directory.CreateDirectory(dir);
        var options = new BuildPlayerOptions
        {
            scenes = new[] { ScenePath },
            locationPathName = fileName == null ? dir : Path.Combine(dir, fileName),     // WebGL builds into a folder
            target = target,
            targetGroup = BuildPipeline.GetBuildTargetGroup(target),
            options = extra
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded)
        {
            Tell("Aplikacioni u ndërtua:\n" + options.locationPathName);
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(options.locationPathName);
        }
        else
        {
            Tell("Ndërtimi dështoi (" + report.summary.result + "). Shiko Console. Nëse mungon moduli për këtë platformë, shtoje nga Unity Hub > Installs > Add modules.");
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }

    static void Tell(string message)
    {
        Debug.Log("[Demo] " + message);
        if (!Application.isBatchMode) EditorUtility.DisplayDialog("Demo", message, "Në rregull");
    }

    /// <summary>One scene, the shaders in the build, and window settings for a sharp, resizable full-screen app.</summary>
    static void Prepare()
    {
        // 1. a scene with a camera and a light; the game itself starts from RuntimeInitializeOnLoadMethod
        if (!Directory.Exists(SceneFolder)) AssetDatabase.CreateFolder("Assets", "Scenes");
        if (!File.Exists(ScenePath))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        // 1b. the template materials for clear glass and cut-out card faces (their shader variants must be in the build)
        PropMaterials.Ensure();

        // 2. the shaders the game finds by name must be in the build
        var graphics = AssetDatabase.LoadAssetAtPath<Object>("ProjectSettings/GraphicsSettings.asset");
        if (graphics != null)
        {
            var so = new SerializedObject(graphics);
            SerializedProperty list = so.FindProperty("m_AlwaysIncludedShaders");
            if (list != null)
            {
                foreach (string name in ShaderNames)
                {
                    Shader s = Shader.Find(name);
                    if (s == null) continue;
                    bool there = false;
                    for (int i = 0; i < list.arraySize; i++)
                        if (list.GetArrayElementAtIndex(i).objectReferenceValue == s) { there = true; break; }
                    if (there) continue;
                    list.InsertArrayElementAtIndex(list.arraySize);
                    list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = s;
                }
                so.ApplyModifiedProperties();
            }
        }

        // 3. window: starts borderless full screen at the monitor's own resolution, can be resized, keeps running when unfocused
        PlayerSettings.productName = AppName;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = true;

        AssetDatabase.SaveAssets();
    }
}
#endif

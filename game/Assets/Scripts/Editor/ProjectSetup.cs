using System;
using System.IO;
using Ink.UnityIntegration;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace PixelVN.EditorTools
{
    /// <summary>
    /// 프로젝트를 처음 열었을 때 필요한 것을 만든다: 픽셀 폰트 에셋, 메인 장면, 원고 확인.
    /// 메뉴 "PixelVN/프로젝트 준비"로 언제든 다시 돌릴 수 있고, 이미 있는 것은 건드리지 않는다.
    /// </summary>
    public static class ProjectSetup
    {
        // 본문 글꼴: 물마루 12px (한글 전부 + 일본어 가나, OFL 1.1). 2026-11-30 사용자 선택 (퓨전 픽셀 볼드에서 바꿈)
        public const string FontTtfPath = "Assets/Fonts/Mulmaru/Mulmaru.ttf";
        public const string FontAssetPath = "Assets/Resources/Fonts/Mulmaru12.asset";
        public const string ScenePath = "Assets/Scenes/Main.unity";
        public const string StoryPath = "Assets/Resources/Story/main.ink";
        public const string WordsPath = "Assets/Resources/Story/words.json";
        public const string ItemsPath = "Assets/Resources/Story/items.json";

        [MenuItem("PixelVN/프로젝트 준비 (폰트, 장면)")]
        public static void Run()
        {
            AssetDatabase.Refresh();
            var font = EnsureFont();
            ExportFlowChoices();
            CheckStory();
            EnsureScene(font);
            AssetDatabase.SaveAssets();
            Debug.Log("[PixelVN] 프로젝트 준비 끝. Assets/Scenes/Main.unity 를 열고 재생하세요.");
        }

        /// <summary>명령줄에서: Unity -batchmode -executeMethod PixelVN.EditorTools.ProjectSetup.RunBatch</summary>
        public static void RunBatch()
        {
            try
            {
                Run();
                bool storyOk = CheckStory();
                PreviewCapture.CaptureAll();
                EditorApplication.Exit(storyOk ? 0 : 2);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public const string FlowChoicesPath = "Assets/Resources/Story/flow_choices.json";

        /// <summary>흐름 지도에 띄울 선택지 문구를 원고에서 뽑아 둔다 (FlowChoices). 원고를 고칠 때마다 다시 만든다.</summary>
        public static void ExportFlowChoices()
        {
            var all = new System.Collections.Generic.List<FlowChoicePoint>();
            foreach (var f in Directory.GetFiles("Assets/Resources/Story", "*.ink"))
                all.AddRange(FlowChoices.Parse(File.ReadAllText(f)));
            string json = FlowChoices.ToJson(all);
            string old = File.Exists(FlowChoicesPath) ? File.ReadAllText(FlowChoicesPath) : null;
            if (old != json)
            {
                File.WriteAllText(FlowChoicesPath, json);
                AssetDatabase.ImportAsset(FlowChoicesPath);
            }
            FlowChoices.Use(all);
            FlowGraph.Rebuild();
            Debug.Log("[PixelVN] 흐름 지도 선택지: " + all.Count + "무리");
        }

        /// <summary>Galmuri를 픽셀이 뭉개지지 않는 TextMeshPro 폰트로 만든다 (기준 크기 그대로, 점 필터).</summary>
        public static TMP_FontAsset EnsureFont()
        {
            // Galmuri14는 15px 기준, Galmuri11은 12px 기준이다. 화면 프로필(Ui.cs)이 둘 중 하나를 쓴다
            EnsureFontAsset("Assets/Fonts/Galmuri/Galmuri14.ttf", "Assets/Resources/Fonts/Galmuri14.asset", 15);
            var galmuri = EnsureFontAsset("Assets/Fonts/Galmuri/Galmuri11.ttf", "Assets/Resources/Fonts/Galmuri11.asset", 12);
            var main = EnsureFontAsset(FontTtfPath, FontAssetPath, 12);
            // 본문 글꼴에 없는 글자는 갈무리11로 보충한다
            if (main.fallbackFontAssetTable == null) main.fallbackFontAssetTable = new System.Collections.Generic.List<TMP_FontAsset>();
            if (!main.fallbackFontAssetTable.Contains(galmuri)) { main.fallbackFontAssetTable.Add(galmuri); EditorUtility.SetDirty(main); }
            return main;
        }

        static TMP_FontAsset EnsureFontAsset(string ttfPath, string assetPath, int pixelSize)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (existing != null) return existing;

            var ttf = AssetDatabase.LoadAssetAtPath<Font>(ttfPath);
            if (ttf == null) throw new FileNotFoundException("폰트 파일이 없습니다: " + ttfPath);

            var asset = TMP_FontAsset.CreateFontAsset(ttf, pixelSize, 2, GlyphRenderMode.RASTER_HINTED, 1024, 1024,
                AtlasPopulationMode.Dynamic, true);
            if (asset == null) throw new InvalidOperationException("폰트 에셋을 만들지 못했습니다: " + ttfPath);

            Directory.CreateDirectory(Path.GetDirectoryName(assetPath));
            string name = Path.GetFileNameWithoutExtension(assetPath);
            asset.name = name;
            AssetDatabase.CreateAsset(asset, assetPath);
            asset.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            var atlas = asset.atlasTextures[0];
            atlas.name = name + " Atlas";
            atlas.filterMode = FilterMode.Point;
            AssetDatabase.AddObjectToAsset(atlas, asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log("[PixelVN] 폰트 에셋을 만들었습니다: " + assetPath);
            return asset;
        }

        public static void EnsureScene(TMP_FontAsset font)
        {
            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 135f / 100f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                camGo.transform.position = new Vector3(0, 0, -10);
                camGo.AddComponent<AudioListener>();

                var gameGo = new GameObject("Game");
                var game = gameGo.AddComponent<Game>();
                AssignAssets(game, font);

                Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
                EditorSceneManager.SaveScene(scene, ScenePath);
                Debug.Log("[PixelVN] 장면을 만들었습니다: " + ScenePath);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        public static void AssignAssets(Game game, TMP_FontAsset font)
        {
            game.font = font;
            game.storyFile = AssetDatabase.LoadAssetAtPath<InkFile>(StoryPath);
            game.wordsJson = AssetDatabase.LoadAssetAtPath<TextAsset>(WordsPath);
            game.itemsJson = AssetDatabase.LoadAssetAtPath<TextAsset>(ItemsPath);
        }

        /// <summary>
        /// main.ink가 "마스터 파일"로 표시돼 있지 않으면 표시하고 다시 가져온다.
        /// Ink 패키지는 이것을 에디터가 한가할 때 알아서 하는데, 배치 모드에서는 그 순간이 오기 전에 끝날 수 있다.
        /// </summary>
        static void EnsureStoryCompiled()
        {
            var importer = AssetImporter.GetAtPath(StoryPath) as InkImporter;
            if (importer == null) return;
            var ink = AssetDatabase.LoadAssetAtPath<InkFile>(StoryPath);
            if (importer.IsMasterFile && ink != null && ink.isCompiled) return;
            var so = new SerializedObject(importer);
            so.FindProperty("isMasterFile").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            importer.SaveAndReimport();
        }

        /// <summary>원고가 오류 없이 컴파일됐는지 본다.</summary>
        public static bool CheckStory()
        {
            EnsureStoryCompiled();
            var ink = AssetDatabase.LoadAssetAtPath<InkFile>(StoryPath);
            if (ink == null)
            {
                Debug.LogError("[PixelVN] 원고를 찾지 못했습니다: " + StoryPath);
                return false;
            }
            if (!ink.isCompiled || ink.hasErrors || ink.hasUnhandledCompileErrors)
            {
                Debug.LogError("[PixelVN] 원고에 Ink 오류가 있습니다. 콘솔의 Ink Error 줄을 확인하세요: " + StoryPath);
                foreach (var e in ink.errors) Debug.LogError("  " + e.relativeFilePath + ":" + e.lineNumber + "  " + e.content);
                return false;
            }
            Debug.Log("[PixelVN] 원고 컴파일 확인: " + StoryPath + " (" + ink.storyJson.Length + "자)");
            return true;
        }
    }
}

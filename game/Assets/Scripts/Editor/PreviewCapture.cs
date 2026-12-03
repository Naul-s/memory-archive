using System.IO;
using PixelVN.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace PixelVN.EditorTools
{
    /// <summary>
    /// 게임을 재생하지 않고 화면을 그림 파일로 뽑는다 (records/unity/).
    /// 화면을 손본 뒤 결과를 바로 확인하거나, 변경 전후를 비교할 때 쓴다.
    /// 그림은 항상 1920×1080으로 뽑는다 (FHD 모니터에서 보이는 모습 그대로).
    /// </summary>
    public static class PreviewCapture
    {
        const int OutW = 1920, OutH = 1080;

        public static string OutputRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "../../records/unity"));

        [MenuItem("PixelVN/화면 미리보기 뽑기")]
        public static void CaptureAll()
        {
            var previous = EditorSceneManager.GetActiveScene().path;
            CaptureProfile(ScreenProfile.P640, OutputRoot);                        // 기본
            CaptureProfile(ScreenProfile.P960, Path.Combine(OutputRoot, "alt_960")); // 비교용
            Ui.Apply(ScreenProfile.P640);
            Modal.OpenCount = 0;
            if (!string.IsNullOrEmpty(previous)) EditorSceneManager.OpenScene(previous);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Debug.Log("[PixelVN] 미리보기를 저장했습니다: " + OutputRoot);
        }

        static void CaptureProfile(ScreenProfile profile, string dir)
        {
            // 시스템 시험 장면
            Capture(profile, dir, "01_title", 0, null, "");
            Capture(profile, dir, "06_understand", 20, null, "dev_test");     // 첫날 대사: 한 단어만 남음
            Capture(profile, dir, "07_wordbook", 20, "words", "dev_test");
            Capture(profile, dir, "08_shelf", 9, "shelf", "dev_test");
            Capture(profile, dir, "08b_shelf_story", 9, "shelf_story", "dev_test");
            Capture(profile, dir, "16_log", 30, "log", "ch1_01_lostfound");
            Capture(profile, dir, "17_journal", 9, "journal", "dev_test");
            Capture(profile, dir, "18_people", 6, "people", "y3_04_notebook");
            Capture(profile, dir, "18b_people_yeoreum", 6, "people_yeoreum", "y3_04_notebook");
            Capture(profile, dir, "19_map", 6, "map", "y3_04_notebook");
            Capture(profile, dir, "19b_map_title", 6, "map_title", "y3_04_notebook");
            Capture(profile, dir, "19c_map_ch1", 6, "map_ch1", "y3_04_notebook");
            Capture(profile, dir, "19d_map_route", 6, "map_route", "y3_04_notebook");
            Capture(profile, dir, "20_route_in", 6, "route_choice", "ch2_11_return");      // 2장 끝, 돌아온 사람의 이야기로 (#routein)
            Capture(profile, dir, "21_item_gain", 9, "item_gain", "dev_test");             // 물건 접수 꼬리표와 선반의 빨간 점
            Capture(profile, dir, "11_pause", 9, "pause", "dev_test");
            Capture(profile, dir, "12_settings", 9, "settings", "dev_test");
            Capture(profile, dir, "13_slots", 9, "slots", "dev_test");
            Capture(profile, dir, "14_ribbon", 9, "", "dev_test");
            Capture(profile, dir, "15_chapter", 9, "chapter", "dev_test");
            Capture(profile, dir, "09_give", 12, "choices", "dev_test");      // 건네주기 창
            Capture(profile, dir, "10_choice", 16, "choices", "dev_test");    // 일반 선택지
            Capture(profile, dir, "10b_fork", -1, "choices", "dev_fork");     // 갈림길 띠
            // 본편 1장
            Capture(profile, dir, "ch1_01_ledger", 24, "ledger", "ch1_01_lostfound");       // 장부에 이름을 적는 화면
            Capture(profile, dir, "ch1_01_ledger_done", 24, "ledger_done", "ch1_01_lostfound"); // 적은 이름이 번진 뒤
            Capture(profile, dir, "ch1_02_seat", 22, null, "ch1_02_arrival");              // "여기, 사람…… 있어요."
            Capture(profile, dir, "ch1_03_give", 13, "choices", "ch1_03_wordbook");
            Capture(profile, dir, "ch1_04_track", 22, null, "ch1_04_track");
            Capture(profile, dir, "ch1_05_snackbar", 12, null, "ch1_05_snackbar");
            Capture(profile, dir, "ch1_06_ledger", 14, null, "ch1_06_handover");
            Capture(profile, dir, "ch1_08_three", 20, null, "ch1_08_shelter");
            Capture(profile, dir, "ch1_08_seat", 42, "choices", "ch1_08_shelter");
            Capture(profile, dir, "ch1_09_notice", 14, null, "ch1_09_notice");
            Capture(profile, dir, "ch2_03_exchange", 18, null, "ch2_03_exchange");
            Capture(profile, dir, "ch2_07_letter", 20, null, "ch2_07_letter");
            Capture(profile, dir, "ch2_10_fireworks", 16, null, "ch2_10_fireworks");
            Capture(profile, dir, "ch1_fh1", 20, null, "ch1_fh1");                  // 방과 후: 하루의 일기 숙제
            Capture(profile, dir, "ch1_fy1", 20, null, "ch1_fy1");
            Capture(profile, dir, "ch1_fg1", 20, null, "ch1_fg1");
            Capture(profile, dir, "ch2_04b_rain", 40, null, "ch2_04b_rain");        // 장마 정전 (넷)
            Capture(profile, dir, "ch2_12_all", 14, null, "ch2_12_all");            // 셋이 같이 돌아온다 (진 루트 입구)
            Capture(profile, dir, "ch2_dy2_banner", 16, null, "ch2_dy2");
            Capture(profile, dir, "ch2_12_haru", 9, null, "ch2_12_haru");
            Capture(profile, dir, "ending_card", 3, "ending", "ch2_11_return");
            Capture(profile, dir, "r_haru_01", 14, null, "h3_01_search");
            Capture(profile, dir, "r_yeoreum_01", 12, null, "y3_01_report");
            Capture(profile, dir, "r_gaeul_01", 12, null, "g3_01_missing");
            Capture(profile, dir, "r_true_name", 20, null, "t4_03_name");   // 이름이 처음 불리는 줄
        }

        // ---------- 둘러보기: 한 판을 이어서 진행하며 every줄마다 찍는다 (records/unity/tour/) ----------
        /// <summary>Unity -batchmode -executeMethod PixelVN.EditorTools.PreviewCapture.Tour (환경변수 TOUR_EVERY, TOUR_SEGS="이름:knot:최대장수,...")</summary>
        public static void Tour()
        {
            try
            {
                int every = int.TryParse(System.Environment.GetEnvironmentVariable("TOUR_EVERY"), out var e) ? e : 10;
                string segs = System.Environment.GetEnvironmentVariable("TOUR_SEGS");
                if (string.IsNullOrEmpty(segs)) segs = "main::120,haru:h3_01_search:80,yeoreum:y3_01_report:80,gaeul:g3_01_missing:80,true:t3_01_together:80";
                var root = Path.Combine(OutputRoot, "tour");
                foreach (var seg in segs.Split(','))
                {
                    var f = seg.Split(':');
                    TourSegment(Path.Combine(root, f[0]), f[1], every, int.Parse(f[2]));
                }
                Ui.Apply(ScreenProfile.P640);
                Modal.OpenCount = 0;
                EditorApplication.Exit(0);
            }
            catch (System.Exception ex) { Debug.LogException(ex); EditorApplication.Exit(1); }
        }

        static void TourSegment(string dir, string knot, int every, int max)
        {
            if (Directory.Exists(dir)) foreach (var old in Directory.GetFiles(dir, "*.png")) File.Delete(old);
            Directory.CreateDirectory(dir);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            const int W = 1280, H = 720;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { filterMode = FilterMode.Point };
            rt.Create();
            var camGo = new GameObject("Tour Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            cam.targetTexture = rt; camGo.transform.position = new Vector3(0, 0, -10);
            var game = new GameObject("Game").AddComponent<Game>();
            ProjectSetup.AssignAssets(game, null);
            game.profile = ScreenProfile.P640.id;
            game.BootPreview(cam, 2, 1, knot);
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            for (int i = 0; i < max; i++)
            {
                if (i > 0)
                {
                    var eng = game.Runner.Engine;
                    if (!eng.CanContinue && !eng.HasChoices) break;
                    game.Runner.PreviewAdvance(eng, every);
                }
                game.PreviewOpenPanel("");
                Canvas.ForceUpdateCanvases();
                foreach (var t in game.GetComponentsInChildren<TMP_Text>(true)) t.ForceMeshUpdate();
                Canvas.ForceUpdateCanvases();
                var request = new RenderPipeline.StandardRequest { destination = rt };
                if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
                else cam.Render();
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
                RenderTexture.active = prev;
                File.WriteAllBytes(Path.Combine(dir, i.ToString("000") + ".png"), tex.EncodeToPNG());
            }
            cam.targetTexture = null;
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(game.gameObject);
            Object.DestroyImmediate(camGo);
            rt.Release(); Object.DestroyImmediate(rt);
        }

        static void Capture(ScreenProfile profile, string dir, string name, int lines, string openPanel, string knot)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            int scale = OutW / profile.width;
            var rt = new RenderTexture(OutW, OutH, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.filterMode = FilterMode.Point;
            rt.Create();

            var camGo = new GameObject("Preview Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.targetTexture = rt;
            camGo.transform.position = new Vector3(0, 0, -10);

            var game = new GameObject("Game").AddComponent<Game>();
            ProjectSetup.AssignAssets(game, null);
            game.profile = profile.id;
            game.BootPreview(cam, scale, lines, knot);
            game.PreviewOpenPanel(openPanel ?? "");

            Canvas.ForceUpdateCanvases();
            foreach (var t in game.GetComponentsInChildren<TMP_Text>(true)) t.ForceMeshUpdate();
            Canvas.ForceUpdateCanvases();

            var request = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
            else cam.Render();

            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(OutW, OutH, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, OutW, OutH), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;

            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, "preview_" + name + ".png"), tex.EncodeToPNG());

            cam.targetTexture = null;
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(game.gameObject);
            Object.DestroyImmediate(camGo);
            rt.Release();
            Object.DestroyImmediate(rt);
        }
    }
}

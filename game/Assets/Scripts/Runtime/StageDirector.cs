using System;
using System.Collections;
using System.Collections.Generic;
using PixelVN.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN
{
    /// <summary>
    /// 무대: 배경, 이벤트 CG, 캐릭터 스탠딩, 화면 연출. 연출 태그(#bg #show #expr #hide #cg #outfit #fx)를 받아 그린다.
    /// 그림 파일이 없으면 이름표가 붙은 단색 상자를 대신 그린다. 그림을 넣으면 코드 수정 없이 바뀐다.
    ///   배경      Resources/Art/bg/{ID}
    ///   CG        Resources/Art/cg/{ID}
    ///   캐릭터    Resources/Art/ch/{캐릭터}/{의상}/{표정}  (없으면 {캐릭터}/default/neutral)
    ///
    /// 장면 전환 (docs/12 7-2절). #bg:ID 뒤에 방식을 적을 수 있고, 안 적으면 앞뒤 사정으로 고른다.
    ///   fade   검은 화면을 거쳐 바뀜 (새 장면, 다른 곳)
    ///   cross  천천히 겹쳐 바뀜 (같은 곳, 시간이 지남)
    ///   slide  새 배경이 옆에서 밀고 들어옴 (장면 안에서 다른 곳으로 걸어감)
    ///   wipe   검은 띠가 가로로 쓸고 지나감 (장의 시작)
    ///   white  흰 화면을 거쳐 바뀜 (깨어남, 회상)
    ///   cut    바로 바뀜
    /// </summary>
    public sealed class StageDirector : MonoBehaviour
    {
        RectTransform root, shaker;
        Image bgImage, bgPrev, cgImage, curtain, flash;
        TextMeshProUGUI bgLabel, cgLabel;
        RectTransform charLayer;
        WeatherLayer weather;
        readonly Dictionary<string, CharView> chars = new Dictionary<string, CharView>();
        StageState state = new StageState();
        string speaker = "";
        Image barTop, barBottom;
        float barH, barTarget;
        const float LetterboxH = 22f;

        /// <summary>빨리 넘기기 중이면 연출 시간을 거의 0으로 줄인다.</summary>
        public bool Fast;

        sealed class CharView
        {
            public CharState state;
            public RectTransform rt;
            public Image image;
            public TextMeshProUGUI label;
            public float alpha = 1f, dim = 1f, targetDim = 1f;
            public float x, targetX, hop;
            public bool leaving;
            // 감정 기호(머리 위 !, 땀방울 ...)
            public Image emote;
            public float emoteT;
            // 보리: 걸어 들어오는 중, 잠깐 다른 그림(냐옹)
            public bool walking, dashing, faceRight, gliding;
            public float idleT = 3f, lookBackT, zT;
            public float animT, tempT;
            public string tempPose;
        }

        /// <summary>표정이 바뀔 때 자동으로 띄우는 감정 기호. 원고에서는 #emote:이름:기호 로 직접 띄운다.</summary>
        static readonly Dictionary<string, string> AutoEmote = new Dictionary<string, string>
        {
            { "surprised", "exclaim" }, { "flustered", "sweat" }, { "pout", "anger" }, { "blush", "heart" },
        };
        const float EmoteSeconds = 1.3f;
        const float EmoteBaseY = -10f;   // 머리 꼭대기에 살짝 걸치게 (내부 픽셀)

        static readonly Dictionary<string, Color32> CharColors = new Dictionary<string, Color32>
        {
            { "haru", new Color32(0x78, 0x95, 0xB4, 0xFF) },     // 하늘색
            { "yeoreum", new Color32(0xE8, 0x89, 0x4A, 0xFF) },  // 주황
            { "gaeul", new Color32(0xA8, 0x98, 0xC8, 0xFF) },    // 연보라
            { "bori", new Color32(0xD9, 0xA4, 0x5B, 0xFF) },     // 치즈 태비
        };

        public static readonly Dictionary<string, string> DisplayNames = new Dictionary<string, string>
        {
            { "haru", "하루" }, { "yeoreum", "여름" }, { "gaeul", "가을" }, { "bori", "보리" },
            { "teacher", "최 선생님" }, { "mom", "어머니" }, { "grandma", "할머니" },
        };

        public static StageDirector Create(Transform screen)
        {
            var rt = Ui.Fill(screen, "Stage");
            var stage = rt.gameObject.AddComponent<StageDirector>();
            stage.root = rt;
            stage.Build();
            return stage;
        }

        void Build()
        {
            // 흔들기는 무대 전체를 움직인다. 가장자리가 비어 보이지 않게 화면보다 조금 크게 둔다
            shaker = Ui.Fill(root, "Shaker");
            bgPrev = Ui.Box(shaker, "BackgroundPrev", 0, 0, Ui.W, Ui.H, Ui.Ink);
            bgPrev.gameObject.SetActive(false);
            bgImage = Ui.Box(shaker, "Background", 0, 0, Ui.W, Ui.H, Ui.Ink);
            bgLabel = Ui.Text(bgImage.transform, "Label", Ui.Margin * 2, DialogueView.PanelTop - Ui.LineH * 2, Ui.W * 0.5f, Ui.LineH, "", new Color32(0xFF, 0xFF, 0xFF, 0x60));
            weather = WeatherLayer.Create(shaker);
            charLayer = Ui.Fill(shaker, "Characters");
            cgImage = Ui.Box(shaker, "CG", 0, 0, Ui.W, Ui.H, Ui.Ink);
            cgLabel = Ui.Text(cgImage.transform, "Label", 0, Ui.H * 0.4f, Ui.W, Ui.LineH, "", Ui.LightDim, TextAlignmentOptions.Center);
            cgImage.gameObject.SetActive(false);
            // 그림이 아직 없는 CG 자리: 무대 위아래로 검은 띠가 내려와 "장면"임을 알린다
            barTop = Ui.Box(root, "LetterboxTop", 0, 0, Ui.W, 0, Color.black);
            barBottom = Ui.Box(root, "LetterboxBottom", 0, Ui.H, Ui.W, 0, Color.black);
            flash = Ui.Box(root, "Flash", 0, 0, Ui.W, Ui.H, new Color(1, 1, 1, 0));
            flash.gameObject.SetActive(false);
            curtain = Ui.Box(root, "Curtain", 0, 0, Ui.W, Ui.H, new Color(0, 0, 0, 0));
            curtain.gameObject.SetActive(false);
        }

        public StageState Snapshot() => state.Clone();

        public void Restore(StageState saved)
        {
            foreach (var id in new List<string>(chars.Keys)) RemoveChar(id);
            state = new StageState();
            speaker = "";
            curtain.gameObject.SetActive(false);
            if (saved == null) { SetBackground(""); SetCg(""); return; }
            SetBackground(saved.bg);
            foreach (var c in saved.chars)
            {
                SetOutfit(c.id, c.outfit);
                Show(c.id, c.expr, c.pos, instant: true);
            }
            SetCg(saved.cg);
            state.bgm = saved.bgm;
            state.shelfOpen = saved.shelfOpen;
        }

        public string Bgm { get => state.bgm; set => state.bgm = value ?? ""; }
        public bool ShelfOpen { get => state.shelfOpen; set => state.shelfOpen = value; }
        public string Background => state.bg;

        /// <summary>무대와 관련된 태그면 바로(연출 없이) 처리하고 true를 돌려준다. 미리보기·불러오기용.</summary>
        public bool Apply(TagCommand cmd)
        {
            switch (cmd.name)
            {
                case "bg": SetBackground(cmd.Arg(0)); return true;
                case "cg": SetCg(cmd.Arg(0) == "off" ? "" : cmd.Arg(0)); return true;
                case "show": Show(cmd.Arg(0), cmd.Arg(1, null), cmd.Arg(2, null), instant: true); return true;
                case "expr": Show(cmd.Arg(0), cmd.Arg(1, "neutral"), null, onlyIfShown: true, instant: true); return true;
                case "hide": RemoveChar(cmd.Arg(0)); return true;
                case "outfit": SetOutfit(cmd.Arg(0), cmd.Arg(1, "default")); return true;
                case "fx": case "emote": return true;
                default: return false;
            }
        }

        static bool IsStageTag(string name) =>
            name == "bg" || name == "cg" || name == "show" || name == "expr" || name == "hide" || name == "outfit" || name == "fx" || name == "emote";

        // ================= 한 줄 분량의 연출 =================

        /// <summary>
        /// 한 줄에 붙은 태그를 연출과 함께 실행한다. 무대 태그가 아닌 것(bgm, se, wait ...)은 other로 넘긴다.
        /// 배경이 바뀌면 전환 방식을 고르고, 검은 화면을 거치는 전환이면 그동안 대사창을 내린다.
        /// </summary>
        public IEnumerator PlayStep(List<TagCommand> cmds, Func<TagCommand, IEnumerator> other, Action<bool> dialogueVisible)
        {
            bool sceneStart = cmds.Exists(c => c.name == "save");
            int bgIndex = cmds.FindIndex(c => c.name == "bg");
            string kind = null;
            if (bgIndex >= 0)
            {
                string to = cmds[bgIndex].Arg(0);
                string asked = cmds[bgIndex].Arg(1, null);
                // 방식을 적었으면 같은 배경이어도 그 연출을 한다 (장의 시작을 알리는 와이프 등)
                if (asked != null) kind = asked;
                else if (to != state.bg || sceneStart) kind = AutoTransition(state.bg, to, sceneStart);
            }

            if (kind == "fade" || kind == "white" || kind == "wipe")
            {
                Color color = kind == "white" ? Color.white : Color.black;
                dialogueVisible(false);
                if (kind == "wipe") yield return Wipe(true);
                else yield return Curtain(color, 0f, 1f, 0.45f);
                foreach (var c in cmds)
                {
                    if (IsStageTag(c.name) && c.name != "fx") Apply(c);
                    else yield return other(c);
                }
                if (!Fast) yield return new WaitForSecondsRealtime(kind == "white" ? 0.35f : 0.2f);
                if (kind == "wipe") yield return Wipe(false);
                else yield return Curtain(color, 1f, 0f, kind == "white" ? 0.9f : 0.55f);
                // 등장한 캐릭터는 이미 다 보이는 채로 막이 걷힌다
                yield break;
            }

            foreach (var c in cmds)
            {
                switch (c.name)
                {
                    case "bg":
                        if (c.Arg(0) == state.bg) break;
                        if (kind == "slide") yield return SlideBackground(c.Arg(0));
                        else if (kind == "cut") SetBackground(c.Arg(0));
                        else yield return CrossBackground(c.Arg(0), sceneStart ? 1.1f : 0.6f);
                        break;
                    case "cg":
                        yield return FadeCg(c.Arg(0) == "off" ? "" : c.Arg(0));
                        break;
                    case "show":
                        Show(c.Arg(0), c.Arg(1, null), c.Arg(2, null));
                        break;
                    case "expr":
                        Show(c.Arg(0), c.Arg(1, "neutral"), null, onlyIfShown: true);
                        break;
                    case "hide":
                        Hide(c.Arg(0));
                        break;
                    case "outfit":
                        SetOutfit(c.Arg(0), c.Arg(1, "default"));
                        break;
                    case "fx":
                        yield return Fx(c.Arg(0), c.Arg(1, ""));
                        break;
                    case "emote":
                        Emote(c.Arg(0), c.Arg(1, "exclaim"));
                        break;
                    default:
                        yield return other(c);
                        break;
                }
            }
        }

        /// <summary>전환 방식을 정하지 않은 #bg의 기본값.</summary>
        public static string AutoTransition(string from, string to, bool sceneStart)
        {
            if (string.IsNullOrEmpty(from)) return "fade";
            // 같은 배경에서 새 장면이 시작되면 시간이 흐른 것: 짧게 어두워졌다 밝아진다
            if (from == to) return sceneStart ? "fade" : null;
            if (to == "white" || from == "white") return "white";
            if (to == "black" || from == "black") return "fade";
            bool samePlace = Place(from) == Place(to);
            if (sceneStart) return samePlace ? "cross" : "fade";
            return samePlace ? "cross" : "slide";
        }

        /// <summary>배경 ID의 장소 부분 (lostfound_evening → lostfound).</summary>
        static string Place(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            int i = id.IndexOf('_');
            return i < 0 ? id : id.Substring(0, i);
        }

        float D(float seconds) => Fast ? 0f : seconds;

        IEnumerator Tween(float seconds, Action<float> step)
        {
            seconds = D(seconds);
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                step(Mathf.Clamp01(t / seconds));
                yield return null;
            }
            step(1f);
        }

        static float Ease(float t) => t * t * (3f - 2f * t);

        IEnumerator Curtain(Color color, float from, float to, float seconds)
        {
            curtain.gameObject.SetActive(true);
            curtain.rectTransform.anchoredPosition = Vector2.zero;
            yield return Tween(seconds, t =>
            {
                // 픽셀 게임답게 알파를 8단계로 끊는다
                float a = Mathf.Lerp(from, to, Ease(t));
                a = Mathf.Round(a * 8f) / 8f;
                curtain.color = new Color(color.r, color.g, color.b, a);
            });
            if (to <= 0f) curtain.gameObject.SetActive(false);
        }

        /// <summary>검은 띠가 왼쪽에서 오른쪽으로 화면을 덮고(cover), 다시 오른쪽으로 빠져나간다.</summary>
        IEnumerator Wipe(bool cover)
        {
            curtain.gameObject.SetActive(true);
            curtain.color = Color.black;
            var rt = curtain.rectTransform;
            yield return Tween(0.5f, t =>
            {
                float e = Ease(t);
                float x = cover ? Mathf.Lerp(-Ui.W, 0, e) : Mathf.Lerp(0, Ui.W, e);
                rt.anchoredPosition = new Vector2(Mathf.Round(x / 8f) * 8f, 0);
            });
            if (!cover) { curtain.gameObject.SetActive(false); rt.anchoredPosition = Vector2.zero; }
        }

        IEnumerator CrossBackground(string id, float seconds)
        {
            CopyToPrev();
            SetBackground(id);
            var c = bgImage.color;
            yield return Tween(seconds, t =>
            {
                float a = Mathf.Round(Ease(t) * 10f) / 10f;
                bgImage.color = new Color(c.r, c.g, c.b, a);
            });
            bgImage.color = c;
            bgPrev.gameObject.SetActive(false);
        }

        IEnumerator SlideBackground(string id)
        {
            CopyToPrev();
            SetBackground(id);
            var cur = bgImage.rectTransform;
            var prev = bgPrev.rectTransform;
            // 캐릭터가 있으면 같이 밀려 나간다 (장소를 옮겼으므로)
            yield return Tween(0.55f, t =>
            {
                float x = Mathf.Round(Ease(t) * Ui.W / 2f) * 2f;
                cur.anchoredPosition = new Vector2(Ui.W - x, 0);
                prev.anchoredPosition = new Vector2(-x, 0);
            });
            cur.anchoredPosition = Vector2.zero;
            prev.anchoredPosition = Vector2.zero;
            bgPrev.gameObject.SetActive(false);
        }

        void CopyToPrev()
        {
            bgPrev.gameObject.SetActive(true);
            bgPrev.sprite = bgImage.sprite;
            bgPrev.color = bgImage.color;
            bgPrev.rectTransform.anchoredPosition = Vector2.zero;
        }

        IEnumerator FadeCg(string id)
        {
            bool on = !string.IsNullOrEmpty(id);
            if (on)
            {
                bool was = cgImage.gameObject.activeSelf;
                SetCg(id);
                var c = cgImage.color;
                yield return Tween(was ? 0.4f : 0.7f, t => cgImage.color = new Color(c.r, c.g, c.b, Mathf.Round(Ease(t) * 10f) / 10f));
                cgImage.color = c;
                cgLabel.alpha = 1f;
            }
            else if (cgImage.gameObject.activeSelf)
            {
                var c = cgImage.color;
                cgLabel.alpha = 0f;
                yield return Tween(0.5f, t => cgImage.color = new Color(c.r, c.g, c.b, 1f - Mathf.Round(Ease(t) * 10f) / 10f));
                SetCg("");
                cgImage.color = c;
            }
        }

        // ---------- 화면 효과 (#fx) ----------
        /// <summary>#fx:shake, #fx:shake:strong, #fx:flash, #fx:flash:soft, #fx:dark(잠깐 어두워짐)</summary>
        public IEnumerator Fx(string name, string arg)
        {
            switch (name)
            {
                case "shake": yield return Shake(arg == "strong" ? 2 : 1, arg == "strong" ? 0.4f : arg == "soft" ? 0.2f : 0.28f); break;
                case "flash": yield return Flash(arg == "soft" ? 0.45f : 0.9f, arg == "soft" ? 0.5f : 0.35f); break;
                case "dark": yield return Curtain(Color.black, 0f, 0.6f, 0.3f); yield return Curtain(Color.black, 0.6f, 0f, 0.6f); break;
                default: Debug.LogWarning("[연출] 모르는 화면 효과: " + name); break;
            }
        }

        public IEnumerator Shake(int pixels, float seconds)
        {
            if (Fast) yield break;
            // 좌우로 짧게 흔들리며 잦아든다 (무작위로 튀지 않게). pixels는 내부 해상도 기준 최대 폭(1~2)
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                float k = 1f - t / seconds;
                float x = Mathf.Sin(t * 55f) * pixels * k;
                shaker.anchoredPosition = new Vector2(Mathf.Round(x), 0f);
                yield return new WaitForSecondsRealtime(0.025f);
            }
            shaker.anchoredPosition = Vector2.zero;
        }

        public IEnumerator Flash(float strength, float seconds)
        {
            if (Fast) yield break;
            flash.gameObject.SetActive(true);
            yield return Tween(seconds, t => flash.color = new Color(1, 1, 1, Mathf.Round((1f - t) * strength * 8f) / 8f));
            flash.gameObject.SetActive(false);
        }

        // ---------- 배경·CG ----------
        void SetBackground(string id)
        {
            state.bg = id ?? "";
            Sprite sprite = null;
            Color color = Ui.Ink;
            if (id == "white") color = Color.white;
            else if (id == "black") color = Color.black;
            else if (!string.IsNullOrEmpty(id))
            {
                sprite = Resources.Load<Sprite>("Art/bg/" + id);
                color = sprite != null ? Color.white : (Color)PlaceholderBgColor(id);
            }
            bgImage.sprite = sprite;
            bgImage.color = color;
            bool placeholder = sprite == null && !string.IsNullOrEmpty(id) && id != "white" && id != "black";
            bgLabel.text = placeholder ? "배경: " + id : "";
            weather.Set(WeatherLayer.For(id), id);
        }

        void SetCg(string id)
        {
            state.cg = id ?? "";
            bool on = !string.IsNullOrEmpty(id);
            cgImage.gameObject.SetActive(on);
            if (!on) return;
            var sprite = Resources.Load<Sprite>("Art/cg/" + id);
            cgImage.sprite = sprite;
            // 그림이 없으면 상자 대신 지금 무대를 그대로 두고 위아래 띠만 내린다 (개발용 이름표는 로그로)
            cgImage.color = sprite != null ? Color.white : new Color(0, 0, 0, 0);
            cgLabel.text = "";
            if (sprite == null) Debug.Log("[PixelVN] CG 그림 없음: " + id);
        }

        void UpdateLetterbox(float dt)
        {
            barTarget = cgImage.gameObject.activeSelf && cgImage.sprite == null ? LetterboxH : 0f;
            barH = Fast || !Application.isPlaying ? barTarget : Mathf.MoveTowards(barH, barTarget, dt * 60f);
            float h = Mathf.Round(barH / 2f) * 2f;
            barTop.rectTransform.sizeDelta = new Vector2(Ui.W, h);
            barBottom.rectTransform.sizeDelta = new Vector2(Ui.W, h);
            barBottom.rectTransform.anchoredPosition = new Vector2(0, -(Ui.H - h));
        }

        // 그림이 없을 때: ID에서 뽑은 어두운 색. 장면이 바뀐 것을 알아볼 수 있게 ID마다 색이 다르다
        static Color32 PlaceholderBgColor(string id)
        {
            if (string.IsNullOrEmpty(id)) return Ui.Ink;
            int h = StoryEngine.StableHash(id);
            float hue = ((h & 0xFFFF) % 360) / 360f;
            return Color.HSVToRGB(hue, 0.35f, 0.32f);
        }

        // ---------- 캐릭터 ----------
        void SetOutfit(string id, string outfit)
        {
            if (string.IsNullOrEmpty(id)) return;
            pendingOutfits[id] = string.IsNullOrEmpty(outfit) ? "default" : outfit;
            if (chars.TryGetValue(id, out var v))
            {
                v.state.outfit = pendingOutfits[id];
                Redraw(v);
            }
        }

        // 등장 전에 #outfit이 먼저 올 수 있어서 따로 기억해 둔다
        readonly Dictionary<string, string> pendingOutfits = new Dictionary<string, string>();

        void Show(string id, string expr, string pos, bool onlyIfShown = false, bool instant = false)
        {
            if (string.IsNullOrEmpty(id)) return;
            bool fresh = false;
            bool found = chars.TryGetValue(id, out var v);
            if (found && v.leaving)
            {
                if (onlyIfShown) return;
                RemoveChar(id);
                found = false;
            }
            if (!found)
            {
                if (onlyIfShown) return;
                v = new CharView { state = new CharState { id = id } };
                if (pendingOutfits.TryGetValue(id, out var o)) v.state.outfit = o;
                v.image = Ui.Box(charLayer, id, 0, 0, 100, 150, Color.white);
                v.rt = v.image.rectTransform;
                v.rt.anchorMin = v.rt.anchorMax = new Vector2(0, 0);
                v.rt.pivot = new Vector2(0.5f, 0);
                v.label = Ui.Text(v.rt, "Label", 0, 6, 100, 40, "", Ui.Ink, TextAlignmentOptions.Top);
                chars[id] = v;
                state.chars.Add(v.state);
                fresh = true;
            }
            string oldExpr = v.state.expr;
            if (!string.IsNullOrEmpty(expr)) v.state.expr = expr;
            if (!string.IsNullOrEmpty(pos)) v.state.pos = pos;
            // 왼쪽·오른쪽 자리를 조금 바깥으로: 셋이 서거나 가운데와 옆이 함께 설 때 덜 겹치게
            v.targetX = id == "bori" ? BoriSpot(v.state.pos) : PersonX(v);
            if (fresh || instant || Fast) v.x = v.targetX;
            if (fresh && !instant && !Fast && id == "bori")
            {
                // 보리는 가까운 화면 끝에서 쉭 달려 들어와 톡 멈춘다
                v.x = v.state.pos == "left" ? -40f : Ui.W + 40f;
                v.alpha = 1f;
                v.dashing = true;
                AudioDirector.Ui("whoosh");
            }
            else if (fresh && !instant && !Fast)
            {
                // 화면 가운데 쪽으로 걸어 들어오듯 옆에서 미끄러져 나타난다
                v.alpha = 0f;
                v.x = v.targetX + (v.state.pos == "left" ? -28f : v.state.pos == "right" ? 28f : 0f);
                if (v.state.pos != "left" && v.state.pos != "right") v.hop = -6f;
            }
            else if (fresh) v.alpha = 1f;
            if (!instant && !Fast && id != "bori" && v.state.expr != oldExpr && AutoEmote.TryGetValue(v.state.expr, out var auto))
                pendingEmote = (id, auto);
            // 놀라면 한 번 뛴다
            if (!fresh && !instant && !Fast && v.state.expr == "surprised" && oldExpr != "surprised") v.hop = 6f;
            Redraw(v);
        }

        (string id, string kind)? pendingEmote;

        // ---------- 보리 쓰다듬기 ----------
        sealed class Floater { public Graphic img; public float t, life = 0.9f, rise = 34f, sway = 3f, swayF = 7f, phase, drift; public Vector2 from; public Color tint = Color.white; }
        readonly List<Floater> floaters = new List<Floater>();

        /// <summary>화면 좌표(마우스)가 보리 위면 쓰다듬고 true.</summary>
        public bool TryPet(Vector2 screenPos)
        {
            if (!chars.TryGetValue("bori", out var v) || v.leaving || v.dashing) return false;
            if (!RectTransformUtility.RectangleContainsScreenPoint(v.rt, screenPos, null)) return false;
            if (!OnBoriPixel(v, screenPos)) return false;   // 그림의 빈 곳은 누르지 않은 것으로 (2026-12-01)
            Pet();
            return true;
        }

        /// <summary>누른 자리 둘레(그림 픽셀 ±1)에 보리 그림의 불투명한 픽셀이 있는가. 그림을 읽을 수 없으면 사각형 전체로 판정.</summary>
        static bool OnBoriPixel(CharView v, Vector2 screenPos)
        {
            var sp = v.image.sprite;
            if (sp == null || !sp.texture.isReadable) return true;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(v.rt, screenPos, null, out var lp)) return false;
            var r = v.rt.rect;
            float u = (lp.x - r.xMin) / r.width, w = (lp.y - r.yMin) / r.height;
            int px = Mathf.FloorToInt(sp.rect.x + u * sp.rect.width), py = Mathf.FloorToInt(sp.rect.y + w * sp.rect.height);
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int x = px + dx, y = py + dy;
                    if (x < sp.rect.xMin || y < sp.rect.yMin || x >= sp.rect.xMax || y >= sp.rect.yMax) continue;
                    if (sp.texture.GetPixel(x, y).a > 0.2f) return true;
                }
            return false;
        }

        /// <summary>보리가 톡 튀고, 하트가 머리 위로 떠오르며 사라진다. 원고에서는 #emote:bori:pet</summary>
        public void Pet()
        {
            if (!chars.TryGetValue("bori", out var v) || v.leaving) return;
            v.hop = 5f;
            v.tempPose = "meow"; v.tempT = 0.6f; Redraw(v);
            // 누를 때마다 울음을 처음부터 다시 (2026-12-02, 사용자: 끝날 때까지 기다리지 말고 클릭마다 초기화)
            AudioDirector.Restart("cat_meow");
            var big = Resources.Load<Sprite>("Art/ui/emote/heart");
            var small = Resources.Load<Sprite>("Art/ui/emote/heart_s") ?? big;
            if (big == null) return;
            int scale = Ui.Profile.characterScale;
            // 하트는 매번 다르게: 1~3개, 크고 작은 것, 머리 위 아무 데서나, 떠오르는 높이·흔들림·색이 조금씩 다름
            int n = UnityEngine.Random.value < 0.25f ? 1 : UnityEngine.Random.value < 0.6f ? 2 : 3;
            float slot = UnityEngine.Random.Range(-1f, 1f);
            for (int i = 0; i < n; i++)
            {
                var sprite = i == 0 || UnityEngine.Random.value < 0.4f ? big : small;
                var img = new GameObject("Heart", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                img.transform.SetParent(charLayer, false);
                img.raycastTarget = false;
                img.sprite = sprite;
                var rt = img.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0, 0);
                rt.pivot = new Vector2(0.5f, 0f);
                rt.sizeDelta = new Vector2(sprite.rect.width * scale, sprite.rect.height * scale);
                // 서로 겹치지 않게 머리 위를 대충 나눠 쓴다
                float dx = (slot + i * 0.9f) % 2f; if (dx > 1f) dx -= 2f;
                var head = new Vector2(v.x + dx * 16f + UnityEngine.Random.Range(-3f, 3f),
                    v.rt.anchoredPosition.y + v.rt.sizeDelta.y * UnityEngine.Random.Range(0.66f, 0.82f));
                float pink = UnityEngine.Random.Range(0.88f, 1f);
                floaters.Add(new Floater
                {
                    img = img, from = head,
                    t = -i * UnityEngine.Random.Range(0.1f, 0.24f),
                    life = UnityEngine.Random.Range(0.8f, 1.15f),
                    rise = UnityEngine.Random.Range(26f, 46f),
                    sway = UnityEngine.Random.Range(1.5f, 4f),
                    swayF = UnityEngine.Random.Range(5f, 9f),
                    phase = UnityEngine.Random.Range(0f, 6.28f),
                    drift = UnityEngine.Random.Range(-8f, 8f),
                    tint = new Color(1f, pink, Mathf.Lerp(pink, 1f, 0.5f)),
                });
            }
        }

        /// <summary>보리가 가만히 있을 때의 버릇: 갸웃, 톡, 두리번. 잘 때는 z가 떠오른다.</summary>
        void BoriIdle(CharView v, float dt)
        {
            if (v.state.expr == "sleep")
            {
                v.zT -= dt;
                if (v.zT <= 0f)
                {
                    v.zT = 1.3f;
                    var t = Ui.Text(charLayer, "Z", 0, 0, 12, 12, floaters.Count % 2 == 0 ? "z" : "Z", Color.white, TMPro.TextAlignmentOptions.Center);
                    t.rectTransform.anchorMin = t.rectTransform.anchorMax = Vector2.zero;
                    t.rectTransform.pivot = new Vector2(0.5f, 0f);
                    floaters.Add(new Floater { img = t, from = new Vector2(v.x + 14f, v.rt.anchoredPosition.y + v.rt.sizeDelta.y * 0.55f), life = 1.6f, rise = 22f, tint = new Color(0.85f, 0.9f, 1f) });
                }
                return;
            }
            if (v.lookBackT > 0f) { v.lookBackT -= dt; if (v.lookBackT <= 0f) { v.faceRight = !v.faceRight; Redraw(v); } }
            if (v.tempT > 0f || v.hop != 0f) return;
            v.idleT -= dt;
            if (v.idleT > 0f) return;
            v.idleT = UnityEngine.Random.Range(3.5f, 7f);
            bool sitting = v.state.expr == "neutral";
            // 2026-12-01 사용자: 올려다보는(갸웃) 그림은 뺌. 톡 튀기와 두리번만
            switch (UnityEngine.Random.Range(0, 2))
            {
                case 0: v.hop = 2.5f; break;                                                         // 톡
                default: if (sitting) { v.faceRight = !v.faceRight; v.lookBackT = 1.4f; Redraw(v); } break;   // 두리번
            }
        }

        void UpdateFloaters(float dt)
        {
            for (int i = floaters.Count - 1; i >= 0; i--)
            {
                var f = floaters[i];
                f.t += dt;
                float k;
                k = Mathf.Clamp01(f.t / f.life);
                f.img.enabled = f.t >= 0f;
                var p = f.from + new Vector2(Mathf.Sin(f.t * f.swayF + f.phase) * f.sway + f.drift * k, (1f - (1f - k) * (1f - k)) * f.rise);
                f.img.rectTransform.anchoredPosition = new Vector2(Mathf.Round(p.x / 2f) * 2f, Mathf.Round(p.y / 2f) * 2f);
                f.img.color = new Color(f.tint.r, f.tint.g, f.tint.b, k < 0.6f ? 1f : Mathf.Round((1f - (k - 0.6f) / 0.4f) * 4f) / 4f);
                if (k >= 1f) { Destroy(f.img.gameObject); floaters.RemoveAt(i); }
            }
        }

        /// <summary>머리 위에 감정 기호를 잠깐 띄운다 (exclaim, question, sweat, anger, heart, note, dots).</summary>
        public void Emote(string id, string kind)
        {
            if (Fast || id == null || !chars.TryGetValue(id, out var v) || v.leaving) return;
            if (kind == "pet") { if (id == "bori") Pet(); return; }
            var sprite = Resources.Load<Sprite>("Art/ui/emote/" + kind);
            if (sprite == null) { Debug.LogWarning("[연출] 모르는 감정 기호: " + kind); return; }
            if (v.emote == null)
            {
                v.emote = new GameObject("Emote", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                v.emote.transform.SetParent(v.rt, false);
                v.emote.raycastTarget = false;
                var ert = v.emote.rectTransform;
                ert.anchorMin = ert.anchorMax = new Vector2(0.5f, 1f);   // 그림 위쪽 가운데 기준
                ert.pivot = new Vector2(0.5f, 0f);
            }
            int scale = Ui.Profile.characterScale;
            v.emote.sprite = sprite;
            var r = v.emote.rectTransform;
            r.sizeDelta = new Vector2(sprite.rect.width * scale, sprite.rect.height * scale);
            // 얼굴 오른쪽 위
            r.anchoredPosition = new Vector2(Mathf.Round(v.rt.sizeDelta.x * 0.24f / 2f) * 2f, EmoteBaseY + 4f);
            v.emote.gameObject.SetActive(true);
            v.emote.color = Color.white;
            AudioDirector.Ui("pop");
            v.emoteT = EmoteSeconds;
        }

        void Hide(string id)
        {
            if (id == null || !chars.TryGetValue(id, out var v)) return;
            if (Fast) { RemoveChar(id); return; }
            v.leaving = true;
            state.chars.Remove(v.state);
        }

        /// <summary>미리보기·불러오기처럼 Update 없이 화면을 맞출 때: 보리 자리와 CG 띠를 바로 정리한다.</summary>
        public void Settle()
        {
            UpdateLetterbox(0f);
            if (chars.TryGetValue("bori", out var b) && !b.leaving)
            {
                b.targetX = BoriSpot(b.state.pos); b.x = b.targetX; b.dashing = false; Place(b);
            }
            foreach (var kv in chars)
                if (kv.Key != "bori" && !kv.Value.leaving) { kv.Value.targetX = PersonX(kv.Value); kv.Value.x = kv.Value.targetX; Place(kv.Value); }
        }

        /// <summary>
        /// 사람이 설 자리 (2026-11-30). 무대에 사람이 혼자면 원고가 왼쪽·오른쪽이라고 했어도 가운데에 선다.
        /// 다른 사람이 들어오면 원고가 정한 자리로 천천히 비켜 선다. 원고의 자리(state.pos)는 그대로 둔다.
        /// </summary>
        float PersonX(CharView v)
        {
            int people = 0;
            foreach (var kv in chars) if (kv.Key != "bori" && !kv.Value.leaving) people++;
            return people <= 1 ? Mathf.Round(Ui.W * 0.5f) : SlotX(v.state.pos);
        }

        static float SlotX(string pos) => Mathf.Round(Ui.W * (pos == "left" ? 0.22f : pos == "right" ? 0.78f : 0.5f));

        /// <summary>
        /// 보리가 앉을 자리 (2026-11-30). 원고가 정한 자리가 사람 몸 앞이면, 사람들과 가장 멀리 떨어진 빈자리를 고른다.
        /// 사람 몸통 반폭 약 70px. 보리(1.5배, 반폭 약 30px)가 팔·어깨에 조금 겹치는 78px까지는 그대로 둔다.
        /// </summary>
        float BoriSpot(string pos)
        {
            float want = SlotX(pos);
            var others = new List<float>();
            foreach (var kv in chars) if (kv.Key != "bori" && !kv.Value.leaving) others.Add(kv.Value.targetX);
            if (others.Count == 0) return want;
            float Clear(float x) { float m = float.MaxValue; foreach (var o in others) m = Mathf.Min(m, Mathf.Abs(x - o)); return m; }
            const float Enough = 78f;   // 팔이나 어깨에 살짝 겹치는 정도는 괜찮다 (사용자)
            if (Clear(want) >= Enough) return want;
            float best = want, bestScore = -1f;
            foreach (var f in new[] { 0.5f, 0.36f, 0.64f, 0.22f, 0.78f, 0.06f, 0.94f })
            {
                float x = Mathf.Round(Ui.W * f);
                float score = Mathf.Min(Clear(x), Enough) * 10f - Mathf.Abs(x - want) * 0.01f;
                if (score > bestScore) { bestScore = score; best = x; }
            }
            return best;
        }

        void RemoveChar(string id)
        {
            if (id == null || !chars.TryGetValue(id, out var v)) return;
            state.chars.Remove(v.state);
            chars.Remove(id);
            if (Application.isPlaying) Destroy(v.rt.gameObject);
            else DestroyImmediate(v.rt.gameObject);
        }

        /// <summary>외치는 줄: 말하는 사람이 크게 들썩인다.</summary>
        public void Shout(string id)
        {
            if (!Fast && id != null && chars.TryGetValue(id, out var v) && !v.leaving && id != "bori") v.hop = 6f;
        }

        /// <summary>말하는 사람을 밝게, 나머지는 조금 어둡게. 지문이나 주인공의 말이면 모두 밝게.</summary>
        public void SetSpeaker(string speakerId)
        {
            bool changed = speaker != (speakerId ?? "");
            speaker = speakerId ?? "";
            bool someoneOnStage = chars.ContainsKey(speaker);
            // 말하는 사람이 바뀌면 그 사람이 톡 한 번 튄다
            if (changed && !Fast && someoneOnStage && speaker != "bori" && chars[speaker].hop == 0f && !chars[speaker].leaving)
                chars[speaker].hop = 3f;
            // 보리는 말하는 사람 쪽을 본다
            if (chars.TryGetValue("bori", out var cat) && someoneOnStage && speaker != "bori" && !cat.dashing)
            {
                bool right = chars[speaker].targetX > cat.targetX;
                if (right != cat.faceRight) { cat.faceRight = right; cat.lookBackT = 0f; Redraw(cat); }
            }
            // 보리가 울면 잠깐 입을 벌린다 (앉아 있을 때만)
            if (!Fast && speaker == "bori" && chars.TryGetValue("bori", out var bori) && !bori.walking
                && (bori.state.expr == "neutral" || bori.state.expr == "surprised"))
            {
                bori.tempPose = "meow"; bori.tempT = 0.7f; Redraw(bori);
            }
            foreach (var v in chars.Values)
                v.targetDim = !someoneOnStage || v.state.id == speaker ? 1f : 0.72f;
        }

        void Update()
        {
            if (pendingEmote.HasValue) { var pe = pendingEmote.Value; pendingEmote = null; Emote(pe.id, pe.kind); }
            if (floaters.Count > 0) UpdateFloaters(Time.unscaledDeltaTime);
            UpdateLetterbox(Time.unscaledDeltaTime);
            if (chars.TryGetValue("bori", out var b) && !b.leaving && !b.dashing)
            {
                // 사람이 들고 나면 보리는 빈자리로 쪼르르 옮겨 앉는다
                float spot = BoriSpot(b.state.pos);
                if (Mathf.Abs(spot - b.targetX) > 4f)
                {
                    b.targetX = spot;
                    if (!Fast) { b.dashing = true; b.faceRight = spot > b.x; Redraw(b); }
                }
                if (!Fast) BoriIdle(b, Time.unscaledDeltaTime);
            }
            if (chars.Count == 0) return;
            foreach (var kv in chars)
            {
                if (kv.Key == "bori" || kv.Value.leaving || kv.Value.walking) continue;
                float px = PersonX(kv.Value);
                if (Mathf.Abs(px - kv.Value.targetX) > 1f) { kv.Value.targetX = px; kv.Value.gliding = !Fast; }
            }
            float dt = Time.unscaledDeltaTime;
            List<string> gone = null;
            foreach (var kv in chars)
            {
                var v = kv.Value;
                float speed = Fast ? 100f : 6f;
                v.alpha = Mathf.MoveTowards(v.alpha, v.leaving ? 0f : 1f, dt * speed);
                v.dim = Mathf.MoveTowards(v.dim, v.targetDim, dt * (Fast ? 100f : 3f));
                v.x = Mathf.MoveTowards(v.x, v.targetX, dt * (Fast ? 99999f : v.dashing ? Ui.W * 2.4f : v.walking ? 150f : v.gliding ? 220f : Ui.W * 1.6f));
                if (v.gliding && Mathf.Abs(v.x - v.targetX) < 0.5f) v.gliding = false;
                if (v.dashing && Mathf.Abs(v.x - v.targetX) < 0.5f) { v.dashing = false; v.hop = 4f; }
                if (v.walking)
                {
                    float before = v.animT;
                    v.animT += dt;
                    if (Mathf.Abs(v.x - v.targetX) < 0.5f || Fast) { v.walking = false; Redraw(v); }
                    else if (Mathf.Floor(before / 0.3f) != Mathf.Floor(v.animT / 0.3f)) Redraw(v);
                }
                if (v.tempT > 0f) { v.tempT -= dt; if (v.tempT <= 0f) { v.tempPose = null; Redraw(v); } }
                if (v.emoteT > 0f)
                {
                    v.emoteT -= dt;
                    if (v.emoteT <= 0f || Fast) { v.emoteT = 0f; v.emote.gameObject.SetActive(false); }
                    else
                    {
                        float age = EmoteSeconds - v.emoteT;
                        float pop = age < 0.1f ? 4f : age < 0.2f ? 2f : 0f;   // 톡 튀어나왔다 자리 잡음
                        var ert = v.emote.rectTransform;
                        ert.anchoredPosition = new Vector2(ert.anchoredPosition.x, EmoteBaseY + pop);
                        v.emote.color = new Color(1, 1, 1, v.emoteT < 0.3f ? Mathf.Round(v.emoteT / 0.3f * 4f) / 4f : 1f);
                    }
                }
                v.hop = Mathf.MoveTowards(v.hop, 0f, dt * (Fast ? 999f : 40f));
                if (v.leaving && v.alpha <= 0f) { (gone ??= new List<string>()).Add(kv.Key); continue; }
                Place(v);
            }
            if (gone != null) foreach (var id in gone) RemoveChar(id);
        }

        void Place(CharView v)
        {
            var baseColor = v.image.sprite != null ? Color.white : (Color)(CharColors.TryGetValue(v.state.id, out var c) ? c : new Color32(0x9A, 0x9A, 0xA2, 0xFF));
            float a = Mathf.Round(v.alpha * 8f) / 8f;
            // 시간대 빛: 저녁엔 따뜻하게, 밤엔 푸르게 물들여 배경과 한 그림이 되게 한다
            var tint = v.image.sprite != null ? Tint(state.bg) : Color.white;
            v.image.color = new Color(baseColor.r * v.dim * tint.r, baseColor.g * v.dim * tint.g, baseColor.b * v.dim * tint.b, a);
            v.label.alpha = a;
            // 사람은 화면 아래 가장자리에 붙인다 (잘린 허리 밑으로 배경이 비어 보이지 않게, 머리 위로는 여유).
            // 보리는 대사창 위에 앉는다.
            float y = v.state.id == "bori" ? Ui.H - DialogueView.PanelTop - 2 : 0f;
            // 위로 뛰는 hop은 위쪽(+), 등장할 때의 음수 hop은 아래에서 올라오는 것
            float hop = v.hop > 0 ? Mathf.Sin(v.hop / 6f * Mathf.PI) * 4f : v.hop;
            v.rt.anchoredPosition = new Vector2(Mathf.Round(v.x / 2f) * 2f, y + Mathf.Round(hop / 2f) * 2f);
        }

        static Color Tint(string bg)
        {
            if (string.IsNullOrEmpty(bg)) return Color.white;
            if (bg.EndsWith("_evening") || bg == "title" || bg == "staffroom" || bg == "snackbar" || bg == "oldbuilding_stairs_inside") return new Color(1f, 0.94f, 0.86f);
            if (bg.EndsWith("_sunset")) return new Color(1f, 0.88f, 0.8f);
            // 밤빛 (2026-11-30 고침): 파랑만 남기고 빨강을 많이 깎으면 피부가 잿빛이 된다. 밝기를 낮추되 빨강:파랑 차이를 작게.
            if (bg.EndsWith("_blackout")) return new Color(0.68f, 0.68f, 0.8f);
            if (bg == "festival_night") return new Color(0.96f, 0.86f, 0.8f);        // 등불 아래
            if (bg.EndsWith("_night") || bg.Contains("night") || bg == "storage_2f" || bg == "snackbar_alley") return new Color(0.86f, 0.85f, 0.94f);
            if (bg.EndsWith("_dawn")) return new Color(0.88f, 0.9f, 1f);
            if (bg.EndsWith("_rain") || bg.EndsWith("_winter") || bg.Contains("cover") || bg == "oldbuilding_locked") return new Color(0.92f, 0.94f, 0.98f);
            return Color.white;
        }

        void Redraw(CharView v)
        {
            var s = v.state;
            string pose = s.expr;
            if (s.id == "bori" && pose == "curious") pose = "neutral";   // 갸웃 그림은 뺐다 (2026-12-01)
            if (v.walking) pose = Mathf.Repeat(v.animT, 0.6f) < 0.3f ? "walk" : "walk2";
            else if (v.tempPose != null) pose = v.tempPose;
            // 걷는 그림은 오른쪽을 본다: 왼쪽으로 걸어가면 뒤집는다
            // 보리 그림은 왼쪽 위를 본다. faceRight면 뒤집어 오른쪽을 보게 한다
            bool flip = v.walking ? v.targetX < v.x : v.faceRight;
            v.rt.localScale = new Vector3(flip ? -1f : 1f, 1f, 1f);
            var sprite = Resources.Load<Sprite>("Art/ch/" + s.id + "/" + s.outfit + "/" + pose);
            if (sprite == null) sprite = Resources.Load<Sprite>("Art/ch/" + s.id + "/default/" + pose);
            if (sprite == null) sprite = Resources.Load<Sprite>("Art/ch/" + s.id + "/default/neutral");

            int scale = Ui.Profile.characterScale;
            float w, h;
            if (sprite != null)
            {
                v.image.sprite = sprite;
                w = sprite.rect.width * scale;
                h = sprite.rect.height * scale;
                v.label.text = "";
            }
            else
            {
                v.image.sprite = null;
                // 임시 상자: 사람은 그림 100×150 크기, 고양이 보리는 작게
                w = (s.id == "bori" ? 34 : 100) * scale;
                h = (s.id == "bori" ? 28 : 150) * scale;
                string name = DisplayNames.TryGetValue(s.id, out var n) ? n : s.id;
                v.label.text = name + "\n" + s.expr + (s.outfit != "default" ? "\n" + s.outfit : "");
            }
            v.rt.sizeDelta = new Vector2(w, h);
            v.label.rectTransform.sizeDelta = new Vector2(w, Ui.LineH * 3);
            Place(v);
        }
    }
}

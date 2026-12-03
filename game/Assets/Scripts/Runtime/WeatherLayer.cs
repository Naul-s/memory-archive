using System.Collections.Generic;
using PixelVN.UI;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN
{
    /// <summary>
    /// 배경 위에 얹는 날씨: 비, 눈, 꽃잎, 먼지(햇빛 드는 방 안에 천천히 떠다니는 빛 알갱이).
    /// 알갱이는 픽셀 격자(2px)에 맞춰 움직여서 그림과 따로 놀지 않게 한다.
    /// </summary>
    public sealed class WeatherLayer : MonoBehaviour
    {
        public enum Kind { None, Rain, Snow, Petals, Dust }

        sealed class Drop
        {
            public Image img;
            public Vector2 pos, vel;
            public float phase;
        }

        RectTransform root;
        readonly List<Drop> drops = new List<Drop>();
        Kind kind = Kind.None;

        public static WeatherLayer Create(Transform parent)
        {
            var rt = Ui.Fill(parent, "Weather");
            var w = rt.gameObject.AddComponent<WeatherLayer>();
            w.root = rt;
            return w;
        }

        /// <summary>배경 ID로 날씨를 고른다.</summary>
        public static Kind For(string bgId)
        {
            if (string.IsNullOrEmpty(bgId)) return Kind.None;
            switch (bgId)
            {
                case "track_rain":
                    return Kind.Rain;
                case "snow_dawn":
                case "school_gate_winter":
                    return Kind.Snow;
                case "track_spring":
                case "station_spring":
                case "station_japan_spring":
                    return Kind.Petals;
                case "lostfound_evening":
                case "lostfound_morning":
                case "library_evening":
                case "oldbuilding_stairs_inside":
                case "classroom_evening":
                case "title":
                    return Kind.Dust;
                default:
                    return Kind.None;
            }
        }

        // 햇빛 줄기: 위쪽 가장자리(y0에서 x0~x1)가 아래(y1)로 갈수록 dx만큼 밀리는 평행사변형 (화면 비율 0~1, 아래가 0)
        struct Beam { public float y0, y1, x0, x1, dx; }
        static readonly Dictionary<string, Beam> Beams = new Dictionary<string, Beam>
        {
            { "lostfound_evening", new Beam { y0 = 0.92f, y1 = 0.12f, x0 = 0.66f, x1 = 0.98f, dx = -0.34f } },
            { "title", new Beam { y0 = 0.92f, y1 = 0.12f, x0 = 0.66f, x1 = 0.98f, dx = -0.34f } },
            { "lostfound_morning", new Beam { y0 = 0.9f, y1 = 0.15f, x0 = 0.68f, x1 = 0.98f, dx = -0.28f } },
            { "library_evening", new Beam { y0 = 0.85f, y1 = 0.2f, x0 = 0.5f, x1 = 0.85f, dx = -0.1f } },
            { "classroom_evening", new Beam { y0 = 0.9f, y1 = 0.15f, x0 = 0.02f, x1 = 0.36f, dx = 0.3f } },
            { "oldbuilding_stairs_inside", new Beam { y0 = 0.92f, y1 = 0.3f, x0 = 0.6f, x1 = 0.8f, dx = 0.12f } },
        };
        Beam beam;
        bool hasBeam;

        /// <summary>그 점이 햇빛 줄기 안에서 얼마나 밝은지 (0~1, 가장자리는 부드럽게).</summary>
        float BeamLight(Vector2 p)
        {
            if (!hasBeam) return 1f;
            float ny = p.y / Ui.H, nx = p.x / Ui.W;
            if (ny > beam.y0 || ny < beam.y1) return 0f;
            float t = (beam.y0 - ny) / (beam.y0 - beam.y1);
            float l = beam.x0 + beam.dx * t, r = beam.x1 + beam.dx * t;
            if (nx < l || nx > r) return 0f;
            float edge = Mathf.Min(nx - l, r - nx) * Ui.W / 18f;          // 옆 가장자리 18px에 걸쳐 흐려짐
            float vEdge = Mathf.Min(beam.y0 - ny, ny - beam.y1) * Ui.H / 24f;
            return Mathf.Clamp01(Mathf.Min(edge, vEdge));
        }

        public void Set(Kind k, string bgId = null)
        {
            hasBeam = bgId != null && Beams.TryGetValue(bgId, out beam);
            if (k == kind) return;
            kind = k;
            foreach (var d in drops) Destroy(d.img.gameObject);
            drops.Clear();
            int count = k == Kind.Rain ? 70 : k == Kind.Snow ? 45 : k == Kind.Petals ? 14 : k == Kind.Dust ? 34 : 0;
            for (int i = 0; i < count; i++) drops.Add(NewDrop(true));
        }

        Drop NewDrop(bool anywhere)
        {
            var d = new Drop();
            Color color; float w, h;
            switch (kind)
            {
                case Kind.Rain: color = new Color(0.78f, 0.85f, 0.95f, 0.45f); w = 2; h = 10; break;
                case Kind.Snow: color = new Color(1f, 1f, 1f, 0.85f); w = h = Random.value < 0.3f ? 4 : 2; break;
                case Kind.Dust: color = new Color(1f, 0.95f, 0.8f, 0f); w = h = Random.value < 0.18f ? 2 : 1; break;
                default: color = new Color(1f, 0.82f, 0.88f, 0.95f); w = 4; h = 2; break;
            }
            d.img = Ui.Box(root, "Drop", 0, 0, w, h, color);
            d.img.rectTransform.anchorMin = d.img.rectTransform.anchorMax = new Vector2(0, 0);
            Respawn(d, anywhere);
            return d;
        }

        void Respawn(Drop d, bool anywhere)
        {
            float x = Random.Range(-40f, Ui.W + 40f);
            float y = anywhere ? Random.Range(0f, Ui.H) : Ui.H + Random.Range(4f, 40f);
            d.pos = new Vector2(x, y);
            d.phase = Random.value * 10f;
            switch (kind)
            {
                case Kind.Rain: d.vel = new Vector2(-40f, -Random.Range(420f, 520f)); break;
                case Kind.Snow: d.vel = new Vector2(Random.Range(-6f, 6f), -Random.Range(14f, 30f)); break;
                case Kind.Dust:
                    // 햇빛 줄기 안(없으면 화면 위쪽)에서 아주 천천히 떠다닌다. 큰 알갱이(가까운 것)는 조금 빠르다
                    for (int tries = 0; tries < 12; tries++)
                    {
                        d.pos = new Vector2(Random.Range(0f, Ui.W), Random.Range(Ui.H * 0.15f, Ui.H));
                        if (BeamLight(d.pos) > 0.3f) break;
                    }
                    float near = d.img.rectTransform.sizeDelta.x > 1.5f ? 1.8f : 1f;
                    d.vel = new Vector2(Random.Range(-2.5f, 2.5f), Random.Range(-2.5f, 1f)) * near;
                    break;
                default: d.vel = new Vector2(Random.Range(18f, 34f), -Random.Range(16f, 28f)); break;
            }
        }

        void Update()
        {
            if (drops.Count == 0) return;
            float dt = Time.unscaledDeltaTime;
            foreach (var d in drops)
            {
                d.phase += dt;
                var v = d.vel;
                if (kind == Kind.Snow) v.x += Mathf.Sin(d.phase * 1.3f) * 10f;
                if (kind == Kind.Petals) v.x += Mathf.Sin(d.phase * 2f) * 14f;
                if (kind == Kind.Dust)
                {
                    // 공기 흐름에 실린 듯 느리게 휘돌고(두 개의 사인), 빛 줄기 안에서만 반짝인다
                    v.x += Mathf.Sin(d.phase * 0.53f + d.vel.y) * 2.2f;
                    v.y += Mathf.Sin(d.phase * 0.71f + d.vel.x) * 2.8f;
                    float life = Mathf.Repeat(d.phase, 9f) / 9f;
                    float twinkle = 0.75f + 0.25f * Mathf.Sin(d.phase * 3.1f + d.vel.x * 5f);
                    var col = d.img.color;
                    col.a = Mathf.Round(Mathf.Sin(life * Mathf.PI) * twinkle * BeamLight(d.pos) * 0.85f * 8f) / 8f;
                    d.img.color = col;
                    if (life < dt / 9f) Respawn(d, true);
                }
                d.pos += v * dt;
                if (d.pos.y < -12f || d.pos.x > Ui.W + 50f || d.pos.x < -50f) Respawn(d, false);
                d.img.rectTransform.anchoredPosition = new Vector2(Mathf.Round(d.pos.x / 2f) * 2f, Mathf.Round(d.pos.y / 2f) * 2f);
            }
        }
    }
}

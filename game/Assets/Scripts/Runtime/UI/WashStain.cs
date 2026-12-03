using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PixelVN.UI
{
    /// <summary>
    /// 물에 젖어 바랜 글씨 (2026-11-30, 진한 잉크 얼룩 InkBlot을 대신함).
    /// 글씨 자리에 물이 번져 누런 얼룩이 지고, 얼룩 안의 글씨는 옅어지며 군데군데 지워져 읽을 수 없게 된다.
    /// 가장자리에는 물이 마른 자국(갈색 테)이 남는다.
    /// 두 장으로 그린다: Under(얼룩 바탕, 글씨 밑)와 Over(글씨를 지우는 얼룩색 조각과 테, 글씨 위).
    /// 같은 seed면 같은 모양. Show(k)로 번지는 정도(0~1)를 준다.
    /// </summary>
    public sealed class WashStain
    {
        readonly int w, h;
        readonly float[] arrival;
        readonly Color32[] under, over;
        readonly Texture2D underTex, overTex;
        static readonly Color32 Clear = new Color32(0, 0, 0, 0);

        /// <summary>얼룩 안 글씨에 쓸 바랜 잉크색.</summary>
        public readonly Color32 FadedInk;

        /// <param name="textX">글씨가 시작하는 x</param>
        /// <param name="textW">글씨 너비 (얼룩이 이만큼을 덮도록 자란다)</param>
        /// <param name="cover">얼룩 안 글씨가 지워지는 비율</param>
        public WashStain(int w, int h, int seed, int textX, int textW, Color32 paper, Color32 ink, float cover = 0.5f)
        {
            this.w = w; this.h = h;
            var rng = new System.Random(seed);
            Color32 stain = Color32.Lerp(paper, new Color32(0xC9, 0xB0, 0x80, 0xFF), 0.28f);
            Color32 rim = Color32.Lerp(paper, new Color32(0xA8, 0x84, 0x50, 0xFF), 0.5f);
            FadedInk = Color32.Lerp(ink, stain, 0.35f);

            // 얼룩: 글씨를 따라 놓은 씨앗에서 한 칸씩 번진다 (세로로는 덜 번짐)
            arrival = new float[w * h];
            for (int i = 0; i < arrival.Length; i++) arrival[i] = 2f;
            var open = new List<(float key, int idx)>();
            textW = Mathf.Clamp(textW, 8, w);
            int seeds = Mathf.Max(2, textW / 8);
            for (int s = 0; s < seeds; s++)
            {
                int x = Mathf.Clamp(textX + (int)((s + 0.5f) * textW / seeds) + rng.Next(-2, 3), 1, w - 2);
                int y = Mathf.Clamp(h / 2 + rng.Next(-1, 2), 1, h - 2);
                open.Add(((float)rng.NextDouble() * 0.1f, y * w + x));
            }
            int target = Mathf.Min((w - 2) * (h - 2), Mathf.RoundToInt((textW + 8 + rng.Next(0, 6)) * (h - 3) * 0.92f)), placed = 0;
            var done = new bool[w * h];
            while (open.Count > 0 && placed < target)
            {
                int best = 0;
                for (int i = 1; i < open.Count; i++) if (open[i].key < open[best].key) best = i;
                var (key, idx) = open[best];
                open.RemoveAt(best);
                if (done[idx]) continue;
                done[idx] = true;
                arrival[idx] = placed / (float)target;
                placed++;
                int cx = idx % w, cy = idx / w;
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int nx = cx + dx, ny = cy + dy;
                    if (nx < 1 || ny < 1 || nx >= w - 1 || ny >= h - 1) continue;   // 둘레 1px은 비워 둔다: 얼룩 끝이 늘 둥글게
                    int n = ny * w + nx;
                    if (done[n]) continue;
                    // 세로로는 덜 번지고, 글씨 줄에서 멀수록 더 덜 번진다
                    float far = Mathf.Abs(ny - h / 2f) / (h / 2f);
                    open.Add((key + (float)rng.NextDouble() * (dy != 0 ? 1.8f + far * 2f : 1f), n));
                }
            }

            // 지우는 조각: 2px 덩어리 무늬 + 낱알 (덩어리째 지워져야 글씨가 끊겨 보인다)
            var block = new Dictionary<int, float>();
            under = new Color32[w * h];
            over = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, ti = (h - 1 - y) * w + x;   // 텍스처는 아래에서 위로
                    if (!done[i]) { under[ti] = over[ti] = Clear; continue; }
                    under[ti] = stain;
                    bool edge = false;
                    foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        if (!done[ny * w + nx]) edge = true;
                    }
                    if (edge && rng.NextDouble() < 0.8) { over[ti] = rim; continue; }
                    int b = (y / 2) * 1000 + x / 2;
                    if (!block.TryGetValue(b, out var bv)) block[b] = bv = (float)rng.NextDouble();
                    over[ti] = bv * 0.6f + (float)rng.NextDouble() * 0.4f < cover ? stain : Clear;
                }
            underTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            overTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Show(1f);
        }

        /// <summary>번진 정도 0~1만큼 보여 준다.</summary>
        public void Show(float k)
        {
            var u = new Color32[w * h];
            var o = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int ti = (h - 1 - y) * w + x;
                    bool on = arrival[y * w + x] <= k;
                    u[ti] = on ? under[ti] : Clear;
                    o[ti] = on ? over[ti] : Clear;
                }
            underTex.SetPixels32(u); underTex.Apply();
            overTex.SetPixels32(o); overTex.Apply();
        }

        /// <summary>얼룩 바탕을 놓는다 (글씨보다 먼저).</summary>
        public Image PlaceUnder(Transform parent, float x, float y) => Put(parent, "WashUnder", x, y, underTex);

        /// <summary>글씨를 지우는 조각과 테를 놓는다 (글씨보다 나중에).</summary>
        public Image PlaceOver(Transform parent, float x, float y) => Put(parent, "WashOver", x, y, overTex);

        Image Put(Transform parent, string name, float x, float y, Texture2D tex)
        {
            var img = Ui.Box(parent, name, x, y, w, h, Color.white);
            img.sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            img.raycastTarget = false;
            return img;
        }
    }
}

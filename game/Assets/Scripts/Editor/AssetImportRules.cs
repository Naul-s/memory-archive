using UnityEditor;
using UnityEngine;

namespace PixelVN.EditorTools
{
    /// <summary>
    /// 그림과 소리를 넣으면 설정을 저절로 맞춘다 (docs/12 7절).
    ///   Resources/Art/...   Sprite, Point 필터, 압축 없음, 밉맵 없음 (픽셀이 번지지 않게)
    ///   Resources/Audio/bgm  스트리밍, Vorbis (긴 곡을 통째로 메모리에 풀지 않게)
    ///   Resources/Audio/amb  메모리에 압축해 둠, Vorbis
    ///   Resources/Audio/se, ui  짧은 소리는 풀어 둠 (바로 울리게)
    /// </summary>
    public sealed class AssetImportRules : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/Art/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.filterMode = FilterMode.Point;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = false;
            ti.spritePixelsPerUnit = 100;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.maxTextureSize = 2048;
            // 보리는 누르는 자리를 그림의 불투명한 픽셀로 판정하므로 읽을 수 있어야 한다 (StageDirector.TryPet)
            ti.isReadable = assetPath.Contains("/Art/ch/bori/");
            // UI 그림은 9조각으로 늘린다. 테두리(왼, 아래, 오른, 위)는 art/ui/make_ui.py 의 그림과 맞춘다
            if (assetPath.Contains("/Resources/Art/ui/"))
            {
                string name = System.IO.Path.GetFileNameWithoutExtension(assetPath);
                if (UiBorders.TryGetValue(name, out var b)) ti.spriteBorder = b;
            }
        }

        static readonly System.Collections.Generic.Dictionary<string, Vector4> UiBorders = new System.Collections.Generic.Dictionary<string, Vector4>
        {
            { "window", new Vector4(6, 8, 8, 6) },
            { "nb_postit", new Vector4(3, 5, 3, 3) },
            { "ledger", new Vector4(6, 9, 9, 6) },
            { "dialogue", new Vector4(16, 4, 4, 3) },
            { "tab", new Vector4(3, 3, 3, 0) },
            { "tab_hover", new Vector4(3, 3, 3, 0) },
            { "nameplate_haru", new Vector4(10, 4, 3, 4) },
            { "nameplate_yeoreum", new Vector4(10, 4, 3, 4) },
            { "nameplate_gaeul", new Vector4(10, 4, 3, 4) },
            { "nameplate_bori", new Vector4(10, 4, 3, 4) },
            { "nameplate_teacher", new Vector4(10, 4, 3, 4) },
            { "nameplate_mom", new Vector4(10, 4, 3, 4) },
            { "nameplate_grandma", new Vector4(10, 4, 3, 4) },
            { "nameplate_default", new Vector4(10, 4, 3, 4) },
            { "button", new Vector4(3, 3, 3, 3) },
            { "button_hover", new Vector4(3, 3, 3, 3) },
            { "button_press", new Vector4(3, 3, 3, 3) },
            // 타이틀 단추: 기차표 모양. 왼쪽 아이콘 칸과 양끝 반원 홈이 늘어나지 않게 왼쪽 15px·오른쪽 6px, 높이는 그대로(22) (art/title/make_logo_tag.py)
            { "title_btn", new Vector4(15, 0, 6, 0) },
            { "title_btn_hover", new Vector4(15, 0, 6, 0) },
            { "title_btn_press", new Vector4(15, 0, 6, 0) },
            { "title_btn_off", new Vector4(15, 0, 6, 0) },
            { "tag", new Vector4(14, 4, 4, 4) },
            { "tag_hover", new Vector4(14, 4, 4, 4) },
            { "nameplate", new Vector4(10, 4, 3, 4) },
        };

        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Resources/Audio/")) return;
            var ai = (AudioImporter)assetImporter;
            var s = ai.defaultSampleSettings;
            if (assetPath.Contains("/Audio/bgm/"))
            {
                s.loadType = AudioClipLoadType.Streaming;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.6f;
            }
            else if (assetPath.Contains("/Audio/amb/"))
            {
                s.loadType = AudioClipLoadType.CompressedInMemory;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.5f;
            }
            else
            {
                s.loadType = AudioClipLoadType.DecompressOnLoad;
                s.compressionFormat = AudioCompressionFormat.Vorbis;
                s.quality = 0.7f;
                ai.forceToMono = true;
            }
            ai.defaultSampleSettings = s;
            ai.loadInBackground = assetPath.Contains("/Audio/bgm/");
        }
    }
}

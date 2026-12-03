"""스탠딩을 실제 게임 화면(내부 480x270, 4배 = 1920x1080)에 올려 보는 목업.
python art/pipeline/screen_mock.py
출력: records/pixellab/compare/haru_screen_mock.png (위: ④ 2배 픽셀, 아래: 안 A 1배 픽셀), haru_proflash_lineup.png
"""
import pathlib, sys
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, str(pathlib.Path(__file__).parent))
from compare_sheet import strip_bg, n_colors, REFS, REC, OUT

FONT = "C:/Windows/Fonts/malgun.ttf"


def screen(sprite, k, label):
    W, H = 480, 270
    s = Image.new("RGBA", (W, H), (196, 214, 226, 255))
    d = ImageDraw.Draw(s)
    d.rectangle((0, 170, W, H), fill=(170, 186, 196, 255))  # 바닥 쪽 띠 (배경 자리)
    sp = sprite.resize((sprite.width * k, sprite.height * k), Image.NEAREST)
    s.alpha_composite(sp, ((W - sp.width) // 2, 12))  # 정수리 위 여백 12px, 아래는 화면 밖으로 잘림
    d.rectangle((16, 200, W - 16, H - 10), fill=(30, 34, 52, 235), outline=(150, 170, 200, 255))
    d.text((26, 204), "???", font=ImageFont.truetype(FONT, 11), fill=(240, 240, 250))
    d.text((26, 222), label, font=ImageFont.truetype(FONT, 11), fill=(230, 230, 240))
    return s.resize((W * 4, H * 4), Image.NEAREST)


def main():
    a = strip_bg(Image.open(REC / "pixellab/output/4_proflash_palette/d1_galge_s11.png"))[0]
    b = strip_bg(Image.open(REC / "haru_pix/mood/d1_galge_s11_1x.png"))[0]
    top = screen(a, 2, f"④ Pro Flash {a.width}×{a.height}px를 2배로 표시 (아트 1픽셀 = 화면 8픽셀)")
    bot = screen(b, 1, f"안 A {b.width}×{b.height}px를 1배로 표시 (아트 1픽셀 = 화면 4픽셀)")
    m = Image.new("RGB", (1920, 1080 * 2 + 20), (255, 255, 255))
    m.paste(top.convert("RGB"), (0, 0)); m.paste(bot.convert("RGB"), (0, 1100))
    m.save(OUT / "haru_screen_mock.png")

    ims = [strip_bg(Image.open(REC / f"pixellab/output/4_proflash_palette/{n}.png"))[0] for n in REFS]
    f = ImageFont.truetype(FONT, 20)
    L = Image.new("RGBA", (sum(i.width * 4 + 30 for i in ims) + 20, 150 * 4 + 60), (228, 228, 222, 255))
    d = ImageDraw.Draw(L); x = 20
    for n, i in zip(REFS, ims):
        L.alpha_composite(i.resize((i.width * 4, i.height * 4), Image.NEAREST), (x, 10))
        d.text((x, 150 * 4 + 20), f"{n}  {i.width}×{i.height} · {n_colors(i)}색", font=f, fill=(30, 30, 40))
        x += i.width * 4 + 30
    L.convert("RGB").save(OUT / "haru_proflash_lineup.png")
    print("ok")


if __name__ == "__main__":
    main()

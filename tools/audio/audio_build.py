# -*- coding: utf-8 -*-
"""게임 소리 만들기: 받아 둔 CC0·PD·CC BY 파일을 다듬어 game/Assets/Resources/Audio 아래에 넣는다.
- se  : 앞뒤 무음을 자르고, 길이를 줄이고, 끝을 페이드, 최대 음량 -3dB
- amb : 가운데 구간을 잘라 앞뒤를 겹쳐(크로스페이드) 끊김 없이 돌게, 평균 음량 맞춤
- ui  : se와 같지만 짧고 작게
- bgm : mp3를 그대로 복사 (Unity가 가져올 때 압축)
출처와 라이선스는 CREDITS.md 로 남긴다."""
import io, os, shutil, sys, time, urllib.parse, urllib.request
import numpy as np
import av
from scipy.io import wavfile
from scipy.signal import resample_poly

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..")).replace("\\", "/") + "/"
DL = ROOT + "_downloads/"
OUT = ROOT + "game/Assets/Resources/Audio/"
CM = DL + "commons/"
SR = 44100
UA = {"User-Agent": "pixel-vn-asset-fetch/0.1 (personal game project)"}

K_IF = DL + "x_kenney-interface-sounds/"
K_UI = DL + "x_kenney-ui-audio/"
K_RPG = DL + "x_kenney-rpg-audio-for-godot/"
K_IMP = DL + "x_kenney-impact-sounds-for-godot/"


def find(base, name):
    for d, _, fs in os.walk(base):
        if name in fs:
            return os.path.join(d, name)
    raise FileNotFoundError(base + name)


def commons(fname):
    """위키미디어 공용 파일을 받아 둔다(이미 있으면 그대로)."""
    os.makedirs(CM, exist_ok=True)
    local = CM + fname
    if os.path.exists(local) and os.path.getsize(local) > 0:
        return local
    url = "https://commons.wikimedia.org/wiki/Special:FilePath/" + urllib.parse.quote(fname)
    for attempt in range(4):
        try:
            data = urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=120).read()
            open(local, "wb").write(data)
            time.sleep(2.0)
            return local
        except Exception as e:
            print("  재시도", fname, e)
            time.sleep(10 * (attempt + 1))
    raise RuntimeError("받지 못함: " + fname)


def load(path):
    """아무 형식이나 읽어서 float32 (채널, 샘플), 44.1kHz로."""
    c = av.open(path)
    st = c.streams.audio[0]
    rs = av.AudioResampler(format="fltp", layout="stereo", rate=SR)
    chunks = []
    for fr in c.decode(st):
        for o in rs.resample(fr):
            chunks.append(o.to_ndarray())
    for o in rs.resample(None):
        chunks.append(o.to_ndarray())
    c.close()
    return np.concatenate(chunks, axis=1).astype(np.float32)


def trim_silence(x, thr_db=-45):
    env = np.abs(x).max(axis=0)
    thr = 10 ** (thr_db / 20) * max(env.max(), 1e-9)
    idx = np.where(env > thr)[0]
    if len(idx) == 0:
        return x
    a = max(0, idx[0] - int(0.01 * SR))
    b = min(x.shape[1], idx[-1] + int(0.05 * SR))
    return x[:, a:b]


def fade(x, fin=0.005, fout=0.08):
    n = x.shape[1]
    a, b = int(fin * SR), int(fout * SR)
    if a: x[:, :a] *= np.linspace(0, 1, a)
    if b and b < n: x[:, -b:] *= np.linspace(1, 0, b)
    return x


def peak(x, db=-3.0):
    m = np.abs(x).max()
    return x * (10 ** (db / 20) / m) if m > 0 else x


def rms_norm(x, db=-20.0):
    r = np.sqrt(np.mean(x ** 2))
    x = x * (10 ** (db / 20) / r) if r > 0 else x
    m = np.abs(x).max()
    return x * (0.95 / m) if m > 0.95 else x


def loud(x, db):
    """짧은 소리와 긴 소리를 같은 크기로 듣게: 30ms 구간 RMS의 최댓값을 db로 맞추고, 최대값이 -1dB를 넘지 않게 누른다."""
    m = x.mean(axis=0)
    w = max(1, int(0.03 * SR))
    if len(m) < w:
        r = np.sqrt(np.mean(m ** 2))
    else:
        c = np.convolve(m ** 2, np.ones(w) / w, mode="valid")
        r = np.sqrt(c.max())
    if r <= 0:
        return x
    x = x * (10 ** (db / 20) / r)
    pk = np.abs(x).max()
    lim = 10 ** (-1 / 20)
    return x * (lim / pk) if pk > lim else x


def lowpass(x, hz):
    from scipy.signal import butter, lfilter
    b, a = butter(2, hz / (SR / 2), btype="low")
    return lfilter(b, a, x, axis=1).astype(np.float32)


TARGET = {"se": -15.0, "ui": -21.0}
DEFAULT_GAIN = {"se": -3.0, "ui": -10.0}


def save(x, path, mono=True):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    y = x.mean(axis=0) if mono else x.T
    wavfile.write(path, SR, (np.clip(y, -1, 1) * 32767).astype(np.int16))


def se(src, out, start=0.0, maxlen=2.5, gain_db=None, speed=1.0, fout=0.12, kind="se", lp=None, lead_db=-45):
    """gain_db: 그 종류의 기본값보다 얼마나 크게/작게 (기본값 se -3, ui -10 기준의 차이로 쓴다). lp: 고음을 깎는 저역 통과(Hz).
    lead_db: 앞 무음을 자르는 기준. 소리가 늦게 들리면 높인다 (보리 울음 -24)."""
    if gain_db is None:
        gain_db = DEFAULT_GAIN[kind]
    x = load(src)
    x = x[:, int(start * SR):]
    x = trim_silence(x, lead_db)
    if lead_db > -45:
        x = x[:, int(0.008 * SR):] if x.shape[1] > int(0.05 * SR) else x   # 앞에 남겨 두는 10ms 여유도 줄인다
    if speed != 1.0:
        up, down = (100, int(100 * speed))
        x = resample_poly(x, up, down, axis=1).astype(np.float32)
    if lp:
        x = lowpass(x, lp)
    x = x[:, : int(maxlen * SR)]
    x = fade(x, 0.003, fout)
    x = loud(x, TARGET[kind] + (gain_db - DEFAULT_GAIN[kind]))
    save(x, OUT + kind + "/" + out + ".wav")
    print("  %s/%s  %.2fs" % (kind, out, x.shape[1] / SR))


def amb(src, out, start=None, length=24.0, xfade=3.0, db=-22.0):
    x = load(src)
    n = x.shape[1]
    L, X = int(length * SR), int(xfade * SR)
    if n < L + X:
        L = n - X - 1
    s = int(start * SR) if start is not None else max(0, (n - L - X) // 2)
    seg = x[:, s:s + L + X].copy()
    # 끝 X 샘플을 처음 X 샘플 위로 겹쳐서, 끝에서 처음으로 넘어갈 때 이음매가 없게 한다
    head, tail = seg[:, :X], seg[:, L:L + X]
    w = np.linspace(0, 1, X)
    seg[:, :X] = head * w + tail * (1 - w)
    seg = seg[:, :L]
    seg = rms_norm(seg, db)
    save(seg, OUT + "amb/" + out + ".wav", mono=False)
    print("  amb/%s  %.1fs" % (out, seg.shape[1] / SR))


def concat_steps(files, out, gap=0.28, count=8):
    parts = []
    for i in range(count):
        x = trim_silence(load(files[i % len(files)]))[:, : int(0.25 * SR)]
        parts.append(fade(x, 0.002, 0.03))
        parts.append(np.zeros((2, int(gap * SR)), np.float32))
    x = np.concatenate(parts, axis=1)
    x = fade(peak(x, -4), 0.0, 0.4)
    save(x, OUT + "se/" + out + ".wav")
    print("  se/%s  %.2fs" % (out, x.shape[1] / SR))


def vibrate(out):
    """휴대폰 진동: 모터 소리는 실제로도 단순한 웅웅거림이라 코드로 만들어도 자연스럽다."""
    t = np.arange(int(1.6 * SR)) / SR
    buzz = np.sign(np.sin(2 * np.pi * 168 * t)) * 0.5 + np.sin(2 * np.pi * 336 * t) * 0.3
    buzz += np.random.default_rng(1).normal(0, 0.08, len(t))
    env = ((t % 0.8) < 0.45).astype(np.float32)
    env = np.convolve(env, np.ones(200) / 200, mode="same")
    # 책상 위에서 울리는 느낌: 낮은 대역만 남김
    from scipy.signal import butter, lfilter
    b, a = butter(2, [120 / (SR / 2), 1600 / (SR / 2)], btype="band")
    y = lfilter(b, a, buzz * env).astype(np.float32)
    x = np.stack([y, y])
    save(peak(x, -6), OUT + "se/" + out + ".wav")
    print("  se/%s (code)" % out)


def bgm(src, out):
    os.makedirs(OUT + "bgm", exist_ok=True)
    shutil.copyfile(src, OUT + "bgm/" + out + ".mp3")
    print("  bgm/%s" % out)


if __name__ == "__main__":
    only = set(sys.argv[1:])
    def want(k): return not only or k in only

    if want("bgm"):
        print("[bgm]")
        KV = DL + "x_kevin/"
        RO = DL + "x_roskovair/"
        bgm(KV + "Morning.mp3", "spring_theme")
        bgm(KV + "Life of Riley.mp3", "summer_theme")
        bgm(KV + "Autumn Day.mp3", "autumn_theme")
        bgm(RO + "AJP 2 Well of Stars repeat w fadeout 4m18s.mp3", "winter_theme")
        bgm(RO + "AJP 1 Reaching Mid-dream intro only repeating 3m35s.mp3", "haru_theme")
        bgm(KV + "Ishikari Lore.mp3", "festival_theme")
        bgm(KV + "Daily Beetle.mp3", "sports_day")
        bgm(RO + "AJP 3 Constellate repeating w fadeout 3m34s.mp3", "sea_theme")
        bgm(KV + "Dreamer.mp3", "ending_gaeul")
        bgm(RO + "AJ1 Reaching Mid-dream 3m37s.mp3", "title")
        bgm(KV + "Heartwarming.mp3", "ending_card")

    if want("se"):
        print("[se]")
        # 문 여는 소리: 베란다 미닫이(쇳소리가 섞임) 대신 나무 문을 조금 낮고 부드럽게 (2026-12-02, 사용자: 게임과 안 어울림)
        se(find(K_RPG, "door_open_2.ogg"), "door_slide", maxlen=1.2, speed=0.92, lp=5000, gain_db=-5)
        se(find(K_IMP, "impact_soft_medium_001.ogg"), "item_drop", maxlen=0.6, gain_db=-4)
        # 보리 울음: 누르자마자 들리게 앞의 숨소리 구간을 깎는다
        se(commons("Meow_of_a_pleading_cat.oga"), "cat_meow", maxlen=1.6, lead_db=-22)
        se(find(K_RPG, "door_close_4.ogg"), "door_slam", maxlen=1.5)
        se(commons("Westminster-and-one-o-clock.ogg"), "bell", maxlen=9.0, fout=1.5, gain_db=-5)
        se(find(K_RPG, "metal_latch.ogg"), "lock_open", maxlen=1.0)
        se(find(K_RPG, "metal_click.ogg"), "key_turn", maxlen=1.0)
        se(commons("Knock_on_door.wav"), "knock", maxlen=1.6)
        se(find(K_IF, "click_002.wav"), "stopwatch_click", maxlen=0.4, gain_db=-6, lp=6000)
        se(commons("218318_splicesound_referee-whistle-blow-gymnasium.wav"), "whistle", maxlen=1.6, gain_db=-5)
        se(commons("Taiwan_railways_EP727_train_cars_sounds.ogg"), "train_run", maxlen=6.0, fout=1.5, gain_db=-6)
        se(commons("Abashiri_bus_Ki200F_0091.OGG"), "bus_arrive", maxlen=5.0, fout=1.0, gain_db=-6)
        se(commons("Holga_shuttersound.ogg"), "shutter", maxlen=0.8)
        steps = [find(K_IMP, "footstep_concrete_00%d.ogg" % i) for i in range(5)]
        concat_steps(steps, "running", gap=0.22, count=8)
        concat_steps(steps, "running_rain", gap=0.24, count=8)
        se(commons("Rain_against_the_window.ogg"), "rain", maxlen=5.0, fout=1.5, gain_db=-8)
        se(find(K_IF, "switch_003.wav"), "pin_click", maxlen=0.4, gain_db=-6, lp=5000)
        se(commons("Slow_starting_applause.ogg"), "crowd_cheer", start=4.0, maxlen=4.0, fout=1.5, gain_db=-6)
        se(commons("Ocean_Waves_on_a_Tropical_Beach.ogg"), "waves", start=20.0, maxlen=6.0, fout=2.0, gain_db=-8)
        se(find(K_IMP, "impact_glass_heavy_000.ogg"), "vase_drop", maxlen=1.5)
        se(find(K_IMP, "impact_bell_heavy_001.ogg"), "train_bell", maxlen=2.0, gain_db=-8)
        se(find(K_IF, "confirmation_001.wav"), "timer_beep", maxlen=0.8, gain_db=-8, lp=4000)
        se(commons("Rain_and_thunder.ogg"), "thunder", maxlen=4.0, fout=1.5)
        se(find(K_IMP, "impact_metal_heavy_000.ogg"), "starter_pistol", maxlen=0.8)
        se(find(K_RPG, "book_place_1.ogg"), "stamp", maxlen=0.6)
        se(find(K_IMP, "impact_soft_heavy_000.ogg"), "rumble_low", maxlen=2.0, speed=0.6, fout=0.8)
        se(find(K_IF, "maximize_006.wav"), "power_up", maxlen=1.0, gain_db=-8)
        se(find(K_IF, "minimize_006.wav"), "power_down", maxlen=1.0, gain_db=-8)
        vibrate("phone_vibrate")
        se(commons("Telephone.ogg"), "phone_ring", maxlen=4.0, fout=0.8, gain_db=-8)
        se(find(K_RPG, "book_flip_1.ogg"), "paper_rustle", maxlen=1.0, lead_db=-26)
        se(find(K_RPG, "book_flip_2.ogg"), "paper", maxlen=1.0)
        se(commons("Fireworks_in_distance_1.ogg"), "firework", maxlen=4.0, fout=1.2)
        se(find(K_IMP, "impact_plank_medium_001.ogg"), "desk_slam", maxlen=1.0)
        se(find(K_RPG, "creak_2.ogg"), "desk_drag", maxlen=1.2, speed=1.3)
        se(find(K_RPG, "creak_3.ogg"), "chair_scrape", maxlen=1.0, speed=1.4)
        se(find(K_RPG, "creak_1.ogg"), "creak", maxlen=1.5)
        se(find(K_IMP, "impact_metal_medium_000.ogg"), "bucket_drop", maxlen=1.2)

    if want("amb"):
        print("[amb]")
        amb(commons("Rain_against_the_window.ogg"), "rain")
        amb(commons("Ocean_Waves_on_a_Tropical_Beach.ogg"), "waves", db=-21)
        amb(commons("Southeastern_465043_between_New_Cross_and_Lee,_Jan_2022.ogg"), "train", db=-24)
        amb(commons("Bus_drive_ambience_with_talk.ogg"), "bus", db=-25)
        amb(commons("Karlova_0001.ogg"), "street", db=-26)
        amb(commons("Karlova_0001.ogg"), "festival", start=60.0, db=-22)
        amb(commons("Douzen_kids_on_playground.ogg"), "schoolyard", db=-28)
        amb(commons("Chorus_Cicada_singing.ogg"), "cicada", db=-26)

    if want("ui"):
        print("[ui]")
        def ui(src, out, g=-10, ml=0.5, sp=1.0, lp=None): se(src, out, maxlen=ml, gain_db=g, fout=0.04, kind="ui", speed=sp, lp=lp)
        # 대사 넘김: 아주 짧고 낮은 나무 톡 (전에는 높은 딸깍)
        ui(find(K_IMP, "impact_wood_light_001.ogg"), "advance", g=-19, ml=0.12, sp=0.85, lp=3500)
        # 단추: 나무 톡 / 마우스 올림: 거의 안 들리는 발끝 소리
        ui(find(K_IMP, "impact_wood_medium_001.ogg"), "click", g=-12, ml=0.15, lp=4000)
        ui(find(K_IMP, "footstep_wood_001.ogg"), "hover", g=-22, ml=0.08, lp=3000)
        # 선택지를 골랐을 때: 조금 무게 있는 판자 소리 / 고른 꼬리표가 튈 때: 부드러운 퉁
        ui(find(K_IMP, "impact_plank_medium_001.ogg"), "choose", g=-11, ml=0.25, sp=0.9, lp=3500)
        ui(find(K_IMP, "impact_soft_medium_001.ogg"), "pop", g=-12, ml=0.3)
        # 메뉴 열고 닫기(Esc): 전자음 대신 공책을 펴고 덮는 소리
        ui(find(K_RPG, "book_flip_3.ogg"), "open", g=-13, ml=0.45, lp=6000)
        ui(find(K_RPG, "book_place_2.ogg"), "close", g=-13, ml=0.4, lp=5000)
        ui(find(K_IF, "pluck_001.wav"), "word", g=-12, ml=0.8, sp=0.75, lp=3500)
        ui(find(K_IF, "confirmation_001.wav"), "save", g=-13, ml=0.6, lp=3500)
        ui(find(K_RPG, "cloth_2.ogg"), "give", g=-10, ml=0.6)
        ui(find(K_IF, "bong_001.wav"), "ending", g=-10, ml=2.0)
        ui(find(K_RPG, "book_open.ogg"), "book_open", g=-10, ml=0.9)
        ui(find(K_RPG, "book_close.ogg"), "book_close", g=-10, ml=0.9)
        se(find(K_RPG, "book_flip_1.ogg"), "page", maxlen=0.6, gain_db=-11, fout=0.04, kind="ui", lead_db=-26)
        ui(find(K_RPG, "book_flip_2.ogg"), "page2", g=-11, ml=0.6)
        ui(find(K_RPG, "cloth_1.ogg"), "whoosh", g=-12, ml=0.5)
        # 반짝임(하트, 물건 받기): 유리 소리를 한 옥타브쯤 낮추고 고음을 깎아 부드러운 종소리로
        ui(find(K_IF, "glass_002.wav"), "sparkle", g=-14, ml=1.0, sp=0.55, lp=3000)
        ui(find(K_IF, "glass_005.wav"), "sparkle2", g=-14, ml=1.0, sp=0.55, lp=3000)
        ui(find(K_IF, "confirmation_004.wav"), "return", g=-12, ml=1.4, sp=0.8, lp=3500)
        ui(find(K_IF, "maximize_006.wav"), "chapter", g=-13, ml=1.2, lp=3500)
        ui(find(K_IF, "scratch_002.wav"), "pen", g=-14, ml=0.6, lp=5000)
        # 말소리 블립과 이름 적기: 높은 틱 대신 낮은 나무 톡 (사람마다 음높이는 코드에서 바꾼다)
        ui(find(K_IMP, "impact_wood_light_004.ogg"), "blip", g=-22, ml=0.06, lp=3000)
        ui(find(K_IMP, "impact_wood_light_002.ogg"), "toggle", g=-14, ml=0.15, lp=3500)

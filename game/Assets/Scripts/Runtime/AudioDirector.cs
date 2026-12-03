using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PixelVN
{
    /// <summary>
    /// 배경음, 환경음, 효과음, UI 소리. 파일이 없으면 한 번만 알리고 넘어간다.
    ///   배경음  Resources/Audio/bgm/{ID}    (#bgm:ID, 곡이 바뀌면 앞 곡이 줄어들며 넘어감)
    ///   환경음  Resources/Audio/amb/{ID}    (배경 ID를 보고 저절로: 빗소리, 파도, 축제 인파 ...)
    ///   효과음  Resources/Audio/se/{ID}     (#se:ID)
    ///   UI      Resources/Audio/ui/{ID}     (버튼, 선택, 페이지 넘김)
    /// 출처와 라이선스는 Resources/Audio/CREDITS.md 에 적는다.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        public static AudioDirector Instance { get; private set; }

        AudioSource bgmA, bgmB, amb, se, ui;
        bool aActive = true;
        readonly HashSet<string> warned = new HashSet<string>();
        Coroutine bgmFade, ambFade;
        public string CurrentBgm { get; private set; } = "";
        public string CurrentAmbient { get; private set; } = "";

        public float bgmVolume = 0.55f, ambVolume = 0.35f, seVolume = 0.95f, uiVolume = 0.75f;   // 2026-12-02: 효과음이 작다는 피드백으로 올림 (파일은 들리는 크기로 맞춤)

        void Awake()
        {
            Instance = this;
            bgmA = NewSource(true);
            bgmB = NewSource(true);
            amb = NewSource(true);
            se = NewSource(false);
            ui = NewSource(false);
        }

        AudioSource NewSource(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.loop = loop;
            s.playOnAwake = false;
            // 반복 소리(배경음·환경음)는 0에서 페이드로 올린다. 한 번 치는 소리(효과음·UI)는 PlayOneShot의 크기가
            // 이 볼륨에 곱해지므로 1이어야 한다 (2026-12-01: 0으로 두어 효과음과 UI 소리가 전혀 안 나던 버그)
            s.volume = loop ? 0f : 1f;
            return s;
        }

        AudioSource restart;
        /// <summary>같은 소리를 누를 때마다 처음부터 다시 낸다 (보리 울음). 앞 소리는 끊는다.</summary>
        public static void Restart(string seId)
        {
            var me = Instance;
            if (me == null) return;
            if (me.restart == null) { me.restart = me.gameObject.AddComponent<AudioSource>(); me.restart.playOnAwake = false; }
            var clip = me.Load("Audio/se/" + seId);
            if (clip == null) return;
            me.restart.Stop();
            me.restart.clip = clip;
            me.restart.volume = me.seVolume;
            me.restart.pitch = UnityEngine.Random.Range(0.97f, 1.04f);
            me.restart.Play();
        }

        AudioSource blip;
        /// <summary>말하는 사람의 목소리 블립 (짧은 똑 소리, 사람마다 음높이가 다름).</summary>
        public static void Blip(float pitch)
        {
            var me = Instance;
            if (me == null) return;
            if (me.blip == null) { me.blip = me.gameObject.AddComponent<AudioSource>(); me.blip.playOnAwake = false; }
            var clip = Resources.Load<AudioClip>("Audio/ui/blip");
            if (clip == null) return;
            me.blip.pitch = pitch * UnityEngine.Random.Range(0.97f, 1.03f);
            me.blip.PlayOneShot(clip, me.uiVolume * 0.8f);
        }

        /// <summary>설정에서 바꾼 크기를 곧바로 적용한다 (0~1).</summary>
        public void SetVolumes(float bgm, float ambient, float effects)
        {
            bgmVolume = 0.55f * bgm;
            ambVolume = 0.35f * ambient;
            seVolume = 0.95f * effects;
            uiVolume = 0.75f * effects;
            if (bgmFade == null && ActiveBgm.isPlaying) ActiveBgm.volume = bgmVolume;
            if (ambFade == null && amb.isPlaying) amb.volume = ambVolume;
        }

        AudioSource ActiveBgm => aActive ? bgmA : bgmB;
        AudioSource IdleBgm => aActive ? bgmB : bgmA;

        public void PlayBgm(string id)
        {
            if (id == "stop") id = "";
            id = id ?? "";
            if (id == CurrentBgm) return;
            CurrentBgm = id;
            if (bgmA == null) return;
            var clip = string.IsNullOrEmpty(id) ? null : Load("Audio/bgm/" + id);
            if (bgmFade != null) StopCoroutine(bgmFade);
            bgmFade = StartCoroutine(CrossBgm(clip, string.IsNullOrEmpty(id) ? 1.6f : 1.2f));
        }

        IEnumerator CrossBgm(AudioClip clip, float seconds)
        {
            var from = ActiveBgm;
            var to = IdleBgm;
            float fromStart = from.volume;
            if (clip != null)
            {
                to.clip = clip;
                to.volume = 0f;
                to.Play();
                aActive = !aActive;
            }
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.Clamp01(t / seconds);
                from.volume = Mathf.Lerp(fromStart, 0f, k);
                if (clip != null) to.volume = Mathf.Lerp(0f, bgmVolume, k);
                yield return null;
            }
            from.Stop();
            from.volume = 0f;
            if (clip != null) to.volume = bgmVolume;
            bgmFade = null;
        }

        /// <summary>배경 ID에 맞는 환경음을 깐다. 같은 환경음이면 그대로 둔다.</summary>
        public void SetAmbientFor(string bgId) => PlayAmbient(AmbientFor(bgId));

        public static string AmbientFor(string bgId)
        {
            if (string.IsNullOrEmpty(bgId)) return "";
            if (bgId.EndsWith("_rain")) return "rain";
            if (bgId.StartsWith("festival_") || bgId == "stand_night") return "festival";
            if (bgId.StartsWith("breakwater_")) return "waves";
            if (bgId == "train_inside") return "train";
            if (bgId.StartsWith("bus_") && bgId != "bus_stop_evening") return "bus";
            // 시장·분식집 골목·거리에는 환경음을 깔지 않는다 (2026-12-02, 사용자: 시끄러운 소리 없애 달라)
            if (bgId == "track_day" || bgId == "track_spring") return "schoolyard";
            if (bgId.StartsWith("hospital_room")) return "ward";
            if (bgId == "airplane_window") return "airplane";
            return "";
        }

        public void PlayAmbient(string id)
        {
            id = id ?? "";
            if (id == CurrentAmbient || amb == null) return;
            CurrentAmbient = id;
            var clip = string.IsNullOrEmpty(id) ? null : Load("Audio/amb/" + id);
            if (ambFade != null) StopCoroutine(ambFade);
            ambFade = StartCoroutine(SwapAmbient(clip));
        }

        IEnumerator SwapAmbient(AudioClip clip)
        {
            float start = amb.volume;
            for (float t = 0; t < 0.6f; t += Time.unscaledDeltaTime) { amb.volume = Mathf.Lerp(start, 0f, t / 0.6f); yield return null; }
            amb.Stop();
            if (clip == null) { amb.volume = 0f; yield break; }
            amb.clip = clip;
            amb.Play();
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime) { amb.volume = Mathf.Lerp(0f, ambVolume, t); yield return null; }
            amb.volume = ambVolume;
        }

        public void PlaySe(string id)
        {
            if (se == null || string.IsNullOrEmpty(id)) return;
            var clip = Load("Audio/se/" + id);
            if (clip != null) se.PlayOneShot(clip, seVolume);
        }

        /// <summary>효과음 폴더(Audio/se)의 소리를 연출 쪽에서 바로 낸다 (예: 물건 접수 도장).</summary>
        public static void SeOnce(string id) { if (Instance != null) Instance.PlaySe(id); }

        /// <summary>UI 소리: click, hover, choose, open, close, page, tag, word ...</summary>
        public static void Ui(string id)
        {
            var me = Instance;
            if (me == null || me.ui == null || string.IsNullOrEmpty(id)) return;
            var clip = me.Load("Audio/ui/" + id);
            if (clip != null) me.ui.PlayOneShot(clip, me.uiVolume);
        }

        AudioClip Load(string path)
        {
            var clip = Resources.Load<AudioClip>(path);
            if (clip == null && warned.Add(path)) Debug.Log("[소리] 아직 파일이 없습니다: Resources/" + path);
            return clip;
        }
    }
}

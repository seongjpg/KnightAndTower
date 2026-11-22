using System.Collections.Generic;
using UnityEngine;

namespace KnightTower.Audio
{
    /// <summary>
    /// 효과음 재생기. 씬에 놓을 필요 없이 처음 재생할 때 스스로 만들어진다.
    /// - AudioSource 풀(기본 24개). 모자라면 가장 오래된 소리를 끊고 재사용
    /// - Cue별 최소 간격·최대 동시 재생 수로 몰림 방지
    /// - Cue의 그룹에 맞는 믹서 그룹으로 출력
    /// - 2D(spatialBlend 0). 화면 좌우 위치에 따라 살짝 좌우로 나눔
    /// </summary>
    public static class SoundPlayer
    {
        class Voice
        {
            public AudioSource Source;
            public SoundCue Cue;
            public float StartTime;
        }

        static readonly List<Voice> voices = new List<Voice>();
        static readonly Dictionary<SoundCue, float> lastPlayed = new Dictionary<SoundCue, float>();
        static Transform root;

        /// <summary>전체 음소거(일시정지 메뉴 등)</summary>
        public static bool Muted { get; set; }

        public static AudioSource Play(SoundCue cue, Vector2 position)
        {
            if (Muted || cue == null || !cue.HasClip) return null;

            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(cue, out float last) && now - last < cue.minInterval) return null;
            if (CountPlaying(cue) >= cue.maxVoices) return null;

            var voice = GetFreeVoice();
            if (voice == null) return null;

            var settings = SoundSettings.Instance;
            var src = voice.Source;
            src.clip = cue.PickClip();
            src.outputAudioMixerGroup = settings != null ? settings.GroupOf(cue.group) : null;
            src.volume = cue.volume * (1f - Random.Range(0f, cue.volumeVariance));
            src.pitch = Random.Range(Mathf.Min(cue.pitchMin, cue.pitchMax), Mathf.Max(cue.pitchMin, cue.pitchMax));
            src.panStereo = cue.panByPosition ? PanOf(position, settings != null ? settings.panAmount : 0.5f) : 0f;
            src.Play();

            voice.Cue = cue;
            voice.StartTime = now;
            lastPlayed[cue] = now;
            return src;
        }

        /// <summary>재생 중인 모든 효과음 정지(씬 전환, 게임 오버 등)</summary>
        public static void StopAll()
        {
            foreach (var v in voices)
                if (v.Source != null) v.Source.Stop();
        }

        static int CountPlaying(SoundCue cue)
        {
            int n = 0;
            for (int i = 0; i < voices.Count; i++)
            {
                var v = voices[i];
                if (v.Cue == cue && v.Source != null && v.Source.isPlaying) n++;
            }
            return n;
        }

        static Voice GetFreeVoice()
        {
            EnsureRoot();
            Voice oldest = null;
            for (int i = 0; i < voices.Count; i++)
            {
                var v = voices[i];
                if (v.Source == null) continue;
                if (!v.Source.isPlaying) return v;
                if (oldest == null || v.StartTime < oldest.StartTime) oldest = v;
            }
            if (oldest != null) oldest.Source.Stop(); // 전부 재생 중이면 가장 오래된 소리를 끊는다
            return oldest;
        }

        static void EnsureRoot()
        {
            if (root != null) return;

            voices.Clear();
            var go = new GameObject("[SoundPlayer]");
            Object.DontDestroyOnLoad(go);
            root = go.transform;

            // 2D 효과음이라 위치는 상관없지만, 리스너가 하나도 없으면 아무 소리도 안 난다
#if UNITY_2023_1_OR_NEWER
            bool hasListener = Object.FindFirstObjectByType<AudioListener>() != null;
#else
            bool hasListener = Object.FindObjectOfType<AudioListener>() != null;
#endif
            if (!hasListener) go.AddComponent<AudioListener>();

            var settings = SoundSettings.Instance;
            int count = settings != null ? settings.voiceCount : 24;
            for (int i = 0; i < count; i++)
            {
                var child = new GameObject("Voice" + i);
                child.transform.SetParent(root, false);
                var src = child.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                voices.Add(new Voice { Source = src });
            }
        }

        static float PanOf(Vector2 position, float amount)
        {
            var cam = Camera.main;
            if (cam == null || !cam.orthographic || amount <= 0f) return 0f;
            float halfWidth = cam.orthographicSize * cam.aspect;
            if (halfWidth <= 0f) return 0f;
            float x = (position.x - cam.transform.position.x) / halfWidth;
            return Mathf.Clamp(x, -1f, 1f) * amount;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            voices.Clear();
            lastPlayed.Clear();
            root = null;
            Muted = false;
        }
    }

    /// <summary>믹서 그룹별 볼륨 조절(설정 화면 슬라이더용). 0~1 → dB로 변환한다.</summary>
    public static class SoundVolume
    {
        static bool warned;

        public static void SetMaster(float linear) => SetParam(SoundSettings.Instance?.masterVolumeParam, linear);
        public static void SetSfx(float linear) => SetParam(SoundSettings.Instance?.sfxVolumeParam, linear);
        public static void Set(SoundGroup group, float linear) => SetParam(SoundSettings.Instance?.ParamOf(group), linear);

        public static float ToDecibel(float linear) => Mathf.Log10(Mathf.Clamp(linear, 0.0001f, 1f)) * 20f;

        static void SetParam(string param, float linear)
        {
            var settings = SoundSettings.Instance;
            if (settings == null || settings.mixer == null || string.IsNullOrEmpty(param)) return;
            if (!settings.mixer.SetFloat(param, ToDecibel(linear)) && !warned)
            {
                warned = true;
                Debug.LogWarning($"[Sound] 믹서에 '{param}' Exposed Parameter가 없습니다. 그룹 Volume을 우클릭해 Expose 후 이름을 맞춰 주세요.");
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => warned = false;
    }
}

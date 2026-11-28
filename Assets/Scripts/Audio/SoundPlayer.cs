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

        /// <summary>효과음 전체 배율. 믹서에 SfxVolume 파라미터가 없을 때 설정창 효과음 볼륨이 여기로 들어온다.</summary>
        public static float VolumeScale { get; set; } = 1f;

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
            src.volume = cue.volume * (1f - Random.Range(0f, cue.volumeVariance)) * VolumeScale;
            src.pitch = Random.Range(Mathf.Min(cue.pitchMin, cue.pitchMax), Mathf.Max(cue.pitchMin, cue.pitchMax));
            src.panStereo = cue.panByPosition ? PanOf(position, settings != null ? settings.panAmount : 0.5f) : 0f;
            // UI 소리(레벨업·카드 선택 등)는 게임이 멈춘 동안(AudioListener.pause)에도 들려야 한다. 풀을 재사용하므로 매번 정한다
            src.ignoreListenerPause = cue.group == SoundGroup.UI;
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
            VolumeScale = 1f;
        }
    }

    /// <summary>믹서 그룹별 볼륨 조절(설정창 슬라이더용). 0~1 → dB로 변환한다.</summary>
    public static class SoundVolume
    {
        static bool warned;
        // 믹서에 없는 파라미터. Unity가 SetFloat마다 경고를 찍으므로 한 번 실패하면 다시 시도하지 않는다
        static readonly HashSet<string> missing = new HashSet<string>();

        public static void SetMaster(float linear) => TrySetMaster(linear);
        public static void SetSfx(float linear) => TrySetSfx(linear);
        public static void Set(SoundGroup group, float linear) => TrySet(group, linear);

        /// <summary>적용됐으면 true. 믹서나 Exposed Parameter가 없으면 false.</summary>
        public static bool TrySetMaster(float linear) => SetParam(SoundSettings.Instance?.masterVolumeParam, linear, true);
        public static bool TrySetSfx(float linear) => SetParam(SoundSettings.Instance?.sfxVolumeParam, linear, true);
        public static bool TrySet(SoundGroup group, float linear, bool warn = true) => SetParam(SoundSettings.Instance?.ParamOf(group), linear, warn);

        public static float ToDecibel(float linear) => Mathf.Log10(Mathf.Clamp(linear, 0.0001f, 1f)) * 20f;

        static bool SetParam(string param, float linear, bool warn)
        {
            var settings = SoundSettings.Instance;
            if (settings == null || settings.mixer == null || string.IsNullOrEmpty(param)) return false;
            if (missing.Contains(param)) return false;
            if (settings.mixer.SetFloat(param, ToDecibel(linear))) return true;
            missing.Add(param);
            if (warn && !warned)
            {
                warned = true;
                Debug.LogWarning($"[Sound] 믹서에 '{param}' Exposed Parameter가 없어 코드 볼륨으로 대신합니다. 그룹 Volume을 우클릭해 Expose 후 이름을 맞추면 믹서로 조절됩니다.");
            }
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            warned = false;
            missing.Clear();
        }
    }
}

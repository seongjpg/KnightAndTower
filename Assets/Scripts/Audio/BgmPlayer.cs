using UnityEngine;

namespace KnightTower.Audio
{
    /// <summary>
    /// 배경음 재생기. SoundPlayer처럼 씬에 놓을 필요 없이 처음 재생할 때 스스로 만들어지고, 씬이 바뀌어도 이어진다.
    /// - BGM도 SoundCue로 만든다(그룹 Bgm). 클립이 여러 개면 재생할 때마다 무작위
    /// - 곡을 바꾸면 크로스페이드. 같은 곡을 다시 부르면 이어서 재생
    /// - 일시정지(카드 선택·설정창) 중에도 멈추지 않고 작게 깔린다(duckWhilePaused)
    /// - 믹서에 BgmVolume 파라미터가 없으면 설정창 배경음 볼륨을 여기서 곱한다
    /// </summary>
    public static class BgmPlayer
    {
        /// <summary>일시정지 중 볼륨 배율</summary>
        public static float DuckWhilePaused { get; set; } = 0.45f;

        static Runner runner;

        public static SoundCue Current => runner != null ? runner.Current : null;

        public static void Play(SoundCue cue, float fade = 1f)
        {
            if (cue == null || !cue.HasClip) return;
            Ensure().Play(cue, Mathf.Max(0f, fade));
        }

        public static void Stop(float fade = 1f)
        {
            if (runner != null) runner.Stop(Mathf.Max(0f, fade));
        }

        static Runner Ensure()
        {
            if (runner != null) return runner;
            var go = new GameObject("[BgmPlayer]");
            Object.DontDestroyOnLoad(go);
            runner = go.AddComponent<Runner>();
            return runner;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            runner = null;
            DuckWhilePaused = 0.45f;
        }

        /// <summary>AudioSource 두 개를 번갈아 쓰며 페이드한다. 시간은 unscaled(일시정지 무관).</summary>
        class Runner : MonoBehaviour
        {
            class Deck
            {
                public AudioSource Source;
                public SoundCue Cue;
                public float Level;      // 0~1 페이드 진행
                public float Target;
                public float Speed;      // 초당 Level 변화량
            }

            Deck a, b, active;
            float duck = 1f;

            public SoundCue Current => active != null && active.Target > 0f ? active.Cue : null;

            void Awake()
            {
                a = MakeDeck("A");
                b = MakeDeck("B");
            }

            Deck MakeDeck(string name)
            {
                var child = new GameObject("Bgm" + name);
                child.transform.SetParent(transform, false);
                var src = child.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = true;
                src.spatialBlend = 0f;
                src.ignoreListenerPause = true; // AudioListener.pause(일시정지)에도 계속 재생
                return new Deck { Source = src };
            }

            public void Play(SoundCue cue, float fade)
            {
                if (active != null && active.Cue == cue && active.Source.isPlaying)
                {
                    FadeTo(active, 1f, fade); // 같은 곡: 끊지 않고 볼륨만 되돌린다
                    return;
                }

                Deck next = active == a ? b : a;
                if (active != null) FadeTo(active, 0f, fade);

                var settings = SoundSettings.Instance;
                next.Cue = cue;
                next.Source.clip = cue.PickClip();
                next.Source.outputAudioMixerGroup = settings != null ? settings.GroupOf(cue.group) : null;
                next.Source.pitch = 1f;
                next.Level = fade > 0f ? 0f : 1f;
                next.Source.volume = 0f;
                next.Source.Play();
                FadeTo(next, 1f, fade);
                active = next;
            }

            public void Stop(float fade)
            {
                FadeTo(a, 0f, fade);
                FadeTo(b, 0f, fade);
            }

            static void FadeTo(Deck d, float target, float fade)
            {
                d.Target = target;
                d.Speed = fade > 0f ? 1f / fade : float.PositiveInfinity;
            }

            void Update()
            {
                float dt = Time.unscaledDeltaTime;
                float duckTarget = AudioListener.pause ? DuckWhilePaused : 1f;
                duck = Mathf.MoveTowards(duck, duckTarget, dt * 3f);

                // 믹서 파라미터가 있으면 믹서가 볼륨을 맡고, 없으면 설정값을 직접 곱한다
                float setting = GameSettings.BgmVolume;
                float scale = SoundVolume.TrySet(SoundGroup.Bgm, setting, false) ? 1f : setting;

                Tick(a, dt, scale);
                Tick(b, dt, scale);
            }

            void Tick(Deck d, float dt, float scale)
            {
                if (d.Cue == null) return;
                d.Level = float.IsPositiveInfinity(d.Speed) ? d.Target : Mathf.MoveTowards(d.Level, d.Target, d.Speed * dt);
                d.Source.volume = d.Cue.volume * d.Level * duck * scale;

                if (d.Level <= 0f && d.Target <= 0f && d.Source.isPlaying)
                {
                    d.Source.Stop();
                    d.Cue = null;
                }
            }
        }
    }
}

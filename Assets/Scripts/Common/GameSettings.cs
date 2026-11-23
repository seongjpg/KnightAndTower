using System;
using KnightTower.Audio;
using UnityEngine;

namespace KnightTower
{
    /// <summary>몬스터 공격 예고 표시. 기본 = 몬스터 데이터에 정한 강도. 보스 예고는 설정과 관계없이 항상 보인다.</summary>
    public enum MobTelegraphOption { Default, Strong, Faint, Off }

    /// <summary>머리 위 체력바. 기본 = 기사·타워는 항상, 몬스터는 피해 입었을 때만.</summary>
    public enum HealthBarOption { Default, Always, Damaged, Off }

    /// <summary>
    /// 플레이어 설정(사운드, 전투 표시). PlayerPrefs에 저장돼 다음 실행에도 유지된다.
    /// 값을 바꾸면 Changed 이벤트가 나가고, 표시 쪽(체력바·어그로·예고)이 즉시 반영한다.
    /// 디스크 쓰기는 Flush()에서만 한다(슬라이더를 끄는 동안 매 프레임 저장하지 않도록).
    /// </summary>
    public static class GameSettings
    {
        const string Prefix = "kt.settings.";

        static bool loaded;
        static float masterVolume = 1f, sfxVolume = 1f, bgmVolume = 0.8f;
        static bool muted;
        static MobTelegraphOption mobTelegraph = MobTelegraphOption.Default;
        static HealthBarOption healthBars = HealthBarOption.Default;
        static bool showAggro = true;

        public static event Action Changed;

        // ───────────── 사운드 ─────────────

        public static float MasterVolume { get { Load(); return masterVolume; } set { Load(); masterVolume = Mathf.Clamp01(value); OnAudioChanged(); } }
        public static float SfxVolume { get { Load(); return sfxVolume; } set { Load(); sfxVolume = Mathf.Clamp01(value); OnAudioChanged(); } }
        public static float BgmVolume { get { Load(); return bgmVolume; } set { Load(); bgmVolume = Mathf.Clamp01(value); OnAudioChanged(); } }
        public static bool Muted { get { Load(); return muted; } set { Load(); muted = value; OnAudioChanged(); } }

        // ───────────── 전투 표시 ─────────────

        public static MobTelegraphOption MobTelegraph { get { Load(); return mobTelegraph; } set { Load(); mobTelegraph = value; OnChanged(); } }
        public static HealthBarOption HealthBars { get { Load(); return healthBars; } set { Load(); healthBars = value; OnChanged(); } }
        public static bool ShowAggro { get { Load(); return showAggro; } set { Load(); showAggro = value; OnChanged(); } }

        /// <summary>몬스터(보스 제외) 공격 예고 강도. 데이터 값에 설정을 덮어쓴다.</summary>
        public static TelegraphStyle ResolveMobTelegraph(TelegraphStyle dataStyle)
        {
            switch (MobTelegraph)
            {
                case MobTelegraphOption.Strong: return TelegraphStyle.Strong;
                case MobTelegraphOption.Faint: return TelegraphStyle.Faint;
                case MobTelegraphOption.Off: return TelegraphStyle.None;
                default: return dataStyle;
            }
        }

        /// <summary>머리 위 체력바를 보일지. defaultAlways = 이 바가 기본적으로 항상 보이는 바인지(기사·타워).</summary>
        public static bool HealthBarVisible(bool defaultAlways, bool damaged)
        {
            switch (HealthBars)
            {
                case HealthBarOption.Always: return true;
                case HealthBarOption.Damaged: return damaged;
                case HealthBarOption.Off: return false;
                default: return defaultAlways || damaged;
            }
        }

        // ───────────── 저장·적용 ─────────────

        /// <summary>디스크에 저장(설정창을 닫을 때).</summary>
        public static void Flush()
        {
            Load();
            PlayerPrefs.SetFloat(Prefix + "master", masterVolume);
            PlayerPrefs.SetFloat(Prefix + "sfx", sfxVolume);
            PlayerPrefs.SetFloat(Prefix + "bgm", bgmVolume);
            PlayerPrefs.SetInt(Prefix + "muted", muted ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "mobTelegraph", (int)mobTelegraph);
            PlayerPrefs.SetInt(Prefix + "healthBars", (int)healthBars);
            PlayerPrefs.SetInt(Prefix + "showAggro", showAggro ? 1 : 0);
            PlayerPrefs.Save();
        }

        /// <summary>모두 기본값으로.</summary>
        public static void ResetToDefaults()
        {
            Load();
            masterVolume = 1f; sfxVolume = 1f; bgmVolume = 0.8f; muted = false;
            mobTelegraph = MobTelegraphOption.Default; healthBars = HealthBarOption.Default; showAggro = true;
            OnAudioChanged();
        }

        /// <summary>
        /// 볼륨을 오디오 믹서에 적용. 믹서에 Exposed Parameter가 없으면 대신
        /// 전체 = AudioListener.volume, 효과음 = SoundPlayer.VolumeScale로 처리해서 슬라이더가 항상 동작한다.
        /// </summary>
        public static void ApplyAudio()
        {
            Load();
            bool masterOk = SoundVolume.TrySetMaster(masterVolume);
            bool sfxOk = SoundVolume.TrySetSfx(sfxVolume);
            SoundVolume.TrySet(SoundGroup.Bgm, bgmVolume, warn: false);
            AudioListener.volume = muted ? 0f : (masterOk ? 1f : masterVolume);
            SoundPlayer.VolumeScale = sfxOk ? 1f : sfxVolume;
        }

        static void OnAudioChanged()
        {
            ApplyAudio();
            OnChanged();
        }

        static void OnChanged() => Changed?.Invoke();

        static void Load()
        {
            if (loaded) return;
            loaded = true;
            masterVolume = PlayerPrefs.GetFloat(Prefix + "master", 1f);
            sfxVolume = PlayerPrefs.GetFloat(Prefix + "sfx", 1f);
            bgmVolume = PlayerPrefs.GetFloat(Prefix + "bgm", 0.8f);
            muted = PlayerPrefs.GetInt(Prefix + "muted", 0) == 1;
            mobTelegraph = (MobTelegraphOption)Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "mobTelegraph", 0), 0, 3);
            healthBars = (HealthBarOption)Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "healthBars", 0), 0, 3);
            showAggro = PlayerPrefs.GetInt(Prefix + "showAggro", 1) == 1;
        }

        /// <summary>
        /// 게임 시작 시 저장된 볼륨을 믹서에 적용. 믹서 값은 Awake 시점에 바꾸면 무시될 수 있어서
        /// 첫 프레임(Start)에 적용하는 작은 오브젝트를 만든다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var go = new GameObject("[GameSettings]") { hideFlags = HideFlags.HideInHierarchy };
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<GameSettingsApplier>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { loaded = false; Changed = null; }
    }
}

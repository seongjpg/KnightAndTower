using UnityEngine;
using UnityEngine.Audio;

namespace KnightTower.Audio
{
    /// <summary>
    /// 사운드 공용 설정. Resources/SoundSettings.asset에서 자동으로 읽는다(에디터 6번 메뉴가 만든다).
    /// 믹서 그룹과 볼륨 파라미터 이름을 여기 한 곳에서만 관리한다.
    /// </summary>
    [CreateAssetMenu(menuName = "Knight and Tower/Sound Settings", fileName = "SoundSettings")]
    public class SoundSettings : ScriptableObject
    {
        public AudioMixer mixer;

        [Header("믹서 그룹 (그룹이 비어 있으면 Sfx로, Sfx도 비어 있으면 믹서 없이 출력)")]
        [Tooltip("효과음 공통 부모 그룹. 전용 그룹이 없는 소리(예: 타워)는 여기로")] public AudioMixerGroup sfxGroup;
        public AudioMixerGroup monsterGroup;
        public AudioMixerGroup bossGroup;
        public AudioMixerGroup knightGroup;
        public AudioMixerGroup towerGroup;
        [Tooltip("설정·UI 소리 (믹서의 Setting 그룹)")] public AudioMixerGroup uiGroup;
        public AudioMixerGroup bgmGroup;

        [Header("볼륨 조절용 Exposed Parameter 이름")]
        public string masterVolumeParam = "MasterVolume";
        public string sfxVolumeParam = "SfxVolume";
        public string monsterVolumeParam = "MonsterVolume";
        public string bossVolumeParam = "BossVolume";
        public string knightVolumeParam = "KnightVolume";
        public string towerVolumeParam = "TowerVolume";
        public string uiVolumeParam = "SettingVolume";
        public string bgmVolumeParam = "BgmVolume";

        [Header("재생")]
        [Tooltip("동시에 낼 수 있는 효과음 수")] [Range(8, 64)] public int voiceCount = 24;
        [Tooltip("좌우 분리 정도(0이면 전부 가운데)")] [Range(0f, 1f)] public float panAmount = 0.5f;

        public AudioMixerGroup GroupOf(SoundGroup g)
        {
            AudioMixerGroup group;
            switch (g)
            {
                case SoundGroup.Monster: group = monsterGroup; break;
                case SoundGroup.Boss: group = bossGroup; break;
                case SoundGroup.Knight: group = knightGroup; break;
                case SoundGroup.Tower: group = towerGroup; break;
                case SoundGroup.UI: return uiGroup;
                default: return bgmGroup;
            }
            return group != null ? group : sfxGroup; // 전용 그룹이 없으면 Sfx
        }

        public string ParamOf(SoundGroup g)
        {
            switch (g)
            {
                case SoundGroup.Monster: return monsterVolumeParam;
                case SoundGroup.Boss: return bossVolumeParam;
                case SoundGroup.Knight: return knightVolumeParam;
                case SoundGroup.Tower: return towerVolumeParam;
                case SoundGroup.UI: return uiVolumeParam;
                default: return bgmVolumeParam;
            }
        }

        static SoundSettings instance;
        static bool loaded;

        /// <summary>없으면 null(기본값으로 재생).</summary>
        public static SoundSettings Instance
        {
            get
            {
                if (!loaded)
                {
                    instance = Resources.Load<SoundSettings>("SoundSettings");
                    loaded = true;
                }
                return instance;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { instance = null; loaded = false; }
    }
}

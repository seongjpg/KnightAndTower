using UnityEngine;

namespace KnightTower.Audio
{
    /// <summary>
    /// 오디오 믹서에서 따로 조절할 그룹. SoundSettings가 그룹별 AudioMixerGroup을 연결한다.
    /// 에셋에 숫자로 저장되므로 새 값은 항상 맨 뒤에 추가한다.
    /// </summary>
    public enum SoundGroup { Monster, Knight, Tower, UI, Bgm, Boss }

    /// <summary>
    /// 효과음 하나. 소리를 쓰는 쪽(EnemyData, 보스 패턴, PlayerAudio, TowerSoundSet)은 이 에셋만 참조한다.
    /// - 클립이 여러 개면 무작위로 골라 반복감을 줄인다
    /// - 같은 소리가 한꺼번에 몰리면(고블린 20마리) minInterval·maxVoices로 걸러낸다
    /// </summary>
    [CreateAssetMenu(menuName = "Knight and Tower/Sound Cue", fileName = "Sfx_")]
    public class SoundCue : ScriptableObject
    {
        public AudioClip[] clips;
        [Tooltip("믹서 그룹(몬스터/기사/타워…)")] public SoundGroup group = SoundGroup.Monster;

        [Header("볼륨·피치")]
        [Range(0f, 1f)] public float volume = 0.8f;
        [Tooltip("재생마다 볼륨을 이만큼 무작위로 낮춤")] [Range(0f, 0.5f)] public float volumeVariance = 0.1f;
        [Range(0.5f, 2f)] public float pitchMin = 0.95f;
        [Range(0.5f, 2f)] public float pitchMax = 1.05f;

        [Header("연타 제한")]
        [Tooltip("같은 Cue를 다시 재생하기까지 최소 간격(초)")] public float minInterval = 0.04f;
        [Tooltip("같은 Cue의 최대 동시 재생 수")] [Range(1, 16)] public int maxVoices = 4;

        [Header("위치")]
        [Tooltip("화면 좌우 위치에 따라 소리를 좌우로 나눔")] public bool panByPosition = true;

        public bool HasClip => clips != null && clips.Length > 0;

        public AudioClip PickClip()
        {
            if (!HasClip) return null;
            return clips.Length == 1 ? clips[0] : clips[Random.Range(0, clips.Length)];
        }

        /// <summary>편의용: cue.Play(위치). null이어도 안전하게 호출할 수 있도록 확장 메서드도 있다.</summary>
        public void Play(Vector2 position) => SoundPlayer.Play(this, position);
    }

    public static class SoundCueExtensions
    {
        /// <summary>Cue가 비어 있어도 에러 없이 무시. 호출하는 쪽에서 null 체크가 필요 없다.</summary>
        public static void PlayAt(this SoundCue cue, Vector2 position)
        {
            if (cue != null) SoundPlayer.Play(cue, position);
        }
    }
}

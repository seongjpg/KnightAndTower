using UnityEngine;

namespace KnightTower.Audio
{
    /// <summary>
    /// 씬에 들어오면 이 배경음을 튼다(타이틀 등 GameManager가 없는 씬용).
    /// 인게임 씬은 GameAudio가 전투곡·보스곡을 직접 고른다.
    /// </summary>
    public class SceneBgm : MonoBehaviour
    {
        [SerializeField] SoundCue bgm;
        [SerializeField] float fade = 1f;

        void Start() => BgmPlayer.Play(bgm, fade);
    }
}

using KnightTower.Audio;
using UnityEngine;

namespace KnightTower.Players
{
    /// <summary>
    /// 기사 사운드. PlayerController의 이벤트만 구독하므로 기사 로직과 분리돼 있다.
    /// 이 컴포넌트를 빼면 소리만 안 나고 나머지는 그대로 동작한다.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerAudio : MonoBehaviour
    {
        [SerializeField] SoundCue basicAttack;
        [SerializeField] SoundCue shieldRaise;
        [SerializeField] SoundCue slam;
        [SerializeField] SoundCue enhancedSlam;
        [SerializeField] SoundCue lance;
        [SerializeField] SoundCue enhancedLance;

        PlayerController player;
        bool subscribed;

        void Awake() => player = GetComponent<PlayerController>();

        // 스킬 객체는 PlayerController.Awake에서 만들어지므로 Start에서 구독
        void Start() => Subscribe();

        void OnEnable()
        {
            if (player != null && player.Shield != null) Subscribe();
        }

        void OnDisable() => Unsubscribe();

        void Subscribe()
        {
            if (subscribed || player == null || player.Shield == null) return;
            player.BasicAttacked += OnBasicAttack;
            player.Slammed += OnSlam;
            player.Lanced += OnLance;
            player.Shield.Raised += OnShieldRaised;
            subscribed = true;
        }

        void Unsubscribe()
        {
            if (!subscribed || player == null) return;
            player.BasicAttacked -= OnBasicAttack;
            player.Slammed -= OnSlam;
            player.Lanced -= OnLance;
            if (player.Shield != null) player.Shield.Raised -= OnShieldRaised;
            subscribed = false;
        }

        Vector2 Pos => player.Position;

        void OnBasicAttack() => basicAttack.PlayAt(Pos);
        void OnShieldRaised() => shieldRaise.PlayAt(Pos);
        void OnSlam(bool enhanced) => (enhanced && enhancedSlam != null ? enhancedSlam : slam).PlayAt(Pos);
        void OnLance(bool enhanced) => (enhanced && enhancedLance != null ? enhancedLance : lance).PlayAt(Pos);
    }
}

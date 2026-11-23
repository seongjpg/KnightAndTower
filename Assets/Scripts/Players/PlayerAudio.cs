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

        [Header("걸음 소리")]
        [SerializeField] SoundCue footstep;
        [Tooltip("이만큼 이동할 때마다 걸음 소리 한 번(월드 단위)")]
        [SerializeField] float stepDistance = 0.9f;
        [Tooltip("이보다 느리게 움직이면 걷는 것으로 치지 않음(밀려나는 정도의 미끄러짐 무시)")]
        [SerializeField] float minStepSpeed = 0.5f;

        Vector2 lastPos;
        float stepAccum;

        PlayerController player;
        bool subscribed;

        void Awake() => player = GetComponent<PlayerController>();

        // 스킬 객체는 PlayerController.Awake에서 만들어지므로 Start에서 구독
        void Start()
        {
            Subscribe();
            lastPos = Pos;
            stepAccum = stepDistance * 0.5f; // 걷기 시작하면 첫 걸음이 빨리 나도록
        }

        // 실제로 이동한 거리로 걸음 소리를 낸다. 입력이 없거나(넉백) 멈춰 있으면 소리 없음.
        // 기사 위치(Rigidbody)는 물리 스텝에서만 바뀌므로 Update가 아니라 FixedUpdate에서 잰다.
        // (Update에서 재면 물리 스텝이 없는 프레임마다 '멈춤'으로 보여 걸음이 계속 초기화된다)
        void FixedUpdate()
        {
            if (player == null) return;
            Vector2 pos = Pos;
            Vector2 delta = pos - lastPos;
            lastPos = pos;

            float dt = Time.fixedDeltaTime;
            bool walking = footstep != null && dt > 0f && player.IsAlive
                           && player.Model != null && player.Model.MoveInput.sqrMagnitude > 0.01f
                           && delta.magnitude / dt >= minStepSpeed;
            if (!walking)
            {
                stepAccum = stepDistance * 0.5f;
                return;
            }

            // 순간이동 등으로 크게 움직여도 한 프레임에 한 걸음까지만
            stepAccum += Mathf.Min(delta.magnitude, stepDistance);
            if (stepAccum < stepDistance) return;
            stepAccum = 0f;
            footstep.PlayAt(pos);
        }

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

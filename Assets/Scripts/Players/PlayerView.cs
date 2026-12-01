using KnightTower.Data;
using UnityEngine;
using UnityEngine.Serialization;

namespace KnightTower.Players
{
    // 플레이어의 표시 담당. 외형(데이터의 그림) 적용, 좌우 반전, 코드 움직임(SpriteMotion), 피격 점멸, 사망, 스킬 범위 임시 표시를 처리하고 무기 모션을 같은 타이밍에 재생한다
    public class PlayerView : MonoBehaviour
    {
        [Header("몸")]
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Color _hitColor = Color.red;
        [SerializeField] private Color _deadColor = Color.gray;
        [SerializeField] private float _hitFlashDuration = 0.15f;
        [SerializeField] private SpriteMotion _motion;

        [Header("무기")]
        [SerializeField] private PlayerWeaponView _weapon;

        [Header("스킬 임시 표시")]
        [SerializeField] private SpriteRenderer _shieldVisual;
        [FormerlySerializedAs("_passiveVisual")]
        [SerializeField] private SpriteRenderer _chargeVisual;
        [SerializeField] private SpriteRenderer _attackArea;
        [SerializeField] private SpriteRenderer _slamArea;
        [SerializeField] private SpriteRenderer _slamStunArea;
        [SerializeField] private SpriteRenderer _lanceArea;
        [SerializeField] private Color _enhancedColor = new Color(1f, 0.95f, 0.7f, 0.55f);
        [SerializeField] private float _attackShowDuration = 0.1f;
        [SerializeField] private float _skillShowDuration = 0.25f;
        [SerializeField] private float _attackAreaWidth = 0.3f;

        private Color _baseColor;
        private Color _slamColor;
        private Color _lanceColor;
        private float _hitTimer;
        private float _attackTimer;
        private float _slamTimer;
        private float _lanceTimer;
        private bool _isDead;

        private void Awake()
        {
            _baseColor = _renderer.color;
            _slamColor = _slamArea.color;
            _lanceColor = _lanceArea.color;
            HideAllEffects();
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            TickHide(ref _attackTimer, deltaTime, _attackArea);
            if (TickHide(ref _slamTimer, deltaTime, _slamArea))
            {
                _slamStunArea.gameObject.SetActive(false);
            }

            TickHide(ref _lanceTimer, deltaTime, _lanceArea);

            if (_isDead || _hitTimer <= 0f)
            {
                return;
            }

            _hitTimer -= deltaTime;

            if (_hitTimer <= 0f)
            {
                _renderer.color = _baseColor;
            }
        }

        // 몸은 좌우 반전만, 랜스는 조준 방향으로 360도 회전한다. 스프라이트는 오른쪽을 보는 것을 기준으로 만든다
        public void SetAim(Vector2 direction)
        {
            if (_isDead)
            {
                return;
            }

            if (!Mathf.Approximately(direction.x, 0f))
            {
                _renderer.flipX = direction.x < 0f;
            }

            _weapon.SetAim(direction);
        }

        // 데이터에 그림이 있으면 지정 크기로 입히고, 없으면 임시 도형을 그대로 둔다. 무기 그림도 함께 넘긴다
        public void ApplySkin(PlayerData data)
        {
            if (SpriteFit.ApplyHeight(_renderer, data.BodySprite, data.BodyHeight))
            {
                _baseColor = _renderer.color;
            }

            if (_motion != null)
            {
                _motion.Rebase();
            }

            _weapon.ApplySkin(data.LanceSprite, data.LanceLength, data.ShieldSprite, data.ShieldHeight);
        }

        // 0이면 서 있음, 1이면 이동 중. 통통 튀기·기울기 정도를 정한다
        public void SetMoving(float amount)
        {
            if (_motion != null && !_isDead)
            {
                _motion.SetMoving(amount);
            }
        }

        public void PlayHit()
        {
            if (_isDead)
            {
                return;
            }

            _hitTimer = _hitFlashDuration;
            _renderer.color = _hitColor;
            PlayMotionHit();
        }

        public void PlayDeath()
        {
            _isDead = true;
            _renderer.color = _deadColor;
            HideAllEffects();
            _weapon.Stop();

            if (_motion != null)
            {
                _motion.Stop();
            }
        }

        public void SetShield(bool isActive)
        {
            _shieldVisual.gameObject.SetActive(isActive);
            _weapon.SetShield(isActive);
        }

        public void SetCharge(bool isActive, float pushRadius)
        {
            if (isActive)
            {
                SetCircle(_chargeVisual, transform.position, pushRadius);
            }

            _chargeVisual.gameObject.SetActive(isActive);
        }

        public void ShowAttack(Vector2 origin, Vector2 direction, float range)
        {
            SetRect(_attackArea, origin, direction, range, _attackAreaWidth);
            _attackArea.gameObject.SetActive(true);
            _attackTimer = _attackShowDuration;
            _weapon.PlayThrust(direction, range, _attackShowDuration);
            PlayMotionAction();
        }

        public void ShowSlam(Vector2 center, float radius, float stunRadius, bool isEnhanced)
        {
            SetCircle(_slamArea, center, radius);
            SetCircle(_slamStunArea, center, stunRadius);
            _slamArea.color = isEnhanced ? _enhancedColor : _slamColor;
            _slamArea.gameObject.SetActive(true);
            _slamStunArea.gameObject.SetActive(!isEnhanced);
            _slamTimer = _skillShowDuration;
            _weapon.PlaySlam(_skillShowDuration);
            PlayMotionAction();
        }

        public void ShowLance(Vector2 origin, Vector2 direction, float length, float width, bool isEnhanced)
        {
            SetRect(_lanceArea, origin, direction, length, width);
            _lanceArea.color = isEnhanced ? _enhancedColor : _lanceColor;
            _lanceArea.gameObject.SetActive(true);
            _lanceTimer = _skillShowDuration;
            _weapon.PlayThrust(direction, length, _skillShowDuration);
            PlayMotionAction();
        }

        private void HideAllEffects()
        {
            _shieldVisual.gameObject.SetActive(false);
            _chargeVisual.gameObject.SetActive(false);
            _attackArea.gameObject.SetActive(false);
            _slamArea.gameObject.SetActive(false);
            _slamStunArea.gameObject.SetActive(false);
            _lanceArea.gameObject.SetActive(false);
            _attackTimer = 0f;
            _slamTimer = 0f;
            _lanceTimer = 0f;
        }

        // 1유닛 크기 원 스프라이트를 반경에 맞춰 늘린다
        private void PlayMotionHit()
        {
            if (_motion != null)
            {
                _motion.PlayHit();
            }
        }

        private void PlayMotionAction()
        {
            if (_motion != null)
            {
                _motion.PlayAction();
            }
        }

        private static void SetCircle(SpriteRenderer target, Vector2 center, float radius)
        {
            Transform targetTransform = target.transform;
            targetTransform.SetPositionAndRotation(center, Quaternion.identity);
            targetTransform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
        }

        // 1유닛 크기 사각 스프라이트를 시작점에서 방향으로 길이·폭만큼 늘린다
        private static void SetRect(SpriteRenderer target, Vector2 origin, Vector2 direction, float length, float width)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            Transform targetTransform = target.transform;
            targetTransform.SetPositionAndRotation(origin + direction * (length * 0.5f), Quaternion.Euler(0f, 0f, angle));
            targetTransform.localScale = new Vector3(length, width, 1f);
        }

        // 표시 시간이 끝나는 프레임에 숨기고 true를 돌려준다
        private static bool TickHide(ref float timer, float deltaTime, SpriteRenderer target)
        {
            if (timer <= 0f)
            {
                return false;
            }

            timer -= deltaTime;

            if (timer > 0f)
            {
                return false;
            }

            target.gameObject.SetActive(false);
            return true;
        }
    }
}
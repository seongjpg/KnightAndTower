using UnityEngine;

namespace KnightTower.Towers
{
    // 타워의 표시 담당. 외형(데이터의 그림) 적용, 피격 점멸·찌그러짐(SpriteMotion), 파괴, 특수능력 조준·발동 임시 표시를 처리한다
    public class TowerView : MonoBehaviour
    {
        [Header("몸")]
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Color _hitColor = new Color(1f, 0.6f, 0.6f);
        [SerializeField] private Color _destroyedColor = new Color(0.3f, 0.3f, 0.3f);
        [SerializeField] private float _hitFlashDuration = 0.1f;
        [SerializeField] private SpriteMotion _motion;

        [Header("특수능력 임시 표시")]
        [SerializeField] private SpriteRenderer _aimCircle;
        [SerializeField] private SpriteRenderer _aimLine;
        [SerializeField] private SpriteRenderer _impactArea;
        [SerializeField] private SpriteRenderer _shotLine;
        [SerializeField] private SpriteRenderer _beam;
        [SerializeField] private float _impactShowDuration = 0.25f;
        [SerializeField] private float _shotShowDuration = 0.15f;
        [SerializeField] private float _shotLineWidth = 0.2f;

        private Color _baseColor;
        private float _hitTimer;
        private float _impactTimer;
        private float _shotTimer;
        private bool _isDestroyed;

        private void Awake()
        {
            _baseColor = _renderer.color;
            HideAim();
            HideBeam();
            _impactArea.gameObject.SetActive(false);
            _shotLine.gameObject.SetActive(false);
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            TickHide(ref _impactTimer, deltaTime, _impactArea);
            TickHide(ref _shotTimer, deltaTime, _shotLine);

            if (_isDestroyed || _hitTimer <= 0f)
            {
                return;
            }

            _hitTimer -= deltaTime;

            if (_hitTimer <= 0f)
            {
                _renderer.color = _baseColor;
            }
        }

        // 데이터에 그림이 있으면 지정 너비로 입히고, 없으면 임시 도형을 그대로 둔다
        public void ApplySkin(Sprite bodySprite, float bodyWidth)
        {
            if (SpriteFit.ApplyWidth(_renderer, bodySprite, bodyWidth))
            {
                _baseColor = _renderer.color;
            }

            if (_motion != null)
            {
                _motion.Rebase();
            }
        }

        public void PlayHit()
        {
            if (_isDestroyed)
            {
                return;
            }

            _hitTimer = _hitFlashDuration;
            _renderer.color = _hitColor;

            if (_motion != null)
            {
                _motion.PlayHit();
            }
        }

        public void PlayDestroyed()
        {
            _isDestroyed = true;
            _renderer.color = _destroyedColor;

            if (_motion != null)
            {
                _motion.Stop();
            }

            HideAim();
            HideBeam();
        }

        public void ShowAimCircle(Vector2 center, float radius)
        {
            _aimLine.gameObject.SetActive(false);
            SetCircle(_aimCircle, center, radius);
            _aimCircle.gameObject.SetActive(true);
        }

        public void ShowAimLine(Vector2 origin, Vector2 direction, float length, float width)
        {
            _aimCircle.gameObject.SetActive(false);
            SetRect(_aimLine, origin, direction, length, width);
            _aimLine.gameObject.SetActive(true);
        }

        public void HideAim()
        {
            _aimCircle.gameObject.SetActive(false);
            _aimLine.gameObject.SetActive(false);
        }

        public void ShowImpact(Vector2 center, float radius)
        {
            SetCircle(_impactArea, center, radius);
            _impactArea.gameObject.SetActive(true);
            _impactTimer = _impactShowDuration;
        }

        public void ShowShot(Vector2 from, Vector2 to)
        {
            Vector2 offset = to - from;
            float length = offset.magnitude;

            if (length <= Mathf.Epsilon)
            {
                return;
            }

            SetRect(_shotLine, from, offset / length, length, _shotLineWidth);
            _shotLine.gameObject.SetActive(true);
            _shotTimer = _shotShowDuration;
        }

        public void ShowBeam(Vector2 origin, Vector2 direction, float length, float width)
        {
            SetRect(_beam, origin, direction, length, width);
            _beam.gameObject.SetActive(true);
        }

        public void HideBeam()
        {
            _beam.gameObject.SetActive(false);
        }

        // 1유닛 크기 원 스프라이트를 반경에 맞춰 늘린다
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

        private static void TickHide(ref float timer, float deltaTime, SpriteRenderer target)
        {
            if (timer <= 0f)
            {
                return;
            }

            timer -= deltaTime;

            if (timer <= 0f)
            {
                target.gameObject.SetActive(false);
            }
        }
    }
}
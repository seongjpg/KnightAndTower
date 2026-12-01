using UnityEngine;

namespace KnightTower.Players
{
    // 몸과 분리된 무기 표시. 랜스는 기사 주위 원 위를 조준 방향(360도)으로 공전하며 바깥을 가리키고, 공격 순간 찌르기·내려찍기 모션을 한다. 방패는 들고 있을 때만 보인다
    public class PlayerWeaponView : MonoBehaviour
    {
        [Header("랜스")]
        [SerializeField] private Transform _lance;
        [SerializeField] private SpriteRenderer _lanceRenderer;
        [SerializeField] private float _lanceLength = 1.2f;
        [SerializeField] private Vector2 _lanceOrbitCenter = new Vector2(0f, -0.1f);
        [SerializeField] private float _lanceOrbitRadius = 0.35f;
        [SerializeField] private float _minThrustDistance = 0.3f;

        [Header("내려찍기")]
        [SerializeField] private float _slamRaiseAngle = 75f;
        [SerializeField] private float _slamStrikeAngle = -40f;
        [SerializeField, Range(0f, 1f)] private float _slamRaiseEnd = 0.35f;
        [SerializeField, Range(0f, 1f)] private float _slamStrikeEnd = 0.55f;
        [SerializeField, Range(0f, 1f)] private float _slamHoldEnd = 0.8f;

        [Header("방패")]
        [SerializeField] private SpriteRenderer _shieldRenderer;
        [SerializeField] private Vector2 _shieldHoldOffset = new Vector2(0.4f, 0f);

        private float _facingSign = 1f;
        private float _aimAngle;
        private float _motionTime;
        private float _motionDuration;
        private bool _isSlamming;
        private Vector2 _thrustDirection;
        private float _thrustDistance;
        private bool _isStopped;

        private bool IsMoving => _motionDuration > 0f;

        private void Awake()
        {
            _shieldRenderer.gameObject.SetActive(false);
            ApplyShieldPose();
            ApplyIdlePose();
        }

        private void Update()
        {
            if (_isStopped || !IsMoving)
            {
                return;
            }

            _motionTime += Time.deltaTime;
            float progress = Mathf.Clamp01(_motionTime / _motionDuration);

            if (progress >= 1f)
            {
                _motionDuration = 0f;
                ApplyIdlePose();
                return;
            }

            if (_isSlamming)
            {
                ApplySlamPose(progress);
            }
            else
            {
                ApplyThrustPose(progress);
            }
        }

        // 조준 방향으로 랜스를 공전시킨다. 방패는 좌우 중 조준 쪽을 따른다 (수직 조준이면 이전 쪽 유지)
        public void SetAim(Vector2 direction)
        {
            if (_isStopped || direction.sqrMagnitude <= Mathf.Epsilon)
            {
                return;
            }

            if (!Mathf.Approximately(direction.x, 0f))
            {
                _facingSign = direction.x < 0f ? -1f : 1f;
            }

            _aimAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            ApplyShieldPose();

            if (!IsMoving)
            {
                ApplyIdlePose();
            }
        }

        // 조준 방향으로 찔러 랜스 끝이 사거리에 닿았다가 돌아온다
        public void PlayThrust(Vector2 direction, float reach, float duration)
        {
            if (_isStopped)
            {
                return;
            }

            _thrustDirection = direction.sqrMagnitude > Mathf.Epsilon ? direction.normalized : new Vector2(_facingSign, 0f);
            float holdDistance = Vector2.Dot(GetHoldPosition(_thrustDirection), _thrustDirection);
            _thrustDistance = Mathf.Max(_minThrustDistance, reach - _lanceLength - holdDistance);
            StartMotion(false, duration);
        }

        // 랜스를 들어 올렸다가 바라보는 쪽 아래로 내려찍는다
        public void PlaySlam(float duration)
        {
            if (_isStopped)
            {
                return;
            }

            StartMotion(true, duration);
        }

        // 데이터의 랜스·방패 그림을 입힌다. 랜스 그림은 오른쪽을 가리키고 피벗이 가운데인 것을 기준으로, 손잡이에서 길이의 절반만큼 앞에 둔다
        public void ApplySkin(Sprite lanceSprite, float lanceLength, Sprite shieldSprite, float shieldHeight)
        {
            if (SpriteFit.ApplyWidth(_lanceRenderer, lanceSprite, lanceLength))
            {
                _lanceLength = lanceLength;
                _lanceRenderer.transform.localPosition = new Vector3(lanceLength * 0.5f, 0f, 0f);
            }

            SpriteFit.ApplyHeight(_shieldRenderer, shieldSprite, shieldHeight);
        }

        public void SetShield(bool isRaised)
        {
            _shieldRenderer.gameObject.SetActive(isRaised && !_isStopped);
        }

        // 사망 시 모션을 멈추고 방패를 숨긴다
        public void Stop()
        {
            _motionDuration = 0f;
            ApplyIdlePose();
            _shieldRenderer.gameObject.SetActive(false);
            _isStopped = true;
        }

        private void StartMotion(bool isSlamming, float duration)
        {
            _isSlamming = isSlamming;
            _motionTime = 0f;
            _motionDuration = Mathf.Max(Mathf.Epsilon, duration);
        }

        private void ApplyIdlePose()
        {
            SetLancePose(GetHoldPosition(_aimAngle), _aimAngle);
        }

        // 앞으로 뻗었다가 돌아오는 왕복을 사인 곡선으로 그린다
        private void ApplyThrustPose(float progress)
        {
            float extend = Mathf.Sin(progress * Mathf.PI) * _thrustDistance;
            float angle = Mathf.Atan2(_thrustDirection.y, _thrustDirection.x) * Mathf.Rad2Deg;
            SetLancePose(GetHoldPosition(_thrustDirection) + _thrustDirection * extend, angle);
        }

        // 조준 각도를 기준으로 들어 올리기 → 내려찍기 → 유지 → 원위치 순서로 각도를 바꾼다. 왼쪽을 볼 때는 회전 방향을 뒤집는다
        private void ApplySlamPose(float progress)
        {
            float angle;

            if (progress < _slamRaiseEnd)
            {
                angle = Mathf.Lerp(0f, _slamRaiseAngle, progress / Mathf.Max(Mathf.Epsilon, _slamRaiseEnd));
            }
            else if (progress < _slamStrikeEnd)
            {
                angle = Mathf.Lerp(_slamRaiseAngle, _slamStrikeAngle, Mathf.InverseLerp(_slamRaiseEnd, _slamStrikeEnd, progress));
            }
            else if (progress < _slamHoldEnd)
            {
                angle = _slamStrikeAngle;
            }
            else
            {
                angle = Mathf.Lerp(_slamStrikeAngle, 0f, Mathf.InverseLerp(_slamHoldEnd, 1f, progress));
            }

            SetLancePose(GetHoldPosition(_aimAngle), _aimAngle + (_facingSign > 0f ? angle : -angle));
        }

        private void ApplyShieldPose()
        {
            _shieldRenderer.transform.localPosition = new Vector3(_shieldHoldOffset.x * _facingSign, _shieldHoldOffset.y, 0f);
            _shieldRenderer.flipX = _facingSign < 0f;
        }

        // 손잡이 위치: 공전 중심에서 주어진 방향으로 반지름만큼 떨어진 원 위의 점
        private Vector2 GetHoldPosition(float angle)
        {
            float radian = angle * Mathf.Deg2Rad;
            return GetHoldPosition(new Vector2(Mathf.Cos(radian), Mathf.Sin(radian)));
        }

        private Vector2 GetHoldPosition(Vector2 direction)
        {
            return _lanceOrbitCenter + direction * _lanceOrbitRadius;
        }

        // 랜스 기준점은 손잡이다. 왼쪽을 향할 때는 스프라이트가 뒤집혀 보이지 않게 flipY를 켠다
        private void SetLancePose(Vector2 localPosition, float angle)
        {
            _lance.localPosition = localPosition;
            _lance.localRotation = Quaternion.Euler(0f, 0f, angle);
            _lanceRenderer.flipY = Mathf.Cos(angle * Mathf.Deg2Rad) < 0f;
        }
    }
}
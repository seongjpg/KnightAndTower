using UnityEngine;

namespace KnightTower
{
    // 한 장짜리 그림에 코드로 움직임을 준다. 대기 숨쉬기, 이동 중 통통 튀기·좌우 기울기, 피격 찌그러짐, 행동(공격) 튕김. 대상 Transform의 기준 위치·크기에 더해서 그린다
    public class SpriteMotion : MonoBehaviour
    {
        private const float MoveBlendSpeed = 6f;

        [SerializeField] private Transform _target;

        [Header("대기 (숨쉬기)")]
        [SerializeField] private float _breathAmount = 0.03f;
        [SerializeField] private float _breathFrequency = 0.8f;

        [Header("이동 (통통 튀기·기울기)")]
        [SerializeField] private float _bobHeight = 0.06f;
        [SerializeField] private float _stepFrequency = 3.5f;
        [SerializeField] private float _tiltAngle = 6f;

        [Header("피격 (찌그러짐)")]
        [SerializeField] private float _hitSquash = 0.15f;
        [SerializeField] private float _hitDuration = 0.12f;

        [Header("행동 (공격 순간 튕김)")]
        [SerializeField] private float _actionStretch = 0.12f;
        [SerializeField] private float _actionDuration = 0.15f;

        private Vector3 _basePosition;
        private Vector3 _baseScale = Vector3.one;
        private float _moveTarget;
        private float _moveWeight;
        private float _time;
        private float _hitTimer;
        private float _actionTimer;
        private bool _isStopped;
        private bool _hasBase;

        private void Awake()
        {
            if (!_hasBase)
            {
                Rebase();
            }
        }

        // 그림·크기를 바꾼 뒤 호출해 지금 위치·크기를 기준으로 삼는다
        public void Rebase()
        {
            if (_target == null)
            {
                _target = transform;
            }

            _basePosition = _target.localPosition;
            _baseScale = _target.localScale;
            _hasBase = true;
        }

        // 0이면 서 있음, 1이면 최대 속도로 이동 중
        public void SetMoving(float amount)
        {
            _moveTarget = Mathf.Clamp01(amount);
        }

        public void PlayHit()
        {
            _hitTimer = _hitDuration;
        }

        public void PlayAction()
        {
            _actionTimer = _actionDuration;
        }

        // 사망 등에서 움직임을 멈추고 기준 자세로 돌린다
        public void Stop()
        {
            _isStopped = true;
            ApplyPose(Vector3.zero, 0f, Vector2.one);
        }

        // 풀에서 다시 나올 때 상태를 처음으로 돌린다
        public void ResetMotion()
        {
            _isStopped = false;
            _moveTarget = 0f;
            _moveWeight = 0f;
            _hitTimer = 0f;
            _actionTimer = 0f;
            ApplyPose(Vector3.zero, 0f, Vector2.one);
        }

        private void LateUpdate()
        {
            if (_isStopped || !_hasBase)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            _time += deltaTime;
            _moveWeight = Mathf.MoveTowards(_moveWeight, _moveTarget, MoveBlendSpeed * deltaTime);

            float step = _time * _stepFrequency * Mathf.PI * 2f;
            float bob = Mathf.Abs(Mathf.Sin(step)) * _bobHeight * _moveWeight;
            float tilt = Mathf.Sin(step) * _tiltAngle * _moveWeight;
            float breath = Mathf.Sin(_time * _breathFrequency * Mathf.PI * 2f) * _breathAmount * (1f - _moveWeight);

            Vector2 scale = new Vector2(1f, 1f + breath);
            scale += Pulse(ref _hitTimer, _hitDuration, deltaTime) * new Vector2(_hitSquash, -_hitSquash);
            scale += Pulse(ref _actionTimer, _actionDuration, deltaTime) * new Vector2(-_actionStretch * 0.5f, _actionStretch);
            ApplyPose(new Vector3(0f, bob, 0f), tilt, scale);
        }

        // 남은 시간 동안 0 → 1 → 0으로 한 번 부풀었다 돌아오는 값
        private static float Pulse(ref float timer, float duration, float deltaTime)
        {
            if (timer <= 0f || duration <= 0f)
            {
                return 0f;
            }

            timer -= deltaTime;
            return Mathf.Sin(Mathf.Clamp01(timer / duration) * Mathf.PI);
        }

        private void ApplyPose(Vector3 offset, float tilt, Vector2 scale)
        {
            if (_target == null)
            {
                return;
            }

            _target.localPosition = _basePosition + offset;
            _target.localRotation = Quaternion.Euler(0f, 0f, tilt);
            _target.localScale = new Vector3(_baseScale.x * scale.x, _baseScale.y * scale.y, _baseScale.z);
        }
    }
}
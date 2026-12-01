using UnityEngine;

namespace KnightTower.Towers
{
    // 타워 위 석궁. 대상 방향으로 360도 돌아가고, 화살을 쏘는 순간 Animator에 발사 트리거를 보낸다. 컨트롤러나 트리거가 없으면 코드 반동으로 대신한다
    public class TowerCrossbowView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Animator _animator;
        [SerializeField] private string _fireTrigger = "Fire";
        [SerializeField] private float _turnSpeed = 720f;
        [SerializeField] private float _startAngle = 90f;
        [SerializeField] private bool _flipWhenFacingLeft = true;

        [Header("반동 (발사 트리거가 없을 때)")]
        [SerializeField] private float _recoilDistance = 0.12f;
        [SerializeField] private float _recoilDuration = 0.15f;

        private float _angle;
        private float _targetAngle;
        private float _muzzleDistance;
        private int _fireHash;
        private int _fireTriggerState = -1;
        private float _recoilTimer;
        private bool _isStopped;
        private bool _isInitialized;

        public SpriteRenderer Renderer => _renderer;
        public Vector2 Direction => new Vector2(Mathf.Cos(_angle * Mathf.Deg2Rad), Mathf.Sin(_angle * Mathf.Deg2Rad));
        public Vector2 MuzzlePosition => (Vector2)transform.position + Direction * _muzzleDistance;

        private void Awake()
        {
            Initialize();
        }

        // 석궁이 씬에 없을 때 임시 막대 모양으로 만든다
        public static TowerCrossbowView CreateDefault(Transform parent, Color color, int sortingLayerId)
        {
            GameObject root = new GameObject("Crossbow");
            root.SetActive(false);
            root.transform.SetParent(parent, false);
            SpriteRenderer renderer = new GameObject("Sprite").AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(root.transform, false);
            renderer.sprite = RuntimeSprites.White;
            renderer.color = color;
            renderer.sortingLayerID = sortingLayerId;
            renderer.transform.localScale = new Vector3(0.9f, 0.25f, 1f);
            TowerCrossbowView crossbow = root.AddComponent<TowerCrossbowView>();
            crossbow._renderer = renderer;
            root.SetActive(true);
            return crossbow;
        }

        private void Update()
        {
            if (_isStopped)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            _angle = Mathf.MoveTowardsAngle(_angle, _targetAngle, _turnSpeed * deltaTime);
            ApplyRotation();
            TickRecoil(deltaTime);
        }

        // 그림은 오른쪽을 향하고 피벗이 회전 중심인 것을 기준으로 너비를 맞춘다. 컨트롤러가 있으면 Animator에 넣는다
        public void ApplySkin(Sprite sprite, float length, RuntimeAnimatorController controller, float muzzleDistance)
        {
            Initialize();
            _muzzleDistance = muzzleDistance;
            SpriteFit.ApplyWidth(_renderer, sprite, length);

            if (controller != null)
            {
                if (_animator == null)
                {
                    _animator = _renderer.gameObject.AddComponent<Animator>();
                }

                _animator.runtimeAnimatorController = controller;
            }

            _fireTriggerState = -1;
        }

        public void AimAt(Vector2 point)
        {
            Vector2 offset = point - (Vector2)transform.position;

            if (offset.sqrMagnitude > Mathf.Epsilon)
            {
                _targetAngle = Mathf.Atan2(offset.y, offset.x) * Mathf.Rad2Deg;
            }
        }

        public void PlayFire()
        {
            if (_isStopped)
            {
                return;
            }

            if (HasFireTrigger())
            {
                _animator.SetTrigger(_fireHash);
                return;
            }

            _recoilTimer = _recoilDuration;
        }

        // 타워가 파괴되면 회전과 애니메이션을 멈춘다
        public void Stop()
        {
            _isStopped = true;
            _recoilTimer = 0f;
            _renderer.transform.localPosition = Vector3.zero;

            if (_animator != null)
            {
                _animator.enabled = false;
            }
        }

        // 타워의 Awake가 이 오브젝트의 Awake보다 먼저 돌 수 있으므로 먼저 불린 쪽에서 한 번만 준비한다
        private void Initialize()
        {
            if (_isInitialized)
            {
                return;
            }

            _isInitialized = true;

            if (_animator == null)
            {
                _animator = _renderer.GetComponent<Animator>();
            }

            _fireHash = Animator.StringToHash(_fireTrigger);
            _angle = _startAngle;
            _targetAngle = _startAngle;
            ApplyRotation();
        }

        // 왼쪽을 볼 때 그림이 뒤집혀 보이지 않게 세로로 뒤집는다
        private void ApplyRotation()
        {
            transform.localRotation = Quaternion.Euler(0f, 0f, _angle);

            if (_flipWhenFacingLeft)
            {
                _renderer.flipY = Mathf.Cos(_angle * Mathf.Deg2Rad) < 0f;
            }
        }

        // 뒤로 밀렸다가 돌아오는 왕복
        private void TickRecoil(float deltaTime)
        {
            if (_recoilTimer <= 0f)
            {
                return;
            }

            _recoilTimer = Mathf.Max(0f, _recoilTimer - deltaTime);
            float progress = _recoilDuration > 0f ? 1f - _recoilTimer / _recoilDuration : 1f;
            float back = Mathf.Sin(progress * Mathf.PI) * _recoilDistance;
            _renderer.transform.localPosition = new Vector3(-back, 0f, 0f);
        }

        // Animator가 준비된 뒤(첫 발사 때) 한 번만 확인하고 기억한다
        private bool HasFireTrigger()
        {
            if (_fireTriggerState < 0)
            {
                _fireTriggerState = HasTrigger(_animator, _fireHash) ? 1 : 0;
            }

            return _fireTriggerState == 1;
        }

        private static bool HasTrigger(Animator animator, int hash)
        {
            if (animator == null || animator.runtimeAnimatorController == null)
            {
                return false;
            }

            AnimatorControllerParameter[] parameters = animator.parameters;

            for (int i = 0; i < parameters.Length; i++)
            {
                if (parameters[i].nameHash == hash)
                {
                    return parameters[i].type == AnimatorControllerParameterType.Trigger;
                }
            }

            return false;
        }
    }
}
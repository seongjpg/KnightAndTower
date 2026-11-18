using UnityEngine;

namespace KnightTower.Players
{
    // 플레이어의 표시 담당. 좌우 반전, 피격 점멸, 사망 표시를 처리한다
    public class PlayerView : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Color _hitColor = Color.red;
        [SerializeField] private Color _deadColor = Color.gray;
        [SerializeField] private float _hitFlashDuration = 0.15f;

        private Color _baseColor;
        private float _hitTimer;
        private bool _isDead;

        private void Awake()
        {
            _baseColor = _renderer.color;
        }

        private void Update()
        {
            if (_isDead || _hitTimer <= 0f)
            {
                return;
            }

            _hitTimer -= Time.deltaTime;

            if (_hitTimer <= 0f)
            {
                _renderer.color = _baseColor;
            }
        }

        // 스프라이트는 오른쪽을 보는 것을 기준으로 만든다
        public void SetFacing(float directionX)
        {
            if (_isDead || Mathf.Approximately(directionX, 0f))
            {
                return;
            }

            _renderer.flipX = directionX < 0f;
        }

        public void PlayHit()
        {
            if (_isDead)
            {
                return;
            }

            _hitTimer = _hitFlashDuration;
            _renderer.color = _hitColor;
        }

        public void PlayDeath()
        {
            _isDead = true;
            _renderer.color = _deadColor;
        }
    }
}
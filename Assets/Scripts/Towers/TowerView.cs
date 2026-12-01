using KnightTower.Data;
using UnityEngine;

namespace KnightTower.Towers
{
    // 타워의 표시 담당. 외형(데이터의 그림) 적용, 석궁 조준·발사, 피격 점멸·찌그러짐·먼지, 파괴(땅속으로 꺼짐 + 먼지), 특수능력 조준·발동 임시 표시를 처리한다
    public class TowerView : MonoBehaviour
    {
        [Header("몸")]
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private Color _hitColor = new Color(1f, 0.6f, 0.6f);
        [SerializeField] private Color _destroyedColor = new Color(0.3f, 0.3f, 0.3f);
        [SerializeField] private float _hitFlashDuration = 0.1f;
        [SerializeField] private SpriteMotion _motion;

        [Header("석궁 (TowerData의 개수보다 모자라면 실행 때 임시 막대로 채운다)")]
        [SerializeField] private TowerCrossbowView[] _crossbows = new TowerCrossbowView[0];
        [SerializeField] private Color _crossbowPlaceholderColor = new Color(0.45f, 0.3f, 0.18f);
        [SerializeField] private int _crossbowSortingOffset = 1;

        [Header("먼지")]
        [SerializeField] private Color _dustColor = new Color(0.85f, 0.8f, 0.7f, 0.9f);
        [SerializeField] private int _dustPoolSize = 24;
        [SerializeField] private float _dustLifetime = 0.5f;
        [SerializeField] private float _dustStartScale = 0.6f;
        [SerializeField] private float _dustEndScale = 1.3f;
        [SerializeField] private float _dustRise = 0.3f;
        [SerializeField] private int _hitDustMin = 2;
        [SerializeField] private int _hitDustMax = 3;
        [SerializeField] private float _hitDustInterval = 0.2f;
        [SerializeField] private int _dustSortingOffset = 5;

        [Header("파괴 (땅속으로 꺼짐)")]
        [SerializeField] private float _sinkDuration = 1.5f;
        [SerializeField] private float _sinkShake = 0.06f;
        [SerializeField] private float _sinkShakeFrequency = 30f;
        [SerializeField] private float _sinkDustInterval = 0.08f;
        [SerializeField] private float _sinkDustSpread = 0.2f;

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

        private Sprite _dustSprite;
        private float _dustSize = 0.7f;
        private SpriteRenderer[] _dusts;
        private float[] _dustAges;
        private Vector3[] _dustOrigins;
        private int _nextDust;
        private float _hitDustCooldown;

        private SpriteMask _sinkMask;
        private Vector3 _sinkStartPosition;
        private TowerCrossbowView[] _activeCrossbows = new TowerCrossbowView[0];
        private Vector3[] _crossbowSinkStartPositions = new Vector3[0];
        private Bounds _sinkBounds;
        private float _sinkDepth;
        private float _sinkTimer = -1f;
        private float _sinkDustTimer;

        // 파괴 연출이 끝날 때까지 걸리는 시간 (꺼짐 + 마지막 먼지가 사라질 때까지)
        public float DestroyDuration => _sinkDuration + _dustLifetime;

        private void Awake()
        {
            _baseColor = _renderer.color;
            HideAim();
            HideBeam();
            _impactArea.gameObject.SetActive(false);
            _shotLine.gameObject.SetActive(false);
            CreateDustPool();
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            TickHide(ref _impactTimer, deltaTime, _impactArea);
            TickHide(ref _shotTimer, deltaTime, _shotLine);
            TickDust(deltaTime);
            TickSink(deltaTime);
            _hitDustCooldown -= deltaTime;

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

        // 데이터에 그림이 있으면 지정 너비로 입히고, 없으면 임시 도형을 그대로 둔다. 먼지 그림이 없으면 조준 원 그림(임시)을 쓴다
        public void ApplySkin(Sprite bodySprite, float bodyWidth, Sprite dustSprite, float dustSize)
        {
            _dustSprite = dustSprite != null ? dustSprite : _aimCircle.sprite;
            _dustSize = dustSize;

            if (SpriteFit.ApplyWidth(_renderer, bodySprite, bodyWidth))
            {
                _baseColor = _renderer.color;
            }

            if (_motion != null)
            {
                _motion.Rebase();
            }
        }

        public int CrossbowCount => _activeCrossbows.Length;

        // 데이터의 개수만큼 석궁을 준비해 타워 중심 기준 위치에 두고 그림·애니메이터를 입힌다. 몸보다 한 칸 위에 그린다
        public void ApplyCrossbowSkin(TowerData data)
        {
            PrepareCrossbows(data.CrossbowCount);

            for (int i = 0; i < _activeCrossbows.Length; i++)
            {
                TowerCrossbowView crossbow = _activeCrossbows[i];
                crossbow.transform.localPosition = data.GetCrossbowOffset(i);
                crossbow.ApplySkin(data.CrossbowSprite, data.CrossbowLength, data.CrossbowAnimator, data.CrossbowMuzzleDistance);
                SpriteRenderer crossbowRenderer = crossbow.Renderer;
                crossbowRenderer.sortingLayerID = _renderer.sortingLayerID;
                crossbowRenderer.sortingOrder = _renderer.sortingOrder + _crossbowSortingOffset;
            }
        }

        public void AimCrossbow(int index, Vector2 point)
        {
            if (!_isDestroyed && index < _activeCrossbows.Length)
            {
                _activeCrossbows[index].AimAt(point);
            }
        }

        // 석궁은 동시에 쏘므로 전부 재생한다
        public void PlayCrossbowFire()
        {
            if (_isDestroyed)
            {
                return;
            }

            for (int i = 0; i < _activeCrossbows.Length; i++)
            {
                _activeCrossbows[i].PlayFire();
            }
        }

        public Vector2 GetCrossbowMuzzle(int index)
        {
            return index < _activeCrossbows.Length ? _activeCrossbows[index].MuzzlePosition : (Vector2)transform.position;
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

            if (_hitDustCooldown <= 0f)
            {
                _hitDustCooldown = _hitDustInterval;
                SpawnHitDust();
            }
        }

        public void PlayDestroyed()
        {
            _isDestroyed = true;
            _renderer.color = _destroyedColor;
            for (int i = 0; i < _activeCrossbows.Length; i++)
            {
                _activeCrossbows[i].Stop();
                _activeCrossbows[i].Renderer.color = _destroyedColor;
            }

            if (_motion != null)
            {
                _motion.Stop();
            }

            HideAim();
            HideBeam();
            BeginSink();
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

        // 씬에 둔 석궁을 앞에서부터 쓰고, 모자라면 임시 막대로 채우며, 남는 것은 끈다
        private void PrepareCrossbows(int count)
        {
            _activeCrossbows = new TowerCrossbowView[count];
            _crossbowSinkStartPositions = new Vector3[count];
            int placedCount = _crossbows != null ? _crossbows.Length : 0;

            for (int i = 0; i < count; i++)
            {
                TowerCrossbowView placed = i < placedCount ? _crossbows[i] : null;
                _activeCrossbows[i] = placed != null ? placed : TowerCrossbowView.CreateDefault(transform, _crossbowPlaceholderColor, _renderer.sortingLayerID);
            }

            for (int i = count; i < placedCount; i++)
            {
                if (_crossbows[i] != null)
                {
                    _crossbows[i].gameObject.SetActive(false);
                }
            }
        }

        private void CreateDustPool()
        {
            _dusts = new SpriteRenderer[_dustPoolSize];
            _dustAges = new float[_dustPoolSize];
            _dustOrigins = new Vector3[_dustPoolSize];

            for (int i = 0; i < _dustPoolSize; i++)
            {
                SpriteRenderer dust = new GameObject("Dust").AddComponent<SpriteRenderer>();
                dust.transform.SetParent(transform, false);
                dust.sortingLayerID = _renderer.sortingLayerID;
                dust.gameObject.SetActive(false);
                _dusts[i] = dust;
            }
        }

        // 타워 그림 범위 안 임의 위치에 먼지 몇 개를 띄운다
        private void SpawnHitDust()
        {
            Bounds bounds = _renderer.bounds;
            int count = Random.Range(_hitDustMin, _hitDustMax + 1);

            for (int i = 0; i < count; i++)
            {
                SpawnDust(new Vector3(Random.Range(bounds.min.x, bounds.max.x), Random.Range(bounds.min.y, bounds.max.y), 0f));
            }
        }

        // 풀에서 가장 오래된 칸을 재사용한다
        private void SpawnDust(Vector3 position)
        {
            if (_dusts == null || _dusts.Length == 0 || _dustSprite == null)
            {
                return;
            }

            int index = _nextDust;
            _nextDust = (_nextDust + 1) % _dusts.Length;

            SpriteRenderer dust = _dusts[index];
            dust.sprite = _dustSprite;
            dust.color = _dustColor;
            dust.flipX = Random.value < 0.5f;
            dust.sortingOrder = _renderer.sortingOrder + _dustSortingOffset;
            dust.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
            _dustOrigins[index] = position;
            _dustAges[index] = 0f;
            ApplyDustPose(index, 0f);
            dust.gameObject.SetActive(true);
        }

        private void TickDust(float deltaTime)
        {
            for (int i = 0; i < _dusts.Length; i++)
            {
                if (!_dusts[i].gameObject.activeSelf)
                {
                    continue;
                }

                _dustAges[i] += deltaTime;
                float t = _dustLifetime > 0f ? _dustAges[i] / _dustLifetime : 1f;

                if (t >= 1f)
                {
                    _dusts[i].gameObject.SetActive(false);
                    continue;
                }

                ApplyDustPose(i, t);
            }
        }

        // 시간 비율 t에 따라 커지고 떠오르며 옅어진다
        private void ApplyDustPose(int index, float t)
        {
            SpriteRenderer dust = _dusts[index];
            float ease = 1f - (1f - t) * (1f - t);
            float size = _dustSize * Mathf.Lerp(_dustStartScale, _dustEndScale, ease);
            Vector2 spriteSize = _dustSprite.bounds.size;
            float scale = spriteSize.x > Mathf.Epsilon ? size / spriteSize.x : 1f;
            dust.transform.position = _dustOrigins[index] + new Vector3(0f, _dustRise * ease, 0f);
            dust.transform.localScale = new Vector3(scale, scale, 1f);
            Color color = _dustColor;
            color.a *= 1f - t;
            dust.color = color;
        }

        // 지금 그림(석궁 포함)의 바닥선을 땅으로 보고, 그 위만 보이게 가린 뒤 그림 높이만큼 내려간다
        private void BeginSink()
        {
            Transform body = _renderer.transform;
            _sinkBounds = _renderer.bounds;
            _sinkStartPosition = body.localPosition;

            for (int i = 0; i < _activeCrossbows.Length; i++)
            {
                _sinkBounds.Encapsulate(_activeCrossbows[i].Renderer.bounds);
                _crossbowSinkStartPositions[i] = _activeCrossbows[i].transform.localPosition;
            }

            _sinkDepth = _sinkBounds.size.y;
            _sinkTimer = 0f;
            _sinkDustTimer = 0f;

            _sinkMask = new GameObject("SinkMask").AddComponent<SpriteMask>();
            _sinkMask.sprite = RuntimeSprites.White;
            Transform maskTransform = _sinkMask.transform;
            maskTransform.SetParent(transform, false);
            float margin = _sinkShake * 2f + 0.1f;
            Vector2 spriteSize = RuntimeSprites.White.bounds.size;
            maskTransform.position = new Vector3(_sinkBounds.center.x, _sinkBounds.min.y + _sinkBounds.size.y * 0.5f + margin * 0.5f, 0f);
            maskTransform.localScale = new Vector3((_sinkBounds.size.x + margin * 2f) / spriteSize.x, (_sinkBounds.size.y + margin) / spriteSize.y, 1f);
            _renderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;

            for (int i = 0; i < _activeCrossbows.Length; i++)
            {
                _activeCrossbows[i].Renderer.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
            }
        }

        private void TickSink(float deltaTime)
        {
            if (_sinkTimer < 0f)
            {
                return;
            }

            Transform body = _renderer.transform;

            if (_sinkTimer >= _sinkDuration)
            {
                _renderer.gameObject.SetActive(false);
                for (int i = 0; i < _activeCrossbows.Length; i++)
                {
                    _activeCrossbows[i].gameObject.SetActive(false);
                }

                _sinkTimer = -1f;
                return;
            }

            _sinkTimer += deltaTime;
            float t = _sinkDuration > 0f ? Mathf.Clamp01(_sinkTimer / _sinkDuration) : 1f;
            float shake = Mathf.Sin(_sinkTimer * _sinkShakeFrequency * Mathf.PI * 2f) * _sinkShake * (1f - t);
            Vector3 sinkOffset = new Vector3(shake, -_sinkDepth * t * t, 0f);
            body.localPosition = _sinkStartPosition + sinkOffset;

            for (int i = 0; i < _activeCrossbows.Length; i++)
            {
                _activeCrossbows[i].transform.localPosition = _crossbowSinkStartPositions[i] + sinkOffset;
            }

            _sinkDustTimer -= deltaTime;

            if (_sinkDustTimer <= 0f && t < 1f)
            {
                _sinkDustTimer = _sinkDustInterval;
                float x = Random.Range(_sinkBounds.min.x, _sinkBounds.max.x);
                float y = _sinkBounds.min.y + Random.Range(-_sinkDustSpread * 0.5f, _sinkDustSpread);
                SpawnDust(new Vector3(x, y, 0f));
            }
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
using KnightTower.Audio;
using UnityEngine;

namespace KnightTower.Enemies
{
    /// <summary>적 한 종류의 모든 수치. 새 일반 몹 = 이 에셋 1개 + 프리팹.</summary>
    [CreateAssetMenu(menuName = "Knight and Tower/Enemy Data", fileName = "EnemyData")]
    public class EnemyData : ScriptableObject
    {
        [Header("기본")]
        public string id = "goblin";
        public string displayName = "고블린";
        /// <summary>화면에 보일 이름(다국어). 한국어는 displayName, 다른 언어는 번역표의 enemy.<에셋 이름>.name</summary>
        public string DisplayName => Loc.Data("enemy." + name + ".name", displayName);
        public GameObject prefab;
        public bool isBoss;

        [Header("능력치 (거리 단위 = 타일 = 유닛)")]
        public float maxHp = 60f;
        public float attack = 10f;
        [Tooltip("타일/초")] public float moveSpeed = 2f;
        [Tooltip("몸 반경. 사거리·충돌 판정에 쓰인다")] public float bodyRadius = 0.35f;

        [Header("외형")]
        [Tooltip("비워 두면 프리팹의 임시 도형을 그대로 쓴다. 오른쪽을 보는 그림 기준(왼쪽은 좌우 반전)")] public Sprite bodySprite;
        [Tooltip("그림 높이(타일). 비율 유지")] public float bodyHeight = 0.8f;
        [Tooltip("비워 두면 애니메이션 없이 그림만 표시. 파라미터: Speed(float 0~1), Stunned(bool), Attack·Hit·Dead(trigger). 클립에서 크기(Scale)는 건드리지 않는다")] public RuntimeAnimatorController animatorController;
        [Tooltip("파츠가 나뉜(리깅) 캐릭터 프리팹. 넣으면 bodySprite 대신 이 모델을 몸 자리에 만들어 bodyHeight 높이로 맞추고, 모델의 Animator를 쓴다")] public GameObject modelPrefab;
        [Tooltip("모델 원본이 왼쪽을 보고 있으면 켠다")] public bool modelFacesLeft;
        [Tooltip("모델 위치 보정(타일). 모델 피벗이 발밑이면 y를 음수로 내려 몸 중심에 맞춘다")] public Vector2 modelOffset;

        [Header("공격")]
        public AttackBehaviour attackBehaviour;
        [Tooltip("몸 가장자리 기준 사거리(타일)")] public float attackRange = 1f;
        [Tooltip("공격 간격(초). 예고 시작 시점부터 센다")] public float attackInterval = 1f;

        [Header("공격 예고·모션")]
        [Tooltip("판정 범위 = 예고 표시 범위. 부채꼴/원 반경은 몸 중심 기준")]
        public AttackShape attackShape = AttackShape.Sector(1.35f, 90f);
        [Tooltip("예고 시간(초). 이 동안 범위가 차오르고, 끝나는 순간 판정")] public float attackWindup = 0.4f;
        [Tooltip("타격 후 경직(초)")] public float attackRecover = 0.2f;
        [Tooltip("예고 표시 강도. 잡몹은 Faint 권장")] public TelegraphStyle telegraphStyle = TelegraphStyle.Strong;

        [Header("사운드")]
        [Tooltip("타격(원거리는 발사) 순간 재생")] public SoundCue attackSound;
        [Tooltip("예고 시작 때 재생(선택)")] public SoundCue windupSound;

        [Header("어그로")]
        [Tooltip("어그로 게이지 최대치. 일반 100, 보스 200")] public float aggroMax = 100f;
        [Tooltip("받는 어그로 배율")] public float aggroMultiplier = 1f;

        [Header("CC 면역")]
        public bool immuneStun;
        public bool immuneKnockback;

        [Header("보상")]
        public int exp = 10;
        public int gold = 5;
    }
}
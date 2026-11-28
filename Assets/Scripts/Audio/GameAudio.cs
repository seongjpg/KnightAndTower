using System.Collections.Generic;
using KnightTower.Core;
using KnightTower.Data;
using KnightTower.Enemies;
using KnightTower.Players;
using UnityEngine;

namespace KnightTower.Audio
{
    /// <summary>
    /// 인게임 진행 사운드. GameManager·UpgradeManager·기사 경험치 이벤트만 구독하므로 진행 로직과 분리돼 있다.
    /// 이 컴포넌트를 빼면 BGM·레벨업·카드 소리만 안 나고 나머지는 그대로 동작한다.
    /// - BGM: 시작하면 전투곡, 보스가 나오면 보스곡(보스 처치 = 승리라 되돌리지 않음), 결과 화면에서는 페이드아웃
    /// - 효과음: 레벨업, 카드 제시(웨이브 보상), 카드 선택, 승리·패배
    /// 카드 선택 중에는 게임이 멈추므로(AudioListener.pause) UI 그룹 Cue로 만들어야 들린다(SoundPlayer가 UI 그룹은 일시정지를 무시).
    /// </summary>
    [RequireComponent(typeof(GameManager))]
    public class GameAudio : MonoBehaviour
    {
        [Header("배경음 (그룹 Bgm)")]
        [SerializeField] SoundCue battleBgm;
        [Tooltip("비어 있으면 보스전에도 전투곡 유지")]
        [SerializeField] SoundCue bossBgm;
        [SerializeField] float bgmFade = 1.2f;

        [Header("효과음 (그룹 UI)")]
        [SerializeField] SoundCue levelUp;
        [Tooltip("웨이브 보상 카드가 뜰 때. 레벨업 카드는 레벨업 소리가 대신한다")]
        [SerializeField] SoundCue cardOffer;
        [SerializeField] SoundCue cardChoose;
        [SerializeField] SoundCue victory;
        [SerializeField] SoundCue defeat;

        GameManager game;
        PlayerExperience experience;
        bool subscribed;
        bool started;

        void Awake() => game = GetComponent<GameManager>();

        // 기사 모델(경험치)은 PlayerController.Awake에서 만들어지므로 Start에서 구독
        void Start()
        {
            started = true;
            Subscribe();
            BgmPlayer.Play(battleBgm, bgmFade);
        }

        // 처음 켜질 때는 다른 오브젝트(기사)의 Awake가 아직일 수 있으므로 Start에서만 구독하고, 껐다 켤 때만 여기서 다시 구독한다
        void OnEnable()
        {
            if (started) Subscribe();
        }

        void OnDisable() => Unsubscribe();

        void Subscribe()
        {
            if (subscribed || game == null || game.UpgradeManager == null) return;

            game.GameEnded += OnGameEnded;
            game.UpgradeManager.OffersPresented += OnOffersPresented;
            game.UpgradeManager.OfferResolved += OnOfferResolved;
            EnemyEvents.Spawned += OnEnemySpawned;

            var player = FindPlayer();
            if (player != null && player.Model != null)
            {
                experience = player.Model.Experience;
                experience.LeveledUp += OnLeveledUp;
            }

            subscribed = true;
        }

        void Unsubscribe()
        {
            if (!subscribed) return;

            if (game != null)
            {
                game.GameEnded -= OnGameEnded;
                if (game.UpgradeManager != null)
                {
                    game.UpgradeManager.OffersPresented -= OnOffersPresented;
                    game.UpgradeManager.OfferResolved -= OnOfferResolved;
                }
            }

            EnemyEvents.Spawned -= OnEnemySpawned;
            if (experience != null) experience.LeveledUp -= OnLeveledUp;
            experience = null;
            subscribed = false;
        }

        static PlayerController FindPlayer()
        {
#if UNITY_2023_1_OR_NEWER
            return FindFirstObjectByType<PlayerController>();
#else
            return FindObjectOfType<PlayerController>();
#endif
        }

        static Vector2 Center
        {
            get
            {
                var cam = Camera.main;
                return cam != null ? (Vector2)cam.transform.position : Vector2.zero;
            }
        }

        void OnLeveledUp(int level) => levelUp.PlayAt(Center);

        void OnOffersPresented(UpgradeOfferKind kind, IReadOnlyList<UpgradeData> offers)
        {
            if (kind == UpgradeOfferKind.WaveReward) cardOffer.PlayAt(Center);
        }

        void OnOfferResolved() => cardChoose.PlayAt(Center);

        void OnEnemySpawned(EnemyController enemy)
        {
            if (bossBgm == null || enemy == null || enemy.Data == null || !enemy.Data.isBoss) return;
            if (game.State == GameState.Result) return;
            BgmPlayer.Play(bossBgm, bgmFade);
        }

        void OnGameEnded(bool isVictory)
        {
            BgmPlayer.Stop(bgmFade);
            (isVictory ? victory : defeat).PlayAt(Center);
        }
    }
}

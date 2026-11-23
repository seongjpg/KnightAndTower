using System;
using UnityEngine;

namespace KnightTower
{
    /// <summary>
    /// 공격 1회를 예고 → 타격 → 후딜로 진행한다. MonoBehaviour가 아니라서 공격자가 들고 Tick만 불러주면 된다.
    /// - 예고 시작 때 위치·방향·범위를 고정하고 예고를 띄운다(안쪽이 0→100% 차오름)
    /// - 예고가 끝나는 순간 onStrike로 판정, 타격 이펙트 재생
    /// - 기절·사망 시 Cancel() → 예고만 사라지고 공격은 나가지 않는다
    /// windup이 0이면 Begin 안에서 즉시 타격(기사 스킬).
    /// </summary>
    public class AttackRunner
    {
        public enum Phase { Idle, Windup, Recover }

        public Phase Current { get; private set; } = Phase.Idle;
        public bool Busy => Current != Phase.Idle;
        public float WindupProgress => windup > 0f ? Mathf.Clamp01(timer / windup) : 1f;

        public event Action WindupStarted;
        public event Action Struck;
        public event Action Finished;

        AttackShape shape;
        Vector2 origin;
        Vector2 dir;
        float windup;
        float recover;
        float timer;
        Team team;
        TelegraphStyle style;
        bool playStrikeFx;
        Action onStrike;
        AttackVisual telegraph;
        Func<Vector2> follow;

        /// <param name="followTarget">있으면 예고·타격 이펙트 위치가 매 프레임 이 위치를 따라간다(단일 대상 표식)</param>
        public void Begin(AttackShape attackShape, Vector2 attackOrigin, Vector2 direction, float windupTime, float recoverTime,
            Team side, TelegraphStyle telegraphStyle, bool playFx, Action strike, Func<Vector2> followTarget = null)
        {
            Cancel();
            follow = followTarget;
            shape = attackShape;
            origin = attackOrigin;
            dir = direction.sqrMagnitude > 0.000001f ? direction.normalized : Vector2.right;
            windup = Mathf.Max(0f, windupTime);
            recover = Mathf.Max(0f, recoverTime);
            team = side;
            style = telegraphStyle;
            playStrikeFx = playFx;
            onStrike = strike;
            timer = 0f;
            Current = Phase.Windup;

            if (windup > 0f) telegraph = AttackFx.ShowTelegraph(shape, origin, dir, team, style);
            WindupStarted?.Invoke();
            if (windup <= 0f) Strike();
        }

        public void Tick(float dt)
        {
            switch (Current)
            {
                case Phase.Windup:
                    timer += dt;
                    if (follow != null)
                    {
                        origin = follow();
                        if (telegraph != null) telegraph.MoveTo(shape.Anchor(origin, dir));
                    }
                    if (telegraph != null) telegraph.SetProgress(WindupProgress);
                    if (timer >= windup) Strike();
                    break;

                case Phase.Recover:
                    timer -= dt;
                    if (timer <= 0f) End();
                    break;
            }
        }

        /// <summary>예고 중이면 취소(공격 안 나감). 후딜 중이면 후딜만 끝낸다.</summary>
        public void Cancel()
        {
            if (!Busy) return;
            AttackFx.Release(telegraph);
            telegraph = null;
            onStrike = null;
            follow = null;
            Current = Phase.Idle;
        }

        void Strike()
        {
            AttackFx.Release(telegraph);
            telegraph = null;
            if (playStrikeFx) AttackFx.PlayStrike(shape, origin, dir, team, style);

            var callback = onStrike;
            onStrike = null;
            callback?.Invoke();
            Struck?.Invoke();

            if (recover > 0f)
            {
                Current = Phase.Recover;
                timer = recover;
            }
            else End();
        }

        void End()
        {
            Current = Phase.Idle;
            Finished?.Invoke();
        }
    }
}

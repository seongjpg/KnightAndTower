using System;
using System.Collections.Generic;
using UnityEngine;

namespace KnightTower
{
    /// <summary>
    /// 게임 일시정지. 여러 곳이 동시에 멈출 수 있다(설정창, 레벨업 카드 선택 등).
    /// 멈춘 주체가 하나라도 남아 있으면 계속 멈춰 있고, 전부 풀려야 다시 흐른다.
    ///   GamePause.Push(this);  // 멈춤
    ///   GamePause.Pop(this);   // 내 몫의 멈춤 해제
    /// 멈춘 동안: Time.timeScale = 0, 효과음 일시정지(AudioListener.pause).
    /// </summary>
    public static class GamePause
    {
        static readonly HashSet<object> owners = new HashSet<object>();
        static float savedTimeScale = 1f;

        public static bool IsPaused => owners.Count > 0;

        /// <summary>멈춤/재개가 바뀔 때(true = 멈춤)</summary>
        public static event Action<bool> Changed;

        public static void Push(object owner)
        {
            if (owner == null || !owners.Add(owner)) return;
            if (owners.Count != 1) return;
            savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            Changed?.Invoke(true);
        }

        public static void Pop(object owner)
        {
            if (owner == null || !owners.Remove(owner)) return;
            if (owners.Count != 0) return;
            Resume();
        }

        public static bool IsPausedBy(object owner) => owner != null && owners.Contains(owner);

        /// <summary>모든 멈춤을 풀고 시간을 되돌린다(재시작·씬 전환 전).</summary>
        public static void Clear()
        {
            if (owners.Count == 0) return;
            owners.Clear();
            Resume();
        }

        static void Resume()
        {
            Time.timeScale = savedTimeScale;
            AudioListener.pause = false;
            Changed?.Invoke(false);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            owners.Clear();
            savedTimeScale = 1f;
            Changed = null;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
    }
}

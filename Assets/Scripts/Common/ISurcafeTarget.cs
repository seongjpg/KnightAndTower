using UnityEngine;

namespace KnightTower
{
    // 원(Radius)이 아닌 모양으로 피격 판정을 하는 대상. 판정 거리는 이 대상 표면까지의 거리로 잰다
    public interface ISurfaceTarget
    {
        Vector2 ClosestPoint(Vector2 point);
    }
}
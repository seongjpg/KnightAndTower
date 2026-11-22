using UnityEngine;

namespace KnightTower
{
    /// <summary>GameSettings가 자동으로 만든다. 첫 프레임에 저장된 볼륨을 믹서에 적용하고 사라진다.</summary>
    public class GameSettingsApplier : MonoBehaviour
    {
        void Start()
        {
            GameSettings.ApplyAudio();
            Destroy(gameObject);
        }
    }
}

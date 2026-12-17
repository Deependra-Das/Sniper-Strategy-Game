using UnityEngine;

namespace SniperStrategyGame.Event
{
    public class SwitchToBulletCameraEvent
    {
        public Transform BulletTransform { get; }

        public SwitchToBulletCameraEvent(Transform bulletTransform)
        {
            BulletTransform = bulletTransform;
        }
    }
}
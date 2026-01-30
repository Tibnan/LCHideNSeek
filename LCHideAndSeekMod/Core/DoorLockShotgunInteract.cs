using GameNetcodeStuff;
using LCHideAndSeekMod.Core.Configuration;
using UnityEngine;

namespace LCHideAndSeekMod.Core
{
    internal class DoorLockShotgunInteract : MonoBehaviour
    {
        private int health;
        private DoorLock mainScript;

        private void Awake()
        {
            this.mainScript = this.gameObject.GetComponentInChildren<DoorLock>();
            this.health = ConfigProcessor.Config.DoorHits;
        }

        public void Hit(PlayerControllerB playerWhoHit)
        {
            if (playerWhoHit == GameNetworkManager.Instance.localPlayerController)
            {
                if (!this.mainScript.isLocked || this.health < 1) return;
                health--;

                if (this.health < 1)
                {
                    mainScript.UnlockDoorSyncWithServer();
                    mainScript.OpenOrCloseDoor(playerWhoHit);
                    this.health = ConfigProcessor.Config.DoorHits;
                }
            }
        }
    }
}

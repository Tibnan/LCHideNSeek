using HarmonyLib;
using LCHideAndSeekMod.Core;
using LCHideAndSeekMod.Core.Configuration;
using LCHideAndSeekMod.Extensions;

namespace LCHideAndSeekMod.Patches
{
    [HarmonyPatch(typeof(ManualCameraRenderer))]
    internal class ManualCameraRendererPatch
    {
        [HarmonyPatch(nameof(ManualCameraRenderer.SwitchRadarTargetForward))]
        [HarmonyPrefix]
        public static bool StopSwitchForward()
        {
            return GameNetworkManager.Instance.localPlayerController.AsHNSPlayer().Role != PlayerRole.Seeker || ConfigProcessor.Config.LetSeekerSwitchCam;
        }

        [HarmonyPatch(nameof(ManualCameraRenderer.SwitchRadarTargetAndSync))]
        [HarmonyPrefix]
        public static bool StopSwitch()
        {
            return GameNetworkManager.Instance.localPlayerController.AsHNSPlayer().Role != PlayerRole.Seeker || ConfigProcessor.Config.LetSeekerSwitchCam;
        }

        [HarmonyPatch(nameof(ManualCameraRenderer.SwitchRadarTargetServerRpc))]
        [HarmonyPrefix]
        public static bool StopSwitchRPC()
        {
            return GameNetworkManager.Instance.localPlayerController.AsHNSPlayer().Role != PlayerRole.Seeker || ConfigProcessor.Config.LetSeekerSwitchCam;
        }
    }
}

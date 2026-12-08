using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

public sealed partial class SoloMenu
{
    private float gathering = 1f;
    private float actionSpeed = 1f;
    private float processingSpeed = 1f;
    private Vector3? waypoint;

    [HarmonyPatch]
    private static class AdventurePacePatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(PowerupInventory), "GetResourceMultiplier");
            yield return AccessTools.Method(typeof(PowerupInventory), "GetAttackSpeedMultiplier");
        }

        private static void Prefix(int[] playerPowerups, out bool __state)
        {
            __state = instance != null && playerPowerups == null && IsSoloGame();
        }

        private static void Postfix(MethodBase __originalMethod, bool __state, ref float __result)
        {
            if (__state && instance != null)
                __result *= __originalMethod.Name == "GetResourceMultiplier" ? instance.gathering : instance.actionSpeed;
        }
    }

    [HarmonyPatch]
    private static class ProcessingPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(FurnaceSync), "Update");
            yield return AccessTools.Method(typeof(CauldronSync), "Update");
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var delta = AccessTools.PropertyGetter(typeof(Time), "deltaTime");
            var scaled = AccessTools.Method(typeof(SoloMenu), "ProcessingDelta");
            foreach (CodeInstruction instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Call && Equals(instruction.operand, delta))
                    instruction.operand = scaled;
                yield return instruction;
            }
        }
    }

    private static float ProcessingDelta()
    {
        return Time.deltaTime * (instance != null && IsSoloGame() ? instance.processingSpeed : 1f);
    }

    private static bool CanUseWaypoint(PlayerMovement player)
    {
        return IsSoloGame() && HasLivingPlayer() && player != null && player.GetRb() != null &&
            World.Instance != null && World.Instance.water != null &&
            (Boat.Instance == null || Boat.Instance.status != Boat.BoatStatus.LeftIsland);
    }

    private void SaveWaypoint()
    {
        PlayerMovement player = PlayerMovement.Instance;
        if (!CanUseWaypoint(player) || !player.grounded || player.transform.position.y <= World.Instance.water.position.y)
        {
            message = "Stand on solid ground above water to mark this spot.";
            return;
        }
        waypoint = player.GetRb().position;
        message = "Waypoint saved for this world.";
    }

    private void ReturnToWaypoint()
    {
        PlayerMovement player = PlayerMovement.Instance;
        if (!waypoint.HasValue || !CanUseWaypoint(player))
            return;

        Rigidbody body = player.GetRb();
        Collider collider = player.GetPlayerCollider();
        if (collider == null || waypoint.Value.y <= World.Instance.water.position.y)
        {
            message = "The waypoint is no longer safe.";
            return;
        }
        Bounds bounds = collider.bounds;
        Vector3 center = bounds.center + waypoint.Value - body.position;
        float radius = Mathf.Max(.05f, Mathf.Min(bounds.extents.x, bounds.extents.z) * .8f);
        float halfHeight = Mathf.Max(0f, bounds.extents.y - radius - .08f);
        Vector3 floorCheck = center - Vector3.up * (bounds.extents.y - .2f);
        if (Physics.CheckCapsule(center - Vector3.up * halfHeight, center + Vector3.up * halfHeight, radius,
            player.whatIsGround, QueryTriggerInteraction.Ignore) ||
            !Physics.Raycast(floorCheck, Vector3.down, .8f, player.whatIsGround, QueryTriggerInteraction.Ignore))
        {
            message = "The waypoint is blocked. Save a new spot.";
            return;
        }
        body.position = waypoint.Value;
        body.velocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        message = "Returned to your waypoint.";
    }

    private void DrawAdventure()
    {
        Heading("Adventure", "Set a return point and tune tools for this solo world.");
        Card(new Rect(218, 112, 347, 338), "Pace");
        gathering = DrawMultiplier(234, 162, "Chopping and mining", gathering);
        actionSpeed = DrawMultiplier(234, 221, "Swing and action speed", actionSpeed);
        processingSpeed = DrawMultiplier(234, 280, "Smelting and cooking", processingSpeed);
        GUI.Label(new Rect(234, 340, 311, 35), "Tool tiers, ingredients and fuel still apply.", small);
        if (Button(new Rect(234, 389, 192, 34), "Reset pace", art: ActionArt.Reset))
            gathering = actionSpeed = processingSpeed = 1f;

        Card(new Rect(580, 112, 352, 338), "Camp waypoint");
        string position = waypoint.HasValue
            ? string.Format("X {0:0}   Y {1:0}   Z {2:0}", waypoint.Value.x, waypoint.Value.y, waypoint.Value.z)
            : "No waypoint saved";
        GUI.Label(new Rect(596, 154, 319, 40), position, section);
        GUI.Label(new Rect(596, 198, 319, 42), "Save a dry spot and return here any time in this world.", wrappedSmall);
        if (Button(new Rect(596, 254, 320, 41), "Mark current spot", art: ActionArt.Blueprint))
            SaveWaypoint();
        if (EnabledButton(new Rect(596, 306, 320, 41), "Return to waypoint", true, waypoint.HasValue))
            ReturnToWaypoint();
        if (EnabledButton(new Rect(596, 374, 151, 34), "Clear waypoint", false, waypoint.HasValue))
        {
            waypoint = null;
            message = "Waypoint cleared.";
        }
    }
}

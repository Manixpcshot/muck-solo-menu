using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

public sealed partial class SoloMenu
{
    private static readonly InventoryItem.CraftRequirement[] NoCraftCost = new InventoryItem.CraftRequirement[0];
    private bool easyCraft;
    private bool freeBuild;
    private bool freeRepair;

    [HarmonyPatch(typeof(UiEvents), "IsSoftUnlocked")]
    [HarmonyPrefix]
    private static bool ShowAllStationRecipes(ref bool __result)
    {
        if (instance == null || !instance.easyCraft || !IsSoloGame())
            return true;
        __result = true;
        return false;
    }

    [HarmonyPatch(typeof(InventoryUI), "IsCraftable")]
    [HarmonyPrefix]
    private static bool AllowFreeRecipe(InventoryItem item, ref bool __result)
    {
        if (instance == null || !instance.easyCraft || item == null || item.craftAmount <= 0 || !IsSoloGame())
            return true;
        __result = true;
        return false;
    }

    [HarmonyPatch(typeof(InventoryUI), "CraftItem")]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> ReplaceRecipeCost(IEnumerable<CodeInstruction> instructions)
    {
        var requirements = AccessTools.Field(typeof(InventoryItem), "requirements");
        var getCost = AccessTools.Method(typeof(SoloMenu), "RecipeCost");
        foreach (CodeInstruction instruction in instructions)
        {
            if (instruction.opcode == OpCodes.Ldfld && Equals(instruction.operand, requirements))
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = getCost;
            }
            yield return instruction;
        }
    }

    private static InventoryItem.CraftRequirement[] RecipeCost(InventoryItem item)
    {
        return instance != null && instance.easyCraft && IsSoloGame() ? NoCraftCost : item.requirements;
    }

    [HarmonyPatch(typeof(BuildManager), "RequestBuildItem")]
    [HarmonyTranspiler]
    private static IEnumerable<CodeInstruction> ReplaceBuildingCost(IEnumerable<CodeInstruction> instructions)
    {
        var useItem = AccessTools.Method(typeof(Hotbar), "UseItem");
        var consume = AccessTools.Method(typeof(SoloMenu), "ConsumeBuildingPiece");
        foreach (CodeInstruction instruction in instructions)
        {
            if ((instruction.opcode == OpCodes.Callvirt || instruction.opcode == OpCodes.Call) &&
                Equals(instruction.operand, useItem))
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = consume;
            }
            yield return instruction;
        }
    }

    private static void ConsumeBuildingPiece(Hotbar hotbar, int quantity)
    {
        if (instance == null || !instance.freeBuild || !IsSoloGame())
            hotbar.UseItem(quantity);
    }

    [HarmonyPatch]
    private static class FreeRepairsPatch
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(InventoryUI), "CanRepair");
            yield return AccessTools.Method(typeof(InventoryUI), "Repair");
        }

        private static bool Prefix(ref bool __result)
        {
            if (instance == null || !instance.freeRepair || !IsSoloGame())
                return true;
            __result = true;
            return false;
        }
    }

    private void DrawWorkshop()
    {
        Heading("Workshop", "Craft, place and repair in your solo world.");
        Card(new Rect(218, 112, 714, 410), "Resource controls");
        easyCraft = Toggle(new Rect(234, 162, 682, 42), "Easy Craft", "", easyCraft, ActionArt.Blueprint);
        GUI.Label(new Rect(244, 209, 660, 25), "Reveal all recipes at the current station and craft without materials.", small);
        freeBuild = Toggle(new Rect(234, 249, 682, 42), "Reusable building pieces", "", freeBuild);
        GUI.Label(new Rect(244, 296, 660, 25), "Place a piece without spending it. Keep one copy in your hotbar.", small);
        freeRepair = Toggle(new Rect(234, 336, 682, 42), "Free repairs", "", freeRepair);
        GUI.Label(new Rect(244, 383, 660, 25), "Repair objects and ship parts without supplying materials.", small);
        shipSupplies = Toggle(new Rect(234, 423, 682, 42), "Ship supply assist", "", shipSupplies, ActionArt.Anchor);
        GUI.Label(new Rect(244, 470, 660, 36), "Interact to collect missing ship parts, then interact again to fit them.", small);
    }
}

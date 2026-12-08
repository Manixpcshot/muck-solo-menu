using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

public sealed partial class SoloMenu
{
    private static readonly FieldInfo HotbarSlots = AccessTools.Field(typeof(Hotbar), "inventoryCells");
    private static readonly FieldInfo ActiveHotbarSlot = AccessTools.Field(typeof(Hotbar), "currentActive");
    private bool shipSupplies;

    private sealed class ShipRequirement
    {
        public readonly InventoryItem Item;
        public readonly int Required;
        public readonly int Missing;

        public ShipRequirement(InventoryItem item, int required, int owned)
        {
            Item = item;
            Required = required;
            Missing = Math.Max(0, required - owned);
        }
    }

    private static bool IsAssistedShipPart(RepairInteract part)
    {
        Boat boat = Boat.Instance;
        return instance != null && instance.shipSupplies && IsSoloGame() &&
            boat != null && boat.status != Boat.BoatStatus.LeftIsland && part != null &&
            part.gameObject.activeInHierarchy && part.transform.IsChildOf(boat.transform) &&
            part.requirements != null && part.requirements.Length > 0;
    }

    private static ShipRequirement[] GetShipRequirements(RepairInteract part, InventoryUI inventory)
    {
        return part.requirements.Where(item => item != null && item.amount > 0)
            .GroupBy(item => item.id)
            .Select(group => new ShipRequirement(group.First(), group.Sum(item => item.amount),
                CountItem(inventory, group.First()))).ToArray();
    }

    private static bool CanFitShipSupplies(InventoryUI inventory, ShipRequirement[] requirements)
    {
        int freeSlots = inventory.cells.Count(cell => cell != null && cell.currentItem == null);
        foreach (ShipRequirement requirement in requirements)
        {
            int remaining = requirement.Missing;
            if (remaining == 0)
                continue;
            InventoryItem item = requirement.Item;
            int stackSize = 1;
            if (item.stackable)
            {
                stackSize = Math.Max(1, item.max);
                foreach (InventoryCell slot in inventory.cells)
                {
                    if (slot != null && slot.currentItem != null && slot.currentItem.Compare(item))
                        remaining -= Math.Max(0, slot.currentItem.max - slot.currentItem.amount);
                }
            }
            if (remaining > 0)
                freeSlots -= (remaining - 1) / stackSize + 1;
            if (freeSlots < 0)
                return false;
        }
        return true;
    }

    private static void GiveShipSupplies(InventoryUI inventory, ShipRequirement[] requirements)
    {
        Hotbar hotbar = Hotbar.Instance;
        InventoryCell[] hotbarCells = hotbar == null ? null : (InventoryCell[])HotbarSlots.GetValue(hotbar);
        IList<InventoryCell> slots = inventory.cells;
        if (hotbarCells != null)
            slots = hotbarCells.Where(inventory.cells.Contains).Concat(inventory.cells).Distinct().ToList();

        InventoryItem firstSupplied = null;
        foreach (ShipRequirement requirement in requirements)
        {
            if (requirement.Missing == 0)
                continue;
            AddToSlots(slots, requirement.Item, requirement.Missing);
            if (firstSupplied == null)
                firstSupplied = requirement.Item;
        }
        if (firstSupplied != null && hotbarCells != null)
            EquipShipSupply(hotbar, hotbarCells, inventory, firstSupplied);
    }

    private static void EquipShipSupply(Hotbar hotbar, InventoryCell[] hotbarCells, InventoryUI inventory, InventoryItem item)
    {
        int index = Array.FindIndex(hotbarCells, slot => slot != null && slot.currentItem != null && slot.currentItem.Compare(item));
        if (index < 0)
        {
            index = Array.FindIndex(hotbarCells, slot => slot != null && slot.currentItem == null && inventory.cells.Contains(slot));
            InventoryCell bag = inventory.cells.Find(slot => slot != null && slot.currentItem != null && slot.currentItem.Compare(item));
            if (index < 0 || bag == null)
                return;
            InventoryCell target = hotbarCells[index];
            target.currentItem = bag.currentItem;
            bag.RemoveItem();
            target.UpdateCell();
        }
        ActiveHotbarSlot.SetValue(hotbar, index);
        hotbar.UpdateHotbar();
    }

    [HarmonyPatch(typeof(RepairInteract), "GetName")]
    [HarmonyPostfix]
    private static void ShowShipSupplyPrompt(RepairInteract __instance, ref string __result)
    {
        if (!IsAssistedShipPart(__instance))
            return;
        InventoryUI inventory = ReadyInventory();
        if (inventory == null)
            return;
        ShipRequirement[] requirements = GetShipRequirements(__instance, inventory);
        string[] missing = requirements.Where(requirement => requirement.Missing > 0)
            .Select(requirement => requirement.Missing + " × " + requirement.Item.name).ToArray();
        if (missing.Length == 0)
            __result += "\n<b>Interact to fit parts</b>";
        else if (CanFitShipSupplies(inventory, requirements))
            __result += "\n<b>Interact for " + string.Join(", ", missing) + "</b>";
        else
            __result += "\n<b>Make room for " + string.Join(", ", missing) + "</b>";
        __result += "</size>";
    }

    [HarmonyPatch(typeof(RepairInteract), "Interact")]
    [HarmonyPrefix]
    private static bool SupplyBeforeRepair(RepairInteract __instance)
    {
        if (!IsAssistedShipPart(__instance))
            return true;
        InventoryUI inventory = ReadyInventory();
        if (inventory == null)
            return false;
        ShipRequirement[] requirements = GetShipRequirements(__instance, inventory);
        if (!requirements.Any(requirement => requirement.Missing > 0))
            return true;
        if (CanFitShipSupplies(inventory, requirements))
            GiveShipSupplies(inventory, requirements);
        return false;
    }

    [HarmonyPatch(typeof(RepairInteract), "LocalExecute")]
    [HarmonyPrefix]
    private static bool ConsumeShipSupplies(RepairInteract __instance)
    {
        if (!IsAssistedShipPart(__instance))
            return true;
        InventoryUI inventory = ReadyInventory();
        if (inventory == null)
            return true;
        foreach (ShipRequirement requirement in GetShipRequirements(__instance, inventory))
            RemoveFromInventory(inventory, requirement.Item, requirement.Required - requirement.Missing);
        return false;
    }
}

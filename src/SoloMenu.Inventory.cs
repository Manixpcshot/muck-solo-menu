using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using TMPro;
using UnityEngine;

public sealed partial class SoloMenu
{
    private ItemManager catalogSource;
    private InventoryItem[] items = new InventoryItem[0];
    private Powerup[] powerups = new Powerup[0];
    private string[] categories = { "All types" };
    private static readonly FieldInfo PowerupStacks = AccessTools.Field(typeof(PowerupInventory), "powerups");
    private static readonly FieldInfo PowerupHud = AccessTools.Field(typeof(PowerupUI), "powerups");

    private void RefreshCatalog()
    {
        ItemManager source = ItemManager.Instance;
        if (source == null || source == catalogSource || source.allItems == null || source.allPowerups == null)
            return;

        catalogSource = source;
        items = source.allItems.Values.Where(item => item != null)
            .OrderBy(item => item.name, StringComparer.OrdinalIgnoreCase).ToArray();
        powerups = source.allPowerups.Values.Where(powerup => powerup != null)
            .OrderBy(powerup => powerup.name, StringComparer.OrdinalIgnoreCase).ToArray();
        categories = new[] { "All types" }.Concat(items.Select(item => item.type.ToString())
            .Distinct().OrderBy(type => type, StringComparer.OrdinalIgnoreCase)).ToArray();
        category = 0;
        page = 0;
    }

    private static int CountItem(InventoryUI inventory, InventoryItem item)
    {
        int total = 0;
        foreach (InventoryCell cell in inventory.cells)
            if (cell != null && cell.currentItem != null && cell.currentItem.Compare(item))
                total += cell.currentItem.amount;
        return total;
    }

    private static int AddToInventory(InventoryUI inventory, InventoryItem item, int amount)
    {
        return AddToSlots(inventory.cells, item, amount);
    }

    private static int AddToSlots(IList<InventoryCell> cells, InventoryItem item, int amount)
    {
        int remaining = amount;
        if (item.stackable)
        {
            foreach (InventoryCell cell in cells)
            {
                if (remaining == 0)
                    break;
                InventoryItem stack = cell == null ? null : cell.currentItem;
                if (stack == null || !stack.Compare(item))
                    continue;
                int added = Math.Min(remaining, Math.Max(0, stack.max - stack.amount));
                if (added == 0)
                    continue;
                stack.amount += added;
                remaining -= added;
                cell.UpdateCell();
            }
        }

        foreach (InventoryCell cell in cells)
        {
            if (remaining == 0)
                break;
            if (cell == null || cell.currentItem != null)
                continue;
            int added = item.stackable ? Math.Min(remaining, Math.Max(1, item.max)) : 1;
            cell.ForceAddItem(item, added);
            remaining -= added;
        }

        if (remaining != amount && Hotbar.Instance != null)
            Hotbar.Instance.UpdateHotbar();
        return amount - remaining;
    }

    private static int RoomFor(InventoryUI inventory, InventoryItem item, int requested)
    {
        int remaining = requested;
        foreach (InventoryCell cell in inventory.cells)
        {
            if (cell == null)
                continue;
            InventoryItem current = cell.currentItem;
            if (current == null)
                remaining -= item.stackable ? Math.Max(1, item.max) : 1;
            else if (item.stackable && current.Compare(item))
                remaining -= Math.Max(0, current.max - current.amount);
            if (remaining <= 0)
                return requested;
        }
        return requested - remaining;
    }

    private static void RemoveFromInventory(InventoryUI inventory, InventoryItem item, int amount)
    {
        foreach (InventoryCell cell in inventory.cells)
        {
            if (amount == 0)
                break;
            InventoryItem stack = cell == null ? null : cell.currentItem;
            if (stack == null || !stack.Compare(item))
                continue;
            int removed = Math.Min(amount, stack.amount);
            amount -= removed;
            if (removed == stack.amount)
                cell.RemoveItem();
            else
            {
                stack.amount -= removed;
                cell.UpdateCell();
            }
        }
        if (Hotbar.Instance != null)
            Hotbar.Instance.UpdateHotbar();
    }

    private static InventoryUI ReadyInventory()
    {
        InventoryUI inventory = InventoryUI.Instance;
        return IsSoloGame() && HasLivingPlayer() && inventory != null && inventory.cells != null ? inventory : null;
    }

    private void GiveItem(InventoryItem item, int amount)
    {
        InventoryUI inventory = ReadyInventory();
        if (inventory == null)
            return;
        int added = AddToInventory(inventory, item, amount);
        message = added == amount
            ? string.Format("Added {0} x {1}.", added, item.name)
            : string.Format("Added {0}/{1} x {2}. Inventory is full.", added, amount, item.name);
    }

    private void ChangeCoins(InventoryUI inventory, InventoryItem coin, int amount, bool setTotal)
    {
        int before = CountItem(inventory, coin);
        int target = setTotal ? amount : before + amount;
        if (target >= before)
            AddToInventory(inventory, coin, target - before);
        else
            RemoveFromInventory(inventory, coin, before - target);

        int after = CountItem(inventory, coin);
        message = after == target ? "Coins: " + after : "Coins: " + after + ". Inventory is full.";
    }

    private void GivePowerup(Powerup powerup, int amount)
    {
        PowerupInventory inventory = PowerupInventory.Instance;
        if (!IsSoloGame() || !HasLivingPlayer() || inventory == null || PowerupUI.Instance == null)
            return;
        int[] stacks = (int[])PowerupStacks.GetValue(inventory);
        if (stacks == null || powerup.id < 0 || powerup.id >= stacks.Length)
            return;

        AddPowerupStacks(powerup, amount, stacks, false);
        PlayerStatus.Instance.UpdateStats();
        message = string.Format("{0}: {1:N0} owned.", powerup.name, stacks[powerup.id]);
    }

    private int GrantPowerupGroup(IEnumerable<Powerup> group, int amount, bool topUp)
    {
        PowerupInventory inventory = PowerupInventory.Instance;
        if (!IsSoloGame() || !HasLivingPlayer() || inventory == null || PowerupUI.Instance == null || amount < 1 || amount > 100)
            return 0;
        int[] stacks = (int[])PowerupStacks.GetValue(inventory);
        if (stacks == null)
            return 0;
        int applied = 0;
        foreach (Powerup powerup in group)
        {
            if (powerup != null && powerup.id >= 0 && powerup.id < stacks.Length)
                applied += AddPowerupStacks(powerup, amount, stacks, topUp);
        }
        if (applied > 0)
            PlayerStatus.Instance.UpdateStats();
        message = applied == 0 ? "No powerup stacks changed." : "Granted " + applied.ToString("N0") + " powerup stacks.";
        return applied;
    }

    private static int AddPowerupStacks(Powerup powerup, int amount, int[] stacks, bool topUp)
    {
        int id = powerup.id;
        int before = stacks[id];
        int after = topUp ? Math.Max(before, amount) : (int)Math.Min(int.MaxValue, (long)before + amount);
        if (after == before)
            return 0;
        var widgets = (Dictionary<int, GameObject>)PowerupHud.GetValue(PowerupUI.Instance);
        if (widgets == null)
            return 0;
        if (!widgets.ContainsKey(id))
            PowerupUI.Instance.AddPowerup(id);
        TextMeshProUGUI label = widgets[id].GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null)
            label.text = after.ToString();
        stacks[id] = after;
        return after - before;
    }

    private static int OwnedPowerup(Powerup powerup)
    {
        PowerupInventory inventory = PowerupInventory.Instance;
        int[] stacks = inventory == null ? null : (int[])PowerupStacks.GetValue(inventory);
        return stacks != null && powerup.id >= 0 && powerup.id < stacks.Length ? stacks[powerup.id] : 0;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;

public sealed partial class SoloMenu
{
    private sealed class Kit
    {
        public readonly string Name;
        public readonly string Description;
        public readonly string Icon;
        public readonly KeyValuePair<string, int>[] Supplies;

        public Kit(string name, string description, string icon, params KeyValuePair<string, int>[] supplies)
        {
            Name = name;
            Description = description;
            Icon = icon;
            Supplies = supplies;
        }
    }

    private static readonly Kit[] Kits =
    {
        new Kit("Trailhead", "Tools and supplies for the first day.", "Axe_Wood",
            Supply("Axe_Wood", 1), Supply("Pickaxe_Wood", 1), Supply("Wood_normal", 25), Supply("Apple", 5)),
        new Kit("Camp Builder", "Set up crafting and storage at camp.", "WorkBench",
            Supply("WorkBench", 1), Supply("Furnace", 1), Supply("Chest", 1), Supply("Wood_normal", 30)),
        new Kit("Ranger", "A bow, a bundle of arrows and food.", "Bow_Birch",
            Supply("Bow_Birch", 1), Supply("Arrow_Flint", 50), Supply("Bread", 5), Supply("Torch", 5))
    };
    private static readonly Kit[] GearKits =
    {
        EquipmentKit("Iron / Steel", "Steel", "Sword_Steel", "Torso_Steel 3", "Axe_Steel", "Pickaxe_Steel"),
        EquipmentKit("Gold", "Gold", "Sword_Gold", "Torso_Gold", "Axe_Gold", "Pickaxe_Gold"),
        EquipmentKit("Mithril", "Mithril", "Sword_Mithril", "Torso_Mithril", "Axe_Mithril", "Pickaxe_Mithril"),
        EquipmentKit("Adamantite", "Adamantite", "Sword_Adamantite", "Torso_Adamantite", "Axe_Adamntite", "Pickaxe_Adamantite"),
        EquipmentKit("Obamium", "Obamium", "Sword_Obamium", "Torso_Obamium"),
        EquipmentKit("Chunkium", "Chunkium", "Chunky Hammer", "Torso_Chunkium")
    };
    private static readonly Kit[] MaterialKits =
    {
        MaterialKit("Iron", "Ore_Iron", "Bar_iron"),
        MaterialKit("Gold", "Ore_Gold", "Bar_Gold"),
        MaterialKit("Mithril", "Ore_Mithrill", "Bar_Mithril"),
        MaterialKit("Adamantite", "Ore_Adamantite", "Bar_Adamantite"),
        MaterialKit("Obamium", "Ore_Obamium", "Bar_Obamium"),
        MaterialKit("Chunkium", "Ore_Chunkium", "Bar_Chunkium")
    };
    private static readonly string[] PresetGroups = { "Starter kits", "Gear sets", "Materials" };
    private static readonly Kit[][] PresetCatalog = { Kits, GearKits, MaterialKits };

    private readonly HashSet<string> favorites = new HashSet<string>(StringComparer.Ordinal);
    private ConfigEntry<string> savedFavorites;
    private bool favoritesOnly;
    private int selectedKit;
    private int kitGroup;
    private int kitPage;
    private int contentsPage;

    private static Kit EquipmentKit(string name, string suffix, string weapon, string torso, params string[] tools)
    {
        var supplies = new List<KeyValuePair<string, int>>
        {
            Supply(weapon, 1), Supply("Hat_" + suffix, 1), Supply(torso, 1),
            Supply("Legs_" + suffix, 1), Supply("Boots_" + suffix, 1)
        };
        supplies.AddRange(tools.Select(tool => Supply(tool, 1)));
        return new Kit(name, tools.Length > 0 ? "Weapon, full armor and tools." : "Weapon and full armor.", weapon, supplies.ToArray());
    }

    private static Kit MaterialKit(string name, string ore, string bar)
    {
        return new Kit(name, "25 ore, 25 bars and 15 coal.", bar, Supply(ore, 25), Supply(bar, 25), Supply("Coal", 15));
    }

    private static KeyValuePair<string, int> Supply(string assetName, int quantity)
    {
        return new KeyValuePair<string, int>(assetName, quantity);
    }

    private void LoadFavorites()
    {
        savedFavorites = Config.Bind("Catalog", "Favorites", "", "Item and powerup favorites saved by Field Kit.");
        foreach (string value in savedFavorites.Value.Split('|'))
            if (value.Length != 0)
                favorites.Add(Uri.UnescapeDataString(value));
    }

    private static string FavoriteKey(string type, UnityEngine.Object asset)
    {
        return type + ":" + asset.name;
    }

    private bool IsFavorite(string type, UnityEngine.Object asset)
    {
        return favorites.Contains(FavoriteKey(type, asset));
    }

    private void ToggleFavorite(string type, UnityEngine.Object asset)
    {
        string key = FavoriteKey(type, asset);
        bool added = favorites.Add(key);
        if (!added)
            favorites.Remove(key);
        savedFavorites.Value = string.Join("|", favorites.OrderBy(value => value, StringComparer.Ordinal)
            .Select(Uri.EscapeDataString).ToArray());
        message = added ? "Pinned to favorites." : "Removed from favorites.";
    }

    private InventoryItem FindSupply(string assetName)
    {
        return Array.Find(items, item => ((UnityEngine.Object)item).name == assetName);
    }

    private void Restock(Kit kit)
    {
        InventoryUI inventory = ReadyInventory();
        if (inventory == null)
            return;

        int added = 0;
        int missing = 0;
        bool catalogMissing = false;
        foreach (var supply in kit.Supplies)
        {
            InventoryItem item = FindSupply(supply.Key);
            if (item == null)
            {
                catalogMissing = true;
                continue;
            }
            int needed = Math.Max(0, supply.Value - CountItem(inventory, item));
            int received = AddToInventory(inventory, item, needed);
            added += received;
            missing += needed - received;
        }

        if (catalogMissing)
            message = string.Format("{0}: added {1}. Some supplies are missing from the catalog.", kit.Name, added);
        else if (missing > 0)
            message = string.Format("{0}: added {1}. No room for {2} more.", kit.Name, added, missing);
        else
            message = added == 0 ? kit.Name + " is already fully stocked." : kit.Name + ": added " + added + ".";
    }

    private void DrawKits()
    {
        if (Button(new Rect(739, 36, 193, 36), personalKits ? "Show preset kits" : "My kit profiles"))
        {
            personalKits = !personalKits;
            message = "";
            confirmDelete = false;
        }
        if (personalKits)
        {
            DrawKitProfiles();
            return;
        }
        Heading("Supply kits", "Choose a preset and top up only the supplies you're missing.");
        for (int i = 0; i < PresetGroups.Length; i++)
        {
            if (Button(new Rect(218 + 130 * i, 111, 121, 31), PresetGroups[i], kitGroup == i) && kitGroup != i)
            {
                kitGroup = i;
                SelectKitPage(0);
            }
        }
        Kit[] presets = PresetCatalog[kitGroup];
        const int pageSize = 3;
        int pages = (presets.Length + pageSize - 1) / pageSize;
        if (EnabledButton(new Rect(708, 111, 44, 31), "<", false, kitPage > 0))
            SelectKitPage(kitPage - 1);
        GUI.Label(new Rect(759, 111, 119, 31), (kitPage + 1) + " / " + pages, centered);
        if (EnabledButton(new Rect(888, 111, 44, 31), ">", false, kitPage + 1 < pages))
            SelectKitPage(kitPage + 1);
        int start = kitPage * pageSize;
        for (int i = start; i < Math.Min(presets.Length, start + pageSize); i++)
        {
            Kit option = presets[i];
            Rect tile = new Rect(218 + 241 * (i - start), 151, 232, 92);
            if (Button(tile, ""))
            {
                selectedKit = i;
                contentsPage = 0;
                message = "";
            }
            if (selectedKit == i)
            {
                Paint(tile, card, Hover);
                Fill(new Rect(tile.x + 14, tile.y + 13, 30, 2), Accent);
            }
            InventoryItem icon = FindSupply(option.Icon);
            DrawSprite(new Rect(tile.x + 176, tile.y + 15, 36, 36), icon == null ? null : icon.sprite);
            GUI.Label(new Rect(tile.x + 15, tile.y + 27, 159, 27), option.Name, section);
            GUI.Label(new Rect(tile.x + 15, tile.y + 56, 194, 27), option.Description, wrappedSmall);
        }

        Kit kit = presets[selectedKit];
        InventoryUI inventory = ReadyInventory();
        Card(new Rect(218, 257, 714, 272), kit.Name + " supplies");
        GUI.Label(new Rect(741, 271, 172, 25), "IN BAG  /  TARGET", rightSmall);
        const int visibleSupplies = 4;
        int first = contentsPage * visibleSupplies;
        int contentsPages = (kit.Supplies.Length + visibleSupplies - 1) / visibleSupplies;
        for (int i = first; i < Math.Min(first + visibleSupplies, kit.Supplies.Length); i++)
        {
            var supply = kit.Supplies[i];
            InventoryItem item = FindSupply(supply.Key);
            int y = 309 + 36 * (i - first);
            Paint(new Rect(233, y, 683, 32), smallRound, Raised);
            DrawSprite(new Rect(242, y + 4, 24, 24), item == null ? null : item.sprite);
            GUI.Label(new Rect(277, y, 432, 32), item == null ? supply.Key : item.name, body);
            string owned = inventory == null || item == null ? "—" : CountItem(inventory, item).ToString();
            GUI.Label(new Rect(746, y, 154, 32), owned + "   /   " + supply.Value, rightAccent);
        }
        if (EnabledButton(new Rect(233, 470, 77, 42), "Previous", false, contentsPage > 0))
            contentsPage--;
        GUI.Label(new Rect(317, 470, 133, 42), "Parts " + (contentsPage + 1) + " / " + contentsPages, centered);
        if (EnabledButton(new Rect(457, 470, 77, 42), "Next", false, contentsPage + 1 < contentsPages))
            contentsPage++;
        if (EnabledButton(new Rect(715, 470, 201, 42), "Restock kit", true, inventory != null && catalogSource != null))
            Restock(kit);
    }

    private void SelectKitPage(int pageIndex)
    {
        kitPage = pageIndex;
        selectedKit = kitPage * 3;
        contentsPage = 0;
        message = "";
    }
}

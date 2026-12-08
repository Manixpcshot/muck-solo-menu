using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using BepInEx.Configuration;
using UnityEngine;

public sealed partial class SoloMenu
{
    [DataContract]
    private sealed class KitTarget
    {
        [DataMember] public string Asset;
        [DataMember] public int Quantity;
    }

    [DataContract]
    private sealed class KitProfile
    {
        [DataMember] public string Name;
        [DataMember] public List<KitTarget> Targets = new List<KitTarget>();
        [DataMember(EmitDefaultValue = false)] public ProfileSettings Settings;
    }

    [DataContract]
    private sealed class ProfileSettings
    {
        [DataMember] public bool Saved;
        [DataMember] public bool GodMode;
        [DataMember] public bool Stamina;
        [DataMember] public bool Food;
        [DataMember] public bool NoDrowning;
        [DataMember] public bool Daylight;
        [DataMember] public bool UnlimitedCoins;
        [DataMember] public bool Craft;
        [DataMember] public bool Build;
        [DataMember] public bool Repair;
        [DataMember] public bool ShipSupplies;
        [DataMember] public float Speed;
        [DataMember] public float Jump;
        [DataMember] public float Gathering;
        [DataMember] public float ActionSpeed;
        [DataMember] public float ProcessingSpeed;
    }

    [DataContract]
    private sealed class KitProfiles
    {
        [DataMember] public List<KitProfile> Entries = new List<KitProfile>();
    }

    private const int TargetLimit = 99999;
    private const int ProfileLimit = 32;
    private const int TargetPageSize = 4;
    private static readonly DataContractJsonSerializer ProfileSerializer = new DataContractJsonSerializer(typeof(KitProfiles));
    private KitProfiles profileBook = new KitProfiles();
    private ConfigEntry<string> storedProfiles;
    private bool personalKits;
    private bool confirmDelete;
    private int profileIndex = -1;
    private int targetPage;
    private string profileName = "";

    private KitProfile ActiveProfile
    {
        get { return profileIndex >= 0 && profileIndex < profileBook.Entries.Count ? profileBook.Entries[profileIndex] : null; }
    }

    private void LoadKitProfiles()
    {
        storedProfiles = Config.Bind("Supply kits", "Profiles", "", "Saved personal kit profiles.");
        profileBook = new KitProfiles();
        if (storedProfiles.Value.Length > 0)
        {
            try
            {
                KitProfiles loaded;
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(storedProfiles.Value)))
                    loaded = (KitProfiles)ProfileSerializer.ReadObject(stream);
                if (loaded != null && loaded.Entries != null)
                {
                    loaded.Entries.RemoveAll(profile => profile == null || string.IsNullOrWhiteSpace(profile.Name) || profile.Targets == null);
                    foreach (KitProfile profile in loaded.Entries)
                        profile.Targets.RemoveAll(target => target == null || string.IsNullOrEmpty(target.Asset) ||
                            target.Quantity <= 0 || target.Quantity > TargetLimit);
                    profileBook = loaded;
                }
            }
            catch (SerializationException error)
            {
                Logger.LogWarning("Cannot read saved kit profiles: " + error.Message);
            }
        }
        SelectProfile(profileBook.Entries.Count == 0 ? -1 : 0);
    }

    private void SaveProfiles()
    {
        using (var stream = new MemoryStream())
        {
            ProfileSerializer.WriteObject(stream, profileBook);
            storedProfiles.Value = Encoding.UTF8.GetString(stream.ToArray());
        }
    }

    private void SelectProfile(int index)
    {
        profileIndex = index;
        profileName = ActiveProfile == null ? "" : ActiveProfile.Name;
        targetPage = 0;
        confirmDelete = false;
    }

    private bool ValidateProfileName(string name, KitProfile ignored)
    {
        if (name.Length == 0 || profileBook.Entries.Any(profile => profile != ignored &&
            string.Equals(name, profile.Name, StringComparison.OrdinalIgnoreCase)))
        {
            message = "Enter a unique profile name.";
            return false;
        }
        return true;
    }

    private void CreateProfile(string name)
    {
        name = name.Trim();
        if (profileBook.Entries.Count >= ProfileLimit || !ValidateProfileName(name, null))
            return;
        profileBook.Entries.Add(new KitProfile { Name = name });
        SelectProfile(profileBook.Entries.Count - 1);
        SaveProfiles();
        message = "Created " + name + ". Merge your bag or set targets in Items.";
    }

    private void AddProfileItem(InventoryItem item, int amount)
    {
        KitProfile profile = ActiveProfile;
        if (profile == null)
            return;
        SetKitTarget(profile, ((UnityEngine.Object)item).name, amount, false);
        SaveProfiles();
        message = string.Format("{0}: set {1} x {2}.", profile.Name, amount, item.name);
    }

    private static void SetKitTarget(KitProfile profile, string asset, int amount, bool merge)
    {
        KitTarget target = profile.Targets.Find(entry => entry.Asset == asset);
        if (target == null)
            profile.Targets.Add(new KitTarget { Asset = asset, Quantity = amount });
        else
            target.Quantity = merge ? Math.Max(target.Quantity, amount) : amount;
    }

    private void MergeBag(InventoryUI inventory)
    {
        KitProfile profile = ActiveProfile;
        if (profile == null || inventory == null || catalogSource == null)
            return;
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (InventoryCell cell in inventory.cells)
        {
            InventoryItem current = cell == null ? null : cell.currentItem;
            InventoryItem original;
            if (current == null || current.amount <= 0 || !catalogSource.allItems.TryGetValue(current.id, out original) || original == null)
                continue;
            string asset = ((UnityEngine.Object)original).name;
            int previous;
            counts.TryGetValue(asset, out previous);
            counts[asset] = (int)Math.Min(TargetLimit, (long)previous + current.amount);
        }
        foreach (var target in counts.OrderBy(pair => pair.Key, StringComparer.Ordinal))
            SetKitTarget(profile, target.Key, target.Value, true);
        SaveProfiles();
        message = counts.Count == 0 ? "Your bag is empty." : "Merged " + counts.Count + " item types into " + profile.Name + ".";
    }

    private void LoadActiveKit()
    {
        KitProfile profile = ActiveProfile;
        if (profile == null || profile.Targets.Count == 0)
            return;
        Restock(new Kit(profile.Name, "", "", profile.Targets.Select(target => Supply(target.Asset, target.Quantity)).ToArray()));
    }

    private void CaptureProfileSettings(KitProfile profile)
    {
        profile.Settings = new ProfileSettings
        {
            Saved = true, GodMode = health, Stamina = stamina, Food = hunger, NoDrowning = noDrowning,
            Daylight = keepDaylight, UnlimitedCoins = freePurchases, Craft = easyCraft, Build = freeBuild,
            Repair = freeRepair, ShipSupplies = shipSupplies, Speed = speed, Jump = jump,
            Gathering = gathering, ActionSpeed = actionSpeed, ProcessingSpeed = processingSpeed
        };
        SaveProfiles();
        message = "Saved options in " + profile.Name + ".";
    }

    private void ApplyProfileSettings(KitProfile profile)
    {
        ProfileSettings settings = profile.Settings;
        if (settings == null || !settings.Saved || !IsSoloGame())
            return;
        health = settings.GodMode;
        stamina = settings.Stamina;
        hunger = settings.Food;
        noDrowning = settings.NoDrowning;
        keepDaylight = settings.Daylight;
        freePurchases = settings.UnlimitedCoins;
        easyCraft = settings.Craft;
        freeBuild = settings.Build;
        freeRepair = settings.Repair;
        shipSupplies = settings.ShipSupplies;
        speed = float.IsNaN(settings.Speed) ? 1f : Mathf.Clamp(settings.Speed, 1f, 4f);
        jump = float.IsNaN(settings.Jump) ? 1f : Mathf.Clamp(settings.Jump, 1f, 4f);
        gathering = float.IsNaN(settings.Gathering) ? 1f : Mathf.Clamp(settings.Gathering, 1f, 4f);
        actionSpeed = float.IsNaN(settings.ActionSpeed) ? 1f : Mathf.Clamp(settings.ActionSpeed, 1f, 4f);
        processingSpeed = float.IsNaN(settings.ProcessingSpeed) ? 1f : Mathf.Clamp(settings.ProcessingSpeed, 1f, 4f);
        message = "Applied options from " + profile.Name + ".";
    }

    private void DrawKitProfiles()
    {
        Heading("My kit profiles", "Save personal kits and load their supplies in any solo world.");
        Card(new Rect(218, 112, 225, 412), "Saved profiles");
        int start = Mathf.Clamp(profileIndex - 2, 0, Math.Max(0, profileBook.Entries.Count - 6));
        int end = Math.Min(start + 6, profileBook.Entries.Count);
        if (end == 0)
            GUI.Label(new Rect(234, 160, 194, 34), "No saved profiles yet.", muted);
        for (int i = start; i < end; i++)
            if (Button(new Rect(234, 158 + (i - start) * 45, 193, 38), profileBook.Entries[i].Name, i == profileIndex, true))
                OpenProfile(i);
        if (EnabledButton(new Rect(234, 451, 92, 31), "Previous", false, profileIndex > 0))
            OpenProfile(profileIndex - 1);
        if (EnabledButton(new Rect(335, 451, 92, 31), "Next", false, profileIndex + 1 < profileBook.Entries.Count))
            OpenProfile(profileIndex + 1);

        Card(new Rect(455, 112, 477, 412), "Profile editor");
        profileName = Field(new Rect(471, 157, 212, 36), profileName, 28, "Profile name", false);
        if (Button(new Rect(692, 157, 103, 36), "Create new", true))
            CreateProfile(profileName);
        KitProfile profile = ActiveProfile;
        if (EnabledButton(new Rect(804, 157, 112, 36), "Rename", false, profile != null) &&
            ValidateProfileName(profileName.Trim(), profile))
        {
            profile.Name = profileName.Trim();
            SaveProfiles();
            message = "Profile renamed.";
        }
        if (profile == null)
        {
            GUI.Label(new Rect(471, 210, 444, 28), "Type a name and choose Create new.", muted);
            return;
        }

        InventoryUI inventory = ReadyInventory();
        if (EnabledButton(new Rect(471, 208, 144, 34), "Merge bag", false, inventory != null && catalogSource != null))
            MergeBag(inventory);
        if (Button(new Rect(624, 208, 144, 34), "Pick items"))
        {
            NavigateTab(2);
            category = 0;
        }
        if (EnabledButton(new Rect(777, 208, 139, 34), "Load kit", true,
            inventory != null && profile.Targets.Count != 0, ActionArt.Blueprint))
            LoadActiveKit();

        int pages = Math.Max(1, (profile.Targets.Count + TargetPageSize - 1) / TargetPageSize);
        targetPage = Mathf.Clamp(targetPage, 0, pages - 1);
        int first = targetPage * TargetPageSize;
        int last = Math.Min(profile.Targets.Count, first + TargetPageSize);
        if (last == 0)
            GUI.Label(new Rect(471, 263, 445, 27), "Merge your bag or pick targets from Items.", muted);
        for (int i = first; i < last; i++)
        {
            KitTarget target = profile.Targets[i];
            InventoryItem entry = FindSupply(target.Asset);
            int y = 257 + (i - first) * 41;
            Paint(new Rect(471, y, 445, 35), smallRound, Raised);
            DrawSprite(new Rect(479, y + 5, 25, 25), entry == null ? null : entry.sprite);
            GUI.Label(new Rect(511, y, 283, 35), entry == null ? target.Asset : entry.name, body);
            GUI.Label(new Rect(792, y, 76, 35), "× " + target.Quantity.ToString("N0"), rightSmall);
            if (Button(new Rect(879, y + 3, 32, 29), "−"))
            {
                profile.Targets.RemoveAt(i);
                SaveProfiles();
                break;
            }
        }
        if (EnabledButton(new Rect(471, 431, 67, 33), "Prev", false, targetPage > 0))
            targetPage--;
        if (EnabledButton(new Rect(642, 431, 67, 33), "Next", false, targetPage + 1 < pages))
            targetPage++;
        GUI.Label(new Rect(545, 431, 90, 33), (targetPage + 1) + " / " + pages, centered);
        if (confirmDelete && Button(new Rect(721, 431, 80, 33), "Cancel"))
            confirmDelete = false;
        if (Button(new Rect(804, 431, 112, 33), confirmDelete ? "Confirm delete" : "Delete profile"))
        {
            if (!confirmDelete)
            {
                confirmDelete = true;
                return;
            }
            profileBook.Entries.RemoveAt(profileIndex);
            SelectProfile(Math.Min(profileIndex, profileBook.Entries.Count - 1));
            SaveProfiles();
            message = "Profile deleted.";
        }
        if (Button(new Rect(471, 478, 136, 32), "Save current options"))
            CaptureProfileSettings(profile);
        bool hasSettings = profile.Settings != null && profile.Settings.Saved;
        if (EnabledButton(new Rect(616, 478, 136, 32), "Apply saved options", false, hasSettings))
            ApplyProfileSettings(profile);
        GUI.Label(new Rect(764, 478, 150, 32), hasSettings ? "Options saved" : "No options saved", rightSmall);
    }

    private void OpenProfile(int index)
    {
        GUI.FocusControl(null);
        SelectProfile(index);
    }
}

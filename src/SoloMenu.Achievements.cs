using System;
using System.Linq;
using Steamworks;
using Steamworks.Data;
using UnityEngine;

public sealed partial class SoloMenu
{
    private const int AchievementPageSize = 7;
    private sealed class AchievementEntry
    {
        public Achievement Record;
        public string Name;
        public string Description;
        public bool Unlocked;
    }

    private AchievementEntry[] achievementCatalog = new AchievementEntry[0];
    private string achievementSearch = "";
    private string selectedAchievement = "";
    private int achievementPage;
    private bool lockedAchievementsOnly;
    private bool confirmUnlockAll;
    private float nextAchievementRead;
    private float achievementSaveDeadline;
    private int acceptedAchievements;
    private bool awaitingAchievementSave;

    private static bool CanReadAchievements()
    {
        return SteamClient.IsValid && SteamClient.AppId.Value == 1625450u;
    }

    private void RefreshAchievements()
    {
        if (!CanReadAchievements())
        {
            achievementCatalog = new AchievementEntry[0];
            return;
        }
        float time = Time.realtimeSinceStartup;
        if (time < nextAchievementRead)
            return;
        nextAchievementRead = time + 2f;
        achievementCatalog = SteamUserStats.Achievements.Select(achievement => new AchievementEntry
        {
            Record = achievement, Name = string.IsNullOrEmpty(achievement.Name) ? achievement.Identifier : achievement.Name,
            Description = achievement.Description, Unlocked = achievement.State
        }).OrderBy(entry => entry.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    private static bool AchievementMatches(string name, string description, string query)
    {
        return (name ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
            (description ?? "").IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private void UnlockAchievements(AchievementEntry[] entries)
    {
        if (!IsSoloGame() || !CanReadAchievements() || awaitingAchievementSave)
            return;
        acceptedAchievements = 0;
        foreach (AchievementEntry entry in entries)
            if (!entry.Record.State && entry.Record.Trigger(false))
                acceptedAchievements++;
        if (acceptedAchievements == 0)
        {
            message = "Steam did not accept a new unlock.";
            return;
        }

        SteamUserStats.OnUserStatsStored += OnAchievementStatsStored;
        awaitingAchievementSave = true;
        achievementSaveDeadline = Time.realtimeSinceStartup + 15f;
        message = "Waiting for Steam to save the unlocks...";
        if (!SteamUserStats.StoreStats())
            CompleteAchievementSave("Steam could not start saving the unlocks.");
    }

    private void OnAchievementStatsStored(Result result)
    {
        if (awaitingAchievementSave)
            CompleteAchievementSave(result == Result.OK
                ? "Steam saved " + acceptedAchievements + (acceptedAchievements == 1 ? " unlock." : " unlocks.")
                : "Steam save result: " + result + ".");
    }

    private void CompleteAchievementSave(string status)
    {
        SteamUserStats.OnUserStatsStored -= OnAchievementStatsStored;
        awaitingAchievementSave = false;
        nextAchievementRead = 0f;
        message = status;
    }

    private void DrawAchievements()
    {
        Heading("Achievements", "Browse Muck's Steam achievements. Unlocks write to the active Steam profile.");
        if (awaitingAchievementSave && Time.realtimeSinceStartup > achievementSaveDeadline)
            CompleteAchievementSave("Steam did not confirm saving. Check your Steam profile.");
        if (!CanReadAchievements())
        {
            Card(new Rect(218, 112, 714, 110), "Steam is unavailable");
            GUI.Label(new Rect(234, 162, 662, 32), "Launch Muck from Steam and wait for it to connect.", body);
            return;
        }
        RefreshAchievements();
        int unlocked = achievementCatalog.Count(entry => entry.Unlocked);
        GUI.Label(new Rect(218, 108, 431, 22), unlocked + " / " + achievementCatalog.Length + " unlocked", muted);
        string query = Field(new Rect(218, 137, 301, 36), achievementSearch, 64, "Achievement search", false);
        bool locked = Button(new Rect(531, 137, 122, 36), "Locked only", lockedAchievementsOnly)
            ? !lockedAchievementsOnly : lockedAchievementsOnly;
        if (query != achievementSearch || locked != lockedAchievementsOnly)
        {
            achievementSearch = query;
            lockedAchievementsOnly = locked;
            achievementPage = 0;
            selectedAchievement = "";
        }

        AchievementEntry[] matches = achievementCatalog.Where(entry => (!locked || !entry.Unlocked) &&
            AchievementMatches(entry.Name, entry.Description, query.Trim())).ToArray();
        if (!matches.Any(entry => entry.Record.Identifier == selectedAchievement))
            selectedAchievement = matches.Length > 0 ? matches[0].Record.Identifier : "";
        Paint(new Rect(218, 186, 435, 340), card, Panel);
        int pages = Math.Max(1, (matches.Length + AchievementPageSize - 1) / AchievementPageSize);
        achievementPage = Mathf.Clamp(achievementPage, 0, pages - 1);
        if (matches.Length == 0)
            GUI.Label(new Rect(232, 213, 406, 40), achievementCatalog.Length == 0 ? "Waiting for Steam stats..." : "No results.", centered);
        int first = achievementPage * AchievementPageSize;
        for (int i = first; i < Math.Min(first + AchievementPageSize, matches.Length); i++)
        {
            AchievementEntry entry = matches[i];
            Rect row = new Rect(232, 201 + (i - first) * 38, 407, 34);
            bool selected = entry.Record.Identifier == selectedAchievement;
            if (Button(row, "", selected))
                selectedAchievement = entry.Record.Identifier;
            GUI.Label(new Rect(row.x + 14, row.y, row.width - 105, row.height), entry.Name, selected ? navDark : navText);
            GUI.Label(new Rect(row.xMax - 86, row.y, 74, row.height), entry.Unlocked ? "Unlocked" : "Locked",
                selected ? navDarkRight : rightSmall);
        }
        if (EnabledButton(new Rect(232, 484, 100, 30), "Previous", false, achievementPage > 0))
            achievementPage--;
        if (EnabledButton(new Rect(537, 484, 102, 30), "Next", false, achievementPage + 1 < pages))
            achievementPage++;
        GUI.Label(new Rect(337, 484, 191, 30), (achievementPage + 1) + " / " + pages, centered);

        Card(new Rect(667, 112, 265, 414), "Selected achievement");
        AchievementEntry current = matches.FirstOrDefault(entry => entry.Record.Identifier == selectedAchievement);
        if (current != null)
        {
            GUI.Label(new Rect(683, 158, 232, 43), current.Name, itemTitle);
            GUI.Label(new Rect(683, 207, 232, 117), string.IsNullOrEmpty(current.Description) ?
                "Steam has no description for this achievement." : current.Description, wrappedSmall);
            if (EnabledButton(new Rect(683, 335, 233, 43), current.Unlocked ? "Unlocked" : "Unlock on Steam", true,
                !current.Unlocked && !awaitingAchievementSave, ActionArt.Favorite))
                UnlockAchievements(new[] { current });
        }
        if (EnabledButton(new Rect(683, 460, 233, 40), confirmUnlockAll ? "Confirm unlock all" : "Unlock all...",
            false, achievementCatalog.Length > unlocked && !awaitingAchievementSave))
        {
            if (confirmUnlockAll)
                UnlockAchievements(achievementCatalog);
            confirmUnlockAll = !confirmUnlockAll;
        }
        if (confirmUnlockAll && Button(new Rect(683, 413, 233, 33), "Cancel unlock all"))
            confirmUnlockAll = false;
    }
}

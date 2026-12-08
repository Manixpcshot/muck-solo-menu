using System;
using System.Linq;
using UnityEngine;

public sealed partial class SoloMenu
{
    private const int PageSize = 7;
    private static readonly string[] Tabs = { "Player", "Money", "Items", "Powerups", "Skin", "Supply kits", "Workshop", "Adventure", "Achievements", "Storage" };
    private static readonly float[] TabRows = { 106f, 141f, 192f, 227f, 262f, 297f, 347f, 382f, 417f, 452f };
    private static readonly int[] ItemPresets = { 1, 5, 10, 25 };
    private static readonly int[] MoneyPresets = { 1000, 10000, 99999, 1000000 };
    private int tab = 2;
    private int page;
    private int category;
    private int selectedId = -1;
    private string search = "";
    private string itemAmount = "1";
    private string coinAmount = "100";
    private string bulkAmount = "34";
    private bool batchPowerups;
    private bool filteredBatch;
    private bool batchTopUp;
    private const int WalletLimit = 999999999;
    private int walletCredits;
    private bool physicalCoins;
    private string message = "";

    private void OnGUI()
    {
        if (!open || !IsSoloGame())
            return;

        RefreshCatalog();
        InitTheme();
        SampleMotion();
        const float width = 956f;
        const float height = 601f;
        float scale = Mathf.Min(1.65f, (Screen.width - 26f) / width, (Screen.height - 26f) / height);
        float now = Time.realtimeSinceStartup;
        float entry = MotionProgress(entryStarted, EntryDuration, now, reduceMotion.Value);
        float x = Mathf.Round((Screen.width - width * scale) / 2f);
        float y = Mathf.Round((Screen.height - height * scale) / 2f);
        Matrix4x4 oldMatrix = GUI.matrix;
        Color oldColor = GUI.color;
        int oldDepth = GUI.depth;
        bool oldEnabled = GUI.enabled;
        try
        {
            GUI.depth = -100;
            GUI.color = Color.white;
            Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(.025f, .046f, .032f, .75f * entry));
            Matrix4x4 layout = Matrix4x4.TRS(new Vector3(x, y + scale * 17f * (1f - entry), 0),
                Quaternion.identity, new Vector3(scale, scale, 1));
            GUI.matrix = layout;
            GUI.color = new Color(1f, 1f, 1f, entry);
            GUI.enabled = oldEnabled && (entry > .80f || Event.current.type == EventType.Repaint);
            Paint(new Rect(0, 11, width, height), shell, new Color(.008f, .019f, .012f, .62f));
            Paint(new Rect(0, 0, width, height), shell, Line);
            Paint(new Rect(1, 1, width - 2, height - 2), shell, Background);
            Fill(new Rect(205, 20, 1, 560), Line);
            DrawSidebar();

            float tabProgress = MotionProgress(pageStarted, TabDuration, now, reduceMotion.Value);
            GUI.matrix = layout * Matrix4x4.Translate(new Vector3(11f * (1f - tabProgress), 0f, 0f));
            GUI.color = new Color(1f, 1f, 1f, entry * Mathf.Lerp(.55f, 1f, tabProgress));
            switch (tab)
            {
                case 0: DrawPlayer(); break;
                case 1: DrawMoney(); break;
                case 2: DrawCatalog(false); break;
                case 3: DrawCatalog(true); break;
                case 4: DrawSkin(); break;
                case 5: DrawKits(); break;
                case 6: DrawWorkshop(); break;
                case 7: DrawAdventure(); break;
                case 8: DrawAchievements(); break;
                case 9: DrawStorage(); break;
            }

            if (message.Length != 0)
            {
                float feedback = MotionProgress(feedbackStarted, FeedbackDuration, now, reduceMotion.Value);
                float top = 548f + (1f - feedback) * 7f;
                GUI.matrix = layout;
                GUI.color = new Color(1f, 1f, 1f, entry * feedback);
                Paint(new Rect(218, top, 714, 34), card, Raised);
                Fill(new Rect(230, top + 9f, 3, 15), Copper);
                GUI.Label(new Rect(245, top, 669, 34), message, body);
            }
        }
        finally
        {
            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
            GUI.depth = oldDepth;
            GUI.enabled = oldEnabled;
        }
    }

    private void DrawSidebar()
    {
        Paint(new Rect(8, 8, 184, 585), card, Sidebar);
        DrawMark();
        GUI.Label(new Rect(79, 24, 99, 26), "FIELD KIT", brand);
        GUI.Label(new Rect(80, 52, 99, 18), "MUCK  /  SOLO", small);
        Fill(new Rect(22, 81, 155, 1), Line);
        DrawSidebarGroup(86f, "PLAYER");
        DrawSidebarGroup(174f, "GEAR & SUPPLIES");
        DrawSidebarGroup(329f, "WORLD");
        float activeIndex = Mathf.Clamp(indicatorTab, 0f, TabRows.Length - 1f);
        int from = Mathf.FloorToInt(activeIndex);
        int to = Mathf.Min(from + 1, TabRows.Length - 1);
        float markerY = Mathf.Lerp(TabRows[from], TabRows[to], activeIndex - from);
        Fill(new Rect(17, markerY + 9f, 2, 16), Copper);
        for (int i = 0; i < Tabs.Length; i++)
        {
            Rect rect = new Rect(20, TabRows[i], 160, 31);
            bool current = i == tab;
            if (Button(rect, "", current) && !current)
                NavigateTab(i);
            Paint(new Rect(rect.x + 8, rect.y + 3, 29, 24), smallRound, current ? Hover : Panel);
            DrawTabArt(i, new Rect(rect.x + 10, rect.y + 3, 25, 25));
            GUI.Label(new Rect(rect.x + 46, rect.y, rect.width - 53, rect.height), Tabs[i], current ? navDark : navText);
        }
        DrawMotionSetting();
        GUI.Label(new Rect(23, 516, 153, 22), "v2.12.0", small);
        string close = menuInput != null && !pausedByMenu ? "Back to pause" : "Resume   F5 / Esc";
        if (Button(new Rect(20, 540, 160, 42), close))
            CloseMenu();
    }

    private void DrawSidebarGroup(float y, string label)
    {
        GUI.Label(new Rect(25, y, 150, 16), label, groupLabel);
    }

    private void NavigateTab(int destination)
    {
        tab = destination;
        page = 0;
        search = "";
        selectedId = -1;
        favoritesOnly = false;
        confirmDelete = false;
        confirmUnlockAll = false;
        message = "";
        GUI.FocusControl(null);
    }

    private void DrawPlayer()
    {
        Heading("Player", "Adjust survival, movement and the time of day.");
        Card(new Rect(218, 111, 347, 240), "Survival");
        health = Toggle(new Rect(234, 155, 315, 37), "God mode", "F6", health);
        stamina = Toggle(new Rect(234, 201, 315, 37), "Infinite stamina", "F7", stamina);
        hunger = Toggle(new Rect(234, 247, 315, 37), "Infinite food", "F8", hunger);
        noDrowning = Toggle(new Rect(234, 293, 315, 37), "No drowning damage", "", noDrowning);

        Card(new Rect(580, 111, 352, 240), "Movement");
        speed = DrawMultiplier(597, 157, "Speed", speed);
        jump = DrawMultiplier(597, 213, "Jump strength", jump);
        if (Button(new Rect(597, 270, 164, 31), "Reset movement", art: ActionArt.Reset))
            speed = jump = 1f;

        Card(new Rect(218, 366, 714, 163), "Quick actions");
        if (Button(new Rect(234, 411, 283, 39), "Refill player stats", true, art: ActionArt.Medkit) && HasLivingPlayer())
        {
            PlayerStatus player = PlayerStatus.Instance;
            player.hp = player.maxHp;
            player.shield = player.maxShield;
            player.stamina = player.maxStamina;
            player.hunger = player.maxHunger;
            message = "Player stats refilled.";
        }
        if (Button(new Rect(530, 411, 181, 39), "Set midday", art: ActionArt.Sun))
        {
            DayCycle.time = .25f;
            message = "Time set to midday.";
        }
        if (Button(new Rect(724, 411, 191, 39), "Set midnight", art: ActionArt.Moon))
        {
            keepDaylight = false;
            DayCycle.time = .75f;
            message = "Time set to midnight.";
        }
        keepDaylight = Toggle(new Rect(234, 465, 315, 38), "Keep daylight", "", keepDaylight, ActionArt.Sun);
        GUI.Label(new Rect(568, 466, 343, 36), "The day counter continues while the sun stays up.", small);
    }

    private float DrawMultiplier(float x, float y, string label, float value)
    {
        GUI.Label(new Rect(x, y, 178, 21), label, body);
        GUI.Label(new Rect(x + 254, y, 65, 21), value.ToString("0.0") + "x", rightAccent);
        return Mathf.Round(Slider(new Rect(x, y + 28, 318, 12), value, 1f, 4f) * 10f) / 10f;
    }

    private void DrawMoney()
    {
        Heading("Money", "Spend virtual credits or add real coin stacks to your bag.");
        InventoryUI inventory = ReadyInventory();
        InventoryItem coin = catalogSource == null ? null : catalogSource.GetItemByName("Coin");
        bool ready = inventory != null && coin != null;
        Card(new Rect(218, 110, 347, 277), "Spending balance");
        long balanceAmount = (long)walletCredits + (ready ? CountItem(inventory, coin) : 0);
        GUI.Label(new Rect(234, 161, 315, 61), freePurchases ? "∞" : balanceAmount.ToString("N0"), balance);
        if (physicalCoins)
            DrawSprite(new Rect(481, 164, 53, 53), ready ? coin.sprite : null);
        else
            DrawAtlasIcon(actionAtlas, (int)ActionArt.Wallet, new Rect(474, 155, 67, 67));
        GUI.Label(new Rect(234, 232, 315, 22), "Wallet: " + walletCredits.ToString("N0"), body);
        GUI.Label(new Rect(234, 258, 315, 22), "In bag: " + (ready ? CountItem(inventory, coin).ToString("N0") : "—"), body);
        freePurchases = Toggle(new Rect(234, 296, 315, 43), "Unlimited coins", "", freePurchases);
        GUI.Label(new Rect(234, 347, 315, 23), "Purchases leave your balance untouched.", small);

        Card(new Rect(580, 110, 352, 277), "Edit balance");
        if (Button(new Rect(596, 151, 155, 34), "Wallet", !physicalCoins, art: ActionArt.Wallet))
            physicalCoins = false;
        if (Button(new Rect(761, 151, 155, 34), "Coin stacks", physicalCoins))
            physicalCoins = true;
        int value = Quantity(new Rect(596, 198, 320, 38), ref coinAmount, "Coin amount", 0, WalletLimit, true);
        bool editable = physicalCoins ? ready : true;
        if (EnabledButton(new Rect(596, 249, 155, 41), "Add", true, editable && value > 0))
            EditBalance(inventory, coin, value, false);
        if (EnabledButton(new Rect(761, 249, 155, 41), "Set selected balance", false, editable && value >= 0))
            EditBalance(inventory, coin, value, true);
        if (value < 0)
            GUI.Label(new Rect(596, 302, 320, 22), "Enter a whole number.", warning);
        GUI.Label(new Rect(596, 347, 320, 23),
            physicalCoins ? "Coin stacks use inventory slots." : "Wallet credits use no inventory slots.", small);

        Card(new Rect(218, 405, 714, 115), "Quick add to wallet");
        for (int i = 0; i < MoneyPresets.Length; i++)
            if (Button(new Rect(234 + 172 * i, 456, 163, 42), "+" + MoneyPresets[i].ToString("N0"),
                MoneyPresets[i] == 99999, art: MoneyPresets[i] == 99999 ? ActionArt.Wallet : ActionArt.None, warm: true))
                ChangeWallet(MoneyPresets[i], false);
    }

    private void EditBalance(InventoryUI inventory, InventoryItem coin, int value, bool set)
    {
        if (physicalCoins)
            ChangeCoins(inventory, coin, value, set);
        else
            ChangeWallet(value, set);
    }

    private void ChangeWallet(int value, bool set)
    {
        walletCredits = set ? value : (int)Math.Min(WalletLimit, (long)walletCredits + value);
        message = "Wallet: " + walletCredits.ToString("N0") + " coins.";
    }

    private void DrawCatalog(bool isPowerup)
    {
        Heading(isPowerup ? "Powerups" : "Items",
            isPowerup ? "Choose a powerup to apply it immediately." : "Browse the game catalog and add items to your inventory.");
        GUI.Label(new Rect(218, 103, 319, 20), "Search by name or #ID", small);
        string query = Field(new Rect(218, 125, 259, 36), search, 64, "Catalog search", false);
        if (EnabledButton(new Rect(483, 125, 35, 36), "×", false, search.Length > 0))
        {
            query = "";
            GUI.FocusControl("Catalog search");
        }
        if (query != search)
        {
            search = query;
            page = 0;
            selectedId = -1;
        }
        if (Button(new Rect(528, 125, 125, 36), "Favorites", favoritesOnly, art: ActionArt.Favorite, warm: true))
        {
            favoritesOnly = !favoritesOnly;
            page = 0;
            selectedId = -1;
            message = "";
        }

        string categoryName = categories[category];
        if (!isPowerup)
        {
            GUI.Label(new Rect(667, 103, 263, 20), "Category", small);
            Paint(new Rect(667, 125, 265, 36), card, Panel);
            if (Button(new Rect(672, 128, 34, 30), "<"))
                MoveCategory(-1);
            if (Button(new Rect(893, 128, 34, 30), ">"))
                MoveCategory(1);
            GUI.Label(new Rect(709, 125, 180, 36), categories[category], centered);
            categoryName = categories[category];
        }

        if (isPowerup)
        {
            if (Button(new Rect(667, 125, 265, 36), batchPowerups ? "Back to single powerups" : "Batch grant",
                batchPowerups, art: ActionArt.Blueprint))
                batchPowerups = !batchPowerups;
            Powerup[] matches = powerups.Where(powerup => Matches(powerup.name, powerup.id) &&
                (!favoritesOnly || IsFavorite("powerup", powerup))).ToArray();
            DrawResults(matches, powerup => powerup.id,
                (powerup, row) => CatalogRow(row, powerup.sprite, powerup.name, powerup.tier.ToString(), powerup.id,
                    IsFavorite("powerup", powerup)),
                powerup => DrawSelection(null, powerup), batchPowerups ? (Action)(() => DrawBulkPowerups(matches)) : null);
        }
        else
        {
            InventoryItem[] matches = items.Where(item => (category == 0 || item.type.ToString() == categoryName) &&
                Matches(item.name, item.id) && (!favoritesOnly || IsFavorite("item", item))).ToArray();
            DrawResults(matches, item => item.id,
                (item, row) => CatalogRow(row, item.sprite, item.name, item.type.ToString(), item.id, IsFavorite("item", item)),
                item => DrawSelection(item, null));
        }
    }

    private void MoveCategory(int direction)
    {
        category = (category + categories.Length + direction) % categories.Length;
        page = 0;
        selectedId = -1;
    }

    private void DrawResults<T>(T[] matches, Func<T, int> id, Action<T, int> drawRow, Action<T> drawSelection, Action detail = null)
    {
        Paint(new Rect(218, 176, 435, 350), card, Panel);
        GUI.Label(new Rect(233, 181, 240, 26), "Catalog", section);
        GUI.Label(new Rect(458, 181, 178, 26), matches.Length + (matches.Length == 1 ? " result" : " results"), rightSmall);
        int pages = Math.Max(1, (matches.Length + PageSize - 1) / PageSize);
        page = Mathf.Clamp(page, 0, pages - 1);
        int start = page * PageSize;
        int end = Math.Min(start + PageSize, matches.Length);
        if (start < end && Array.FindIndex(matches, start, end - start, entry => id(entry) == selectedId) < 0)
            SelectEntry(id(matches[start]));
        for (int index = start; index < end; index++)
            drawRow(matches[index], index - start);
        if (matches.Length == 0)
            GUI.Label(new Rect(233, 250, 403, 35),
                favoritesOnly && search.Length == 0 ? "No favorites in this view." : "No matches. Try another name or ID.", centered);

        if (EnabledButton(new Rect(233, 482, 92, 30), "Previous", false, page > 0))
            page--;
        if (EnabledButton(new Rect(544, 482, 94, 30), "Next", false, page + 1 < pages))
            page++;
        GUI.Label(new Rect(328, 482, 212, 30), string.Format("Page {0} of {1}", page + 1, pages), centered);

        if (detail != null)
        {
            detail();
            return;
        }
        int selected = Array.FindIndex(matches, entry => id(entry) == selectedId);
        if (selected >= 0)
            drawSelection(matches[selected]);
        else
        {
            Card(new Rect(667, 176, 265, 350), "Selection");
            GUI.Label(new Rect(684, 221, 231, 30), "No selection", muted);
        }
    }

    private void DrawBulkPowerups(Powerup[] matches)
    {
        Card(new Rect(667, 176, 265, 350), "Batch powerups");
        if (Button(new Rect(683, 224, 110, 31), "All types", !filteredBatch))
            filteredBatch = false;
        if (Button(new Rect(804, 224, 112, 31), "Search results", filteredBatch))
            filteredBatch = true;
        Powerup[] scope = filteredBatch ? matches : powerups;
        GUI.Label(new Rect(683, 265, 230, 23), scope.Length + " types  /  Quantity per type", muted);
        int amount = Quantity(new Rect(683, 297, 233, 36), ref bulkAmount, "Per powerup", 1, 100, false);
        if (Button(new Rect(683, 342, 110, 30), "34 each", amount == 34))
        {
            bulkAmount = "34";
            GUI.FocusControl(null);
        }
        if (Button(new Rect(804, 342, 112, 30), "100 each", amount == 100))
        {
            bulkAmount = "100";
            GUI.FocusControl(null);
        }
        batchTopUp = Toggle(new Rect(683, 386, 233, 34), "Top up to target", "", batchTopUp);
        GUI.Label(new Rect(683, 432, 233, 21), batchTopUp ? "Keeps stacks already above the target." :
            (amount > 0 ? "Up to " + (scope.Length * amount).ToString("N0") + " added stacks." : "Enter a quantity from 1 to 100."), small);
        if (EnabledButton(new Rect(683, 465, 233, 42), batchTopUp ? "Top up selected types" : "Grant selected types",
            true, amount > 0 && scope.Length > 0 && PowerupInventory.Instance != null && PowerupUI.Instance != null))
            GrantPowerupGroup(scope, amount, batchTopUp);
    }

    private bool Matches(string name, int id)
    {
        string query = search.Trim();
        if (query.Length == 0)
            return true;
        int idQuery;
        if (int.TryParse(query.TrimStart('#'), out idQuery))
            return id == idQuery;
        return name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private void CatalogRow(int row, Sprite icon, string name, string type, int id, bool favorite)
    {
        Rect rect = new Rect(230, 209 + row * 38, 411, 35);
        if (Button(rect, ""))
            SelectEntry(id);
        if (selectedId == id)
        {
            Paint(rect, smallRound, Hover);
            Fill(new Rect(rect.x + 2, rect.y + 8, 3, 19), Accent);
        }
        DrawSprite(new Rect(rect.x + 8, rect.y + 5, 25, 25), icon);
        GUI.Label(new Rect(rect.x + 41, rect.y, 211, 35), name, body);
        if (favorite)
            DrawAtlasIcon(actionAtlas, (int)ActionArt.Favorite, new Rect(rect.x + 244, rect.y + 8, 19, 19));
        GUI.Label(new Rect(rect.x + 273, rect.y, 125, 35), type + "   #" + id, rightSmall);
    }

    private void SelectEntry(int id)
    {
        if (selectedId == id)
            return;
        selectedId = id;
        itemAmount = "1";
        message = "";
        if (GUI.GetNameOfFocusedControl() == "Item amount")
            GUI.FocusControl(null);
    }

    private void DrawSelection(InventoryItem item, Powerup powerup)
    {
        bool isItem = item != null;
        string name = isItem ? item.name : powerup.name;
        Sprite sprite = isItem ? item.sprite : powerup.sprite;
        InventoryUI inventory = ReadyInventory();
        int maximum = isItem ? 99999 : 100;
        int owned = isItem && inventory != null ? CountItem(inventory, item) : 0;
        string favoriteType = isItem ? "item" : "powerup";
        UnityEngine.Object entry = isItem ? (UnityEngine.Object)item : powerup;
        bool favorite = IsFavorite(favoriteType, entry);

        Paint(new Rect(667, 176, 265, 350), card, Panel);
        Fill(new Rect(685, 177, 80, 2), Copper);
        Paint(new Rect(683, 192, 58, 58), card, Raised);
        DrawSprite(new Rect(690, 199, 44, 44), sprite);
        GUI.Label(new Rect(751, 190, 126, 42), name, itemTitle);
        if (Button(new Rect(882, 196, 34, 30), favorite ? "" : "☆", favorite,
            art: favorite ? ActionArt.Favorite : ActionArt.None, warm: true))
            ToggleFavorite(favoriteType, entry);
        GUI.Label(new Rect(751, 231, 163, 20), isItem ? item.type + "  #" + item.id : powerup.tier + "  #" + powerup.id, small);
        Fill(new Rect(683, 265, 233, 1), Line);
        GUI.Label(new Rect(683, 277, 233, 23), "Quantity  /  Owned: " + (isItem ? owned : OwnedPowerup(powerup)), muted);
        int requested = Quantity(new Rect(683, 304, 233, 39), ref itemAmount, "Item amount", 1, maximum, false);

        for (int i = 0; i < ItemPresets.Length; i++)
            if (Button(new Rect(683 + i * 48, 355, 43, 30), ItemPresets[i].ToString(), requested == ItemPresets[i]))
                SetItemAmount(ItemPresets[i]);
        if (isItem && item.stackable && item.max > 1 &&
            Button(new Rect(875, 355, 41, 30), "Stack"))
            SetItemAmount(Math.Min(maximum, item.max));

        int available = isItem && inventory != null && requested > 0 ? RoomFor(inventory, item, requested) : 0;
        bool canAdd = requested > 0 && (isItem ? available > 0 : PowerupInventory.Instance != null && PowerupUI.Instance != null);
        string guidance = "";
        if (requested < 0)
            guidance = "Enter a quantity from 1 to " + maximum.ToString("N0") + ".";
        else if (isItem && inventory == null)
            guidance = "Inventory is unavailable.";
        else if (isItem && available == 0)
            guidance = "Inventory is full for this item.";
        else if (isItem && available < requested)
            guidance = available + " of " + requested + " fit in your inventory.";
        GUI.Label(new Rect(683, 397, 233, 22), guidance, warning);
        string action = isItem ? "Add to inventory" : "Apply powerup";
        if (EnabledButton(new Rect(683, 432, 233, 49), requested > 0 ? action + "  x" + requested : action, true, canAdd))
        {
            if (isItem)
                GiveItem(item, requested);
            else
                GivePowerup(powerup, requested);
        }
        if (isItem && ActiveProfile != null &&
            EnabledButton(new Rect(683, 488, 233, 28), "Set target in active kit", false, requested > 0, ActionArt.Blueprint))
            AddProfileItem(item, requested);
    }

    private void SetItemAmount(int amount)
    {
        itemAmount = amount.ToString();
        GUI.FocusControl(null);
    }

    private int Quantity(Rect rect, ref string amount, string field, int min, int max, bool wide)
    {
        int value = ParseQuantity(amount, min, max);
        float button = wide ? 52 : 42;
        if (EnabledButton(new Rect(rect.x, rect.y, button, rect.height), "−", false, value > min))
        {
            amount = (value - 1).ToString();
            GUI.FocusControl(null);
        }
        amount = Field(new Rect(rect.x + button + 6, rect.y, rect.width - 2 * button - 12, rect.height),
            amount, max.ToString().Length, field, true);
        value = ParseQuantity(amount, min, max);
        if (EnabledButton(new Rect(rect.xMax - button, rect.y, button, rect.height), "+", false, value < max))
        {
            amount = (value < min ? min : value + 1).ToString();
            GUI.FocusControl(null);
        }
        return ParseQuantity(amount, min, max);
    }

    private static int ParseQuantity(string text, int min, int max)
    {
        int value;
        return int.TryParse(text, out value) && value >= min && value <= max ? value : -1;
    }

    private void DrawSkin()
    {
        Heading("Skin", "Change the body and hair colors shown in your inventory preview.");
        Card(new Rect(218, 110, 714, 133), "Presets");
        for (int i = 0; i < SkinNames.Length; i++)
        {
            Rect rect = new Rect(234 + i * 114, 157, 105, 68);
            bool selected = skinEnabled && appliedBody == (Color)BodyPresets[i] && appliedHair == (Color)HairPresets[i];
            bool clicked = Button(rect, "", selected);
            Paint(new Rect(rect.x + 27, rect.y + 12, 31, 24), smallRound, BodyPresets[i]);
            Paint(new Rect(rect.x + 57, rect.y + 12, 22, 24), smallRound, HairPresets[i]);
            GUI.Label(new Rect(rect.x, rect.y + 38, rect.width, 22), SkinNames[i], centered);
            if (!clicked)
                continue;
            bodyColor = BodyPresets[i];
            hairColor = HairPresets[i];
            message = ApplySkin() ? "Applied: " + SkinNames[i] : "Character preview is unavailable.";
        }

        Card(new Rect(218, 257, 347, 205), "Body color");
        Card(new Rect(580, 257, 352, 205), "Hair color");
        bodyColor = DrawColor(234, 308, bodyColor);
        hairColor = DrawColor(596, 308, hairColor);
        if (Button(new Rect(218, 479, 225, 42), "Apply custom colors", true))
            message = ApplySkin() ? "Custom skin applied." : "Character preview is unavailable.";
        if (Button(new Rect(454, 479, 168, 42), "Restore default", art: ActionArt.Reset))
        {
            RestoreSkin();
            message = "Default skin restored.";
        }
    }

    private Color DrawColor(float x, float y, Color value)
    {
        Paint(new Rect(x, y, 62, 117), card, value);
        value.r = DrawChannel(x + 76, y + 6, "R", value.r, new Color(.89f, .47f, .39f));
        value.g = DrawChannel(x + 76, y + 44, "G", value.g, new Color(.53f, .73f, .39f));
        value.b = DrawChannel(x + 76, y + 82, "B", value.b, new Color(.44f, .64f, .87f));
        return value;
    }

    private float DrawChannel(float x, float y, string label, float value, Color tint)
    {
        GUI.Label(new Rect(x, y, 21, 20), label, small);
        value = Slider(new Rect(x + 24, y + 4, 179, 12), value, 0f, 1f, tint);
        GUI.Label(new Rect(x + 207, y, 32, 20), Mathf.RoundToInt(value * 255).ToString(), rightSmall);
        return value;
    }
}

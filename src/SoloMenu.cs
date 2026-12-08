using BepInEx;
using HarmonyLib;
using System;
using UnityEngine;

[BepInDependency("MuckSaveGame.MichMcb", BepInDependency.DependencyFlags.SoftDependency)]
[BepInPlugin(PluginId, "Muck Field Kit", "2.12.0")]
public sealed partial class SoloMenu : BaseUnityPlugin
{
    private const string PluginId = "local.muck.solomenu";
    private static SoloMenu instance;
    private Harmony harmony;
    private bool open;
    private bool health;
    private bool stamina;
    private bool hunger;
    private bool freePurchases;
    private bool keepDaylight;
    private bool noDrowning;
    private float speed = 1f;
    private float jump = 1f;
    private OtherInput menuInput;
    private CanvasGroup pauseCover;
    private bool pausedByMenu;
    private float previousTimeScale = 1f;
    private float previousPauseAlpha;
    private bool previousPauseRaycasts;
    private int closedFrame = -1;

    private void Awake()
    {
        instance = this;
        reduceMotion = Config.Bind("Interface", "ReduceMotion", false, "Disable menu animations.");
        LoadFavorites();
        LoadKitProfiles();
        ConnectWorldSaves();
        Application.wantsToQuit += SaveOnQuit;
        harmony = new Harmony(PluginId);
        harmony.PatchAll(typeof(SoloMenu));
        harmony.PatchAll(typeof(MenuInputPatch));
        harmony.PatchAll(typeof(FreeRepairsPatch));
        harmony.PatchAll(typeof(ProcessingPatch));
        harmony.PatchAll(typeof(AdventurePacePatch));
    }

    private void OnDestroy()
    {
        Application.wantsToQuit -= SaveOnQuit;
        if (awaitingAchievementSave)
            Steamworks.SteamUserStats.OnUserStatsStored -= OnAchievementStatsStored;
        CloseMenu();
        RestoreSkin();
        ResetFieldWorld();
        DestroyTheme();
        if (harmony != null)
            harmony.UnpatchSelf();
        instance = null;
    }

    private static bool IsSoloGame()
    {
        return GameManager.instance != null &&
            GameManager.state == GameManager.GameState.Playing &&
            GameManager.gameSettings != null &&
            GameManager.gameSettings.multiplayer == GameSettings.Multiplayer.Off &&
            LocalClient.serverOwner && LocalClient.instance != null &&
            GameManager.players.Count == 1 &&
            GameManager.players.ContainsKey(LocalClient.instance.myId);
    }

    private void Update()
    {
        if (!IsSoloGame())
        {
            CloseMenu();
            RestoreSkin();
            health = stamina = hunger = freePurchases = keepDaylight = noDrowning = false;
            easyCraft = freeBuild = freeRepair = shipSupplies = false;
            walletCredits = 0;
            speed = jump = 1f;
            gathering = actionSpeed = processingSpeed = 1f;
            if (fieldWorldActive)
                ResetFieldWorld();
            catalogSource = null;
            return;
        }

        fieldWorldActive = true;
        if (pendingWaypoints != null)
        {
            waypoints.AddRange(pendingWaypoints);
            pendingWaypoints = null;
        }
        SyncFieldMap();

        if (Input.GetKeyDown(KeyCode.F5))
        {
            if (open)
                CloseMenu();
            else
                OpenMenu();
        }
        else if (open && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseMenu();
            return;
        }

        if (!open)
            return;

        if (!HasLivingPlayer())
        {
            CloseMenu();
            return;
        }

        if (Input.GetKeyDown(KeyCode.F6))
            health = !health;
        if (Input.GetKeyDown(KeyCode.F7))
            stamina = !stamina;
        if (Input.GetKeyDown(KeyCode.F8))
            hunger = !hunger;
    }

    private void OpenMenu()
    {
        OtherInput input = OtherInput.Instance;
        if (input == null || input.pauseUi == null ||
            (input.paused && !input.pauseUi.activeInHierarchy) ||
            (!input.paused && (Cursor.lockState != CursorLockMode.Locked || input.OtherUiActive())) ||
            !HasLivingPlayer())
            return;

        menuInput = input;
        pausedByMenu = !input.paused;
        previousTimeScale = Time.timeScale;
        if (pausedByMenu)
            input.Pause();

        pauseCover = input.pauseUi.GetComponent<CanvasGroup>();
        if (pauseCover == null)
            pauseCover = input.pauseUi.AddComponent<CanvasGroup>();
        previousPauseAlpha = pauseCover.alpha;
        previousPauseRaycasts = pauseCover.blocksRaycasts;
        pauseCover.alpha = 0f;
        pauseCover.blocksRaycasts = false;
        message = "";
        open = true;
        StartInterfaceMotion();
    }

    private void CloseMenu()
    {
        if (!open)
            return;
        open = false;
        confirmDelete = false;
        confirmUnlockAll = false;
        closedFrame = Time.frameCount;
        if (pauseCover != null)
        {
            pauseCover.alpha = previousPauseAlpha;
            pauseCover.blocksRaycasts = previousPauseRaycasts;
        }
        if (pausedByMenu)
        {
            if (menuInput != null && menuInput.paused && IsSoloGame())
            {
                menuInput.Unpause();
                Time.timeScale = previousTimeScale;
            }
            else if (Time.timeScale == 0f)
            {
                // Scene changes can destroy the pause controller before the mod releases its pause.
                Time.timeScale = previousTimeScale;
            }
        }
        pausedByMenu = false;
        menuInput = null;
    }

    private static bool HasLivingPlayer()
    {
        return PlayerStatus.Instance != null && !PlayerStatus.Instance.IsPlayerDead();
    }

    private void LateUpdate()
    {
        PlayerStatus player = PlayerStatus.Instance;
        if (!(health || stamina || hunger) || !IsSoloGame() ||
            player == null || player.IsPlayerDead())
            return;

        if (health)
        {
            player.hp = player.maxHp;
            player.shield = player.maxShield;
        }
        if (stamina)
            player.stamina = player.maxStamina;
        if (hunger)
            player.hunger = player.maxHunger;
    }

    [HarmonyPatch(typeof(PlayerStatus), "HandleDamage")]
    [HarmonyPrefix]
    private static bool AllowDamage(PlayerStatus __instance, int damageTaken, int damageType)
    {
        return damageTaken <= 0 || instance == null || __instance != PlayerStatus.Instance ||
            !(instance.health || (instance.noDrowning && damageType == (int)PlayerStatus.DamageType.Drown)) ||
            !IsSoloGame();
    }

    [HarmonyPatch(typeof(DayCycle), "Update")]
    [HarmonyPrefix]
    private static void HoldDaylight()
    {
        if (instance != null && instance.keepDaylight && IsSoloGame())
            DayCycle.time = .25f;
    }

    [HarmonyPatch]
    private static class MenuInputPatch
    {
        private static System.Collections.Generic.IEnumerable<System.Reflection.MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(OtherInput), "Update");
            yield return AccessTools.Method(typeof(Hotbar), "Update");
            yield return AccessTools.Method(typeof(ChatBox), "Update");
        }

        private static bool Prefix()
        {
            // Let the menu consume Escape before the game can open its pause menu.
            return instance == null || (!instance.open && instance.closedFrame != Time.frameCount);
        }
    }

    [HarmonyPatch(typeof(PlayerMovement), "CheckInput")]
    [HarmonyPostfix]
    private static void AdjustSpeed(PlayerMovement __instance, ref float ___maxSpeed)
    {
        if (instance != null && instance.speed != 1f && __instance == PlayerMovement.Instance && IsSoloGame())
            ___maxSpeed *= instance.speed;
    }

    [HarmonyPatch(typeof(PowerupInventory), "GetJumpMultiplier")]
    [HarmonyPostfix]
    private static void AdjustJump(ref float __result)
    {
        if (instance != null && instance.jump != 1f && IsSoloGame())
            __result *= instance.jump;
    }

    [HarmonyPatch(typeof(InventoryUI), "GetMoney")]
    [HarmonyPostfix]
    private static void ShowFreePurchaseBalance(ref int __result)
    {
        if (instance != null && IsSoloGame())
            __result = instance.freePurchases ? int.MaxValue : (int)Math.Min(int.MaxValue, (long)__result + instance.walletCredits);
    }

    [HarmonyPatch(typeof(ExtraUI), "UpdateMoney")]
    [HarmonyPostfix]
    private static void ShowUnlimitedSymbol(ExtraUI __instance)
    {
        if (instance != null && instance.freePurchases && __instance.money != null && IsSoloGame())
            __instance.money.text = "∞";
    }

    [HarmonyPatch(typeof(InventoryUI), "UseMoney")]
    [HarmonyPrefix]
    private static bool ChargeForPurchase(InventoryUI __instance, int amount)
    {
        if (instance == null || !IsSoloGame())
            return true;
        if (amount <= 0 || instance.freePurchases)
            return false;
        if (__instance.cells == null)
            return true;

        InventoryItem coin = ItemManager.Instance == null ? null : ItemManager.Instance.GetItemByName("Coin");
        int fromBag = Math.Max(0, amount - instance.walletCredits);
        if (fromBag > 0 && coin == null)
            return instance.walletCredits == 0;
        if (fromBag > 0 && CountItem(__instance, coin) < fromBag)
            return false;

        instance.walletCredits -= amount - fromBag;
        if (fromBag > 0)
            RemoveFromInventory(__instance, coin, fromBag);
        return false;
    }
}

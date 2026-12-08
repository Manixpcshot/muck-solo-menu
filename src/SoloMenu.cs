using BepInEx;
using HarmonyLib;
using System;
using UnityEngine;

[BepInPlugin(PluginId, "Muck Field Kit", "2.2.0")]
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
    private float previousPauseAlpha;
    private bool previousPauseRaycasts;
    private int closedFrame = -1;

    private void Awake()
    {
        instance = this;
        LoadFavorites();
        harmony = new Harmony(PluginId);
        harmony.PatchAll(typeof(SoloMenu));
        harmony.PatchAll(typeof(MenuInputPatch));
    }

    private void OnDestroy()
    {
        CloseMenu();
        RestoreSkin();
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
            speed = jump = 1f;
            catalogSource = null;
            return;
        }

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
    }

    private void CloseMenu()
    {
        if (!open)
            return;
        open = false;
        closedFrame = Time.frameCount;
        if (pauseCover != null)
        {
            pauseCover.alpha = previousPauseAlpha;
            pauseCover.blocksRaycasts = previousPauseRaycasts;
        }
        if (pausedByMenu && menuInput != null && menuInput.paused && IsSoloGame())
            menuInput.Unpause();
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
        if (FreePurchasesEnabled())
            __result = Math.Max(__result, 1000000);
    }

    [HarmonyPatch(typeof(InventoryUI), "UseMoney")]
    [HarmonyPrefix]
    private static bool ChargeForPurchase()
    {
        return !FreePurchasesEnabled();
    }

    private static bool FreePurchasesEnabled()
    {
        return instance != null && instance.freePurchases && IsSoloGame();
    }
}

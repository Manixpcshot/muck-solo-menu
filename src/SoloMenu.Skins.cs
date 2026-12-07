using HarmonyLib;
using UnityEngine;

public sealed partial class SoloMenu
{
    private static readonly int ColorProperty = Shader.PropertyToID("_Color");
    private static readonly string[] SkinNames = { "Ocean", "Forest", "Ember", "Violet", "Snow", "Midnight" };
    private static readonly Color32[] BodyPresets =
    {
        new Color32(47, 150, 236, 255), new Color32(65, 155, 94, 255),
        new Color32(236, 86, 45, 255), new Color32(150, 80, 224, 255),
        new Color32(230, 240, 248, 255), new Color32(49, 53, 78, 255)
    };
    private static readonly Color32[] HairPresets =
    {
        new Color32(21, 51, 101, 255), new Color32(43, 82, 56, 255),
        new Color32(84, 36, 27, 255), new Color32(229, 179, 244, 255),
        new Color32(87, 136, 155, 255), new Color32(165, 192, 228, 255)
    };

    private SkinnedMeshRenderer previewSkin;
    private MaterialPropertyBlock originalBody;
    private MaterialPropertyBlock originalHair;
    private bool skinEnabled;
    private Color bodyColor = BodyPresets[0];
    private Color hairColor = HairPresets[0];
    private Color appliedBody;
    private Color appliedHair;

    private static SkinnedMeshRenderer FindSkinRenderer(Component model)
    {
        if (model == null)
            return null;
        foreach (SkinnedMeshRenderer renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            // Muck's avatar uses Hair, BodyMaterial, and an independent eyes material.
            if (materials.Length >= 3 && materials[0] != null && materials[1] != null &&
                materials[0].name == "Hair" && materials[1].name == "BodyMaterial")
                return renderer;
        }
        return null;
    }

    private static void SetSkinColors(SkinnedMeshRenderer renderer, Color body, Color hair)
    {
        var properties = new MaterialPropertyBlock();
        renderer.GetPropertyBlock(properties, 0);
        properties.SetColor(ColorProperty, hair);
        renderer.SetPropertyBlock(properties, 0);
        renderer.GetPropertyBlock(properties, 1);
        properties.SetColor(ColorProperty, body);
        renderer.SetPropertyBlock(properties, 1);
    }

    private bool ApplySkin()
    {
        if (previewSkin == null)
        {
            PreviewPlayer preview = PreviewPlayer.Instance;
            // The preview may not have run Awake before the inventory first opens.
            if (preview == null && InventoryUI.Instance != null && InventoryUI.Instance.transform.parent != null)
                preview = InventoryUI.Instance.transform.parent.GetComponentInChildren<PreviewPlayer>(true);
            previewSkin = FindSkinRenderer(preview);
            if (previewSkin == null)
                return false;
            originalHair = new MaterialPropertyBlock();
            originalBody = new MaterialPropertyBlock();
            previewSkin.GetPropertyBlock(originalHair, 0);
            previewSkin.GetPropertyBlock(originalBody, 1);
        }
        SetSkinColors(previewSkin, bodyColor, hairColor);
        appliedBody = bodyColor;
        appliedHair = hairColor;
        skinEnabled = true;
        return true;
    }

    private void RestoreSkin()
    {
        if (previewSkin != null)
        {
            previewSkin.SetPropertyBlock(originalHair, 0);
            previewSkin.SetPropertyBlock(originalBody, 1);
        }
        previewSkin = null;
        originalHair = null;
        originalBody = null;
        skinEnabled = false;
    }

    [HarmonyPatch(typeof(PlayerRagdoll), "SetRagdoll")]
    [HarmonyPostfix]
    private static void TintRagdoll(PlayerRagdoll __instance, int id)
    {
        if (instance == null || !instance.skinEnabled || !IsSoloGame() || id != LocalClient.instance.myId)
            return;
        SkinnedMeshRenderer renderer = FindSkinRenderer(__instance);
        if (renderer != null)
            SetSkinColors(renderer, instance.appliedBody, instance.appliedHair);
    }
}

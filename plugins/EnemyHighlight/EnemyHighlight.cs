// Enemy Highlight - BepInEx plugin for Shadowrun: Dragonfall Director's Cut (Unity 4.3, .NET 3.5).
//
// Vanilla behaviour (HUDManager.UpdateToHitLabels): every visible enemy already gets the
// enemy-coloured outline, but at HIGHLIGHT_INACTIVE_OPACITY (0.6) and with no x-ray fill
// unless the current weapon/ability can hit it. This postfix runs after that logic and
// forces every visible, living enemy to a strong outline plus fill (the fill shows through walls).
//
// Toggle in game with F6; Home = brighter (lighter) red, End = deeper red, live. Config: BepInEx/config/jarrod.enemyhighlight.cfg

using System.Collections;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

[BepInPlugin("jarrod.enemyhighlight", "Enemy Highlight", "1.0.0")]
public class EnemyHighlightPlugin : BaseUnityPlugin
{
    internal static ConfigEntry<bool> Enabled;
    internal static ConfigEntry<KeyCode> ToggleKey;
    internal static ConfigEntry<KeyCode> BrighterKey;
    internal static ConfigEntry<KeyCode> DarkerKey;
    internal static ConfigEntry<string> OutlineColorText;
    internal static Color OutlineColor = new Color(1f, 0.3f, 0.25f, 1f);
    internal static ConfigEntry<float> OutlineIntensity;
    internal static ConfigEntry<float> FillOpacity;
    internal static BepInEx.Logging.ManualLogSource Log;

    void Awake()
    {
        Log = Logger;
        Enabled = Config.Bind("General", "Enabled", true, "Highlight all visible enemies.");
        ToggleKey = Config.Bind("General", "ToggleKey", KeyCode.F6, "Key that toggles enemy highlighting on/off.");
        BrighterKey = Config.Bind("General", "BrighterKey", KeyCode.Home, "Key that makes the red brighter (lighter).");
        DarkerKey = Config.Bind("General", "DarkerKey", KeyCode.End, "Key that makes the red deeper.");
        OutlineColorText = Config.Bind("Style", "OutlineColor", "1, 0.3, 0.25", "Outline colour for enemies as R, G, B (0-1). Stored as text: Unity 4.3 lacks ColorUtility, so BepInEx cannot save a Color.");
        OutlineColor = ParseColor(OutlineColorText.Value);
        OutlineIntensity = Config.Bind("Style", "OutlineIntensity", 1.0f, "Outline strength. Vanilla is 0.6 for untargetable enemies, 1.0 for targetable ones.");
        FillOpacity = Config.Bind("Style", "FillOpacity", 0.75f, "Body fill strength (shows through walls). Vanilla x-ray is 0.6. 0 = vanilla (no forced fill).");

        Harmony.CreateAndPatchAll(typeof(UpdateToHitLabelsPatch), "jarrod.enemyhighlight");
        Log.LogInfo("Enemy Highlight loaded (toggle: " + ToggleKey.Value + ", enabled: " + Enabled.Value + ")");
    }

    static Color ParseColor(string text)
    {
        string[] parts = text.Split(',');
        if (parts.Length < 3) throw new System.FormatException("OutlineColor must be 'R, G, B': " + text);
        return new Color(float.Parse(parts[0].Trim()), float.Parse(parts[1].Trim()), float.Parse(parts[2].Trim()), 1f);
    }

    void Update()
    {
        bool changed = false;
        if (Input.GetKeyDown(ToggleKey.Value))
        {
            Enabled.Value = !Enabled.Value;
            Log.LogInfo("Enemy highlight " + (Enabled.Value ? "ON" : "OFF"));
            changed = true;
        }
        else if (Input.GetKeyDown(BrighterKey.Value) || Input.GetKeyDown(DarkerKey.Value))
        {
            // Red stays at full; raising green/blue together makes it a lighter, brighter red.
            float d = Input.GetKeyDown(BrighterKey.Value) ? 0.05f : -0.05f;
            float g = Mathf.Clamp(Mathf.Round((OutlineColor.g + d) * 100f) / 100f, 0f, 0.8f);
            float b = Mathf.Clamp(Mathf.Round((OutlineColor.b + d) * 100f) / 100f, 0f, 0.8f);
            OutlineColor = new Color(1f, g, b, 1f);
            OutlineColorText.Value = "1, " + g + ", " + b;
            Enabled.Value = true;
            Log.LogInfo("Enemy highlight colour " + OutlineColorText.Value);
            changed = true;
        }
        if (changed)
        {
            HUDManager hud = Object.FindObjectOfType(typeof(HUDManager)) as HUDManager;
            if (hud != null) hud.UpdateToHitLabels();
        }
    }
}

[HarmonyPatch(typeof(HUDManager), "UpdateToHitLabels")]
static class UpdateToHitLabelsPatch
{
    static readonly FieldInfo VisibleEntities = AccessTools.Field(typeof(HUDManager), "visibleEntities");

    static void Postfix(HUDManager __instance)
    {
        if (!EnemyHighlightPlugin.Enabled.Value) return;
        Player active = TurnDirector.ActivePlayer;
        if (active == null) return;
        IList list = VisibleEntities.GetValue(__instance) as IList;
        if (list == null) return;

        foreach (object o in list)
        {
            Player p = o as Player;
            if (p == null || p.thisBody == null || p.IsDead() || !active.IsPlayerEnemy(p)) continue;
            PlayerBody body = p.thisBody;
            body.SetHighlightIntensity(EnemyHighlightPlugin.OutlineIntensity.Value);
            if (EnemyHighlightPlugin.FillOpacity.Value > 0f)
            {
                body.SetFillDefault(EnemyHighlightPlugin.FillOpacity.Value);
                body.SetFillForced(true);
            }
            body.SetHighlightEnable(true);
            body.SetColorHighlight(EnemyHighlightPlugin.OutlineColor);
        }
    }
}

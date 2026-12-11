// Dialogue Font - BepInEx plugin for Shadowrun: Dragonfall Director's Cut (Unity 4.3, .NET 3.5, NGUI 2.x).
//
// The conversation text is ConversationAnchor.textLabel (a UILabel). In this NGUI version a label's
// glyph size is its transform.localScale, and UILabel.ProcessText wraps at mMaxLineWidth / localScale.x,
// so scaling the transform makes the text bigger while it still wraps at the same panel edge.
// The text sits in a scrollable UIDraggablePanel; ConversationManager.ResetTextPanel recomputes its bounds.
//
// Live hotkeys (tune mid-conversation, no restart): Insert = on/off, PageUp = bigger, PageDown = smaller,
// F4 = cycle through the game's larger bitmap fonts. NGUI 2.x fonts are fixed-size bitmaps, so scaling
// the 18px dialogue font blurs it; drawing with a font made at the target size keeps it sharp.
// Picking a font with F4 also sets Scale so the text is drawn at that font's native size (1:1 texels).
// (F7-F11 are game keys: fullscreen, resolution, quick load, debug dumps.)
// Also forces the screen resolution at startup (default 1920x1080 fullscreen), because the game
// does not keep its resolution across restarts.
// Config: BepInEx/config/jarrod.dialoguefont.cfg

using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

[BepInPlugin("jarrod.dialoguefont", "Dialogue Font", "1.0.0")]
public class DialogueFontPlugin : BaseUnityPlugin
{
    internal static ConfigEntry<bool> Enabled;
    internal static ConfigEntry<float> Scale;
    internal static ConfigEntry<float> Step;
    internal static ConfigEntry<KeyCode> ToggleKey;
    internal static ConfigEntry<KeyCode> BiggerKey;
    internal static ConfigEntry<KeyCode> SmallerKey;
    internal static ConfigEntry<string> FontName;
    internal static ConfigEntry<KeyCode> FontKey;
    internal static ConfigEntry<bool> ForceResolution;
    internal static ConfigEntry<int> ResWidth;
    internal static ConfigEntry<int> ResHeight;
    internal static ConfigEntry<bool> ResFullscreen;
    internal static BepInEx.Logging.ManualLogSource Log;

    // The live conversation manager, captured when it shows a node.
    internal static ConversationManager Current;
    // Original (vanilla) localScale per label instance, so repeated applies never compound.
    static readonly Dictionary<int, Vector3> BaseScales = new Dictionary<int, Vector3>();
    // Original font per label instance.
    static readonly Dictionary<int, UIFont> BaseFonts = new Dictionary<int, UIFont>();
    // Base font first, then every loaded UIFont larger than it, smallest first. Built on first use.
    static List<UIFont> Candidates;

    static readonly FieldInfo AnchorField = AccessTools.Field(typeof(ConversationManager), "thisAnchor");
    static readonly MethodInfo ResetTextPanelMethod = AccessTools.Method(typeof(ConversationManager), "ResetTextPanel", null, null);

    void Awake()
    {
        Log = Logger;
        Enabled = Config.Bind("General", "Enabled", true, "Enlarge conversation text.");
        Scale = Config.Bind("General", "Scale", 1.5f, "Text size multiplier (1 = vanilla).");
        Step = Config.Bind("General", "Step", 0.1f, "How much each bigger/smaller key press changes Scale.");
        ToggleKey = Config.Bind("Keys", "ToggleKey", KeyCode.Insert, "Toggle enlarged text on/off.");
        BiggerKey = Config.Bind("Keys", "BiggerKey", KeyCode.PageUp, "Make text bigger.");
        SmallerKey = Config.Bind("Keys", "SmallerKey", KeyCode.PageDown, "Make text smaller.");
        FontName = Config.Bind("Font", "FontName", "", "Name of a game UIFont to draw dialogue with (empty = the game's own font). F4 cycles through the options; the log lists them.");
        FontKey = Config.Bind("Keys", "FontKey", KeyCode.F4, "Cycle through the game's larger fonts.");
        ForceResolution = Config.Bind("Resolution", "ForceResolution", true, "Set the resolution below at startup (the game forgets it between restarts).");
        ResWidth = Config.Bind("Resolution", "Width", 1920, "Startup width in pixels.");
        ResHeight = Config.Bind("Resolution", "Height", 1080, "Startup height in pixels.");
        ResFullscreen = Config.Bind("Resolution", "Fullscreen", true, "Startup in fullscreen.");

        if (AnchorField == null) throw new System.MissingFieldException("ConversationManager.thisAnchor");
        if (ResetTextPanelMethod == null) throw new System.MissingMethodException("ConversationManager.ResetTextPanel");

        Harmony.CreateAndPatchAll(typeof(ShowNodeTextPatch), "jarrod.dialoguefont");
        if (ForceResolution.Value) StartCoroutine(EnforceResolution());
        Log.LogInfo("Dialogue Font loaded (scale " + Scale.Value + ", enabled " + Enabled.Value + ")");
    }

    void Update()
    {
        bool changed = false;
        if (Input.GetKeyDown(ToggleKey.Value))
        {
            Enabled.Value = !Enabled.Value;
            changed = true;
        }
        else if (Input.GetKeyDown(BiggerKey.Value))
        {
            Scale.Value = Mathf.Min(4f, Round(Scale.Value + Step.Value));
            Enabled.Value = true;
            changed = true;
        }
        else if (Input.GetKeyDown(SmallerKey.Value))
        {
            Scale.Value = Mathf.Max(0.5f, Round(Scale.Value - Step.Value));
            Enabled.Value = true;
            changed = true;
        }

        else if (Input.GetKeyDown(FontKey.Value) && Current != null)
        {
            CycleFont(Current);
            Enabled.Value = true;
            changed = true;
        }

        if (changed) Log.LogInfo("Dialogue text " + (Enabled.Value ? "ON" : "OFF") + ", scale " + Scale.Value);

        // Re-check every frame: catches hotkeys, a freshly instantiated anchor, or the game resetting the label.
        if (Current != null) Apply(Current, changed);
    }

    // The game applies its own stored resolution during startup, so apply ours after that, then
    // re-check a few times over the first ~30 seconds in case the game re-applies its own later.
    IEnumerator EnforceResolution()
    {
        int w = ResWidth.Value, h = ResHeight.Value;
        bool fs = ResFullscreen.Value;
        yield return new WaitForSeconds(2f);
        for (int i = 0; i < 6; i++)
        {
            if (Screen.width != w || Screen.height != h || Screen.fullScreen != fs)
            {
                Log.LogInfo("Resolution " + Screen.width + "x" + Screen.height + (Screen.fullScreen ? " fullscreen" : " windowed")
                    + " -> setting " + w + "x" + h + (fs ? " fullscreen" : " windowed"));
                Screen.SetResolution(w, h, fs);
            }
            yield return new WaitForSeconds(5f);
        }
        Log.LogInfo("Resolution check done: " + Screen.width + "x" + Screen.height + (Screen.fullScreen ? " fullscreen" : " windowed"));
    }

    static UIFont LabelBaseFont(ConversationManager mgr)
    {
        ConversationAnchor anchor = AnchorField.GetValue(mgr) as ConversationAnchor;
        if (anchor == null || anchor.textLabel == null) return null;
        UIFont f;
        if (BaseFonts.TryGetValue(anchor.textLabel.GetInstanceID(), out f)) return f;
        return anchor.textLabel.font;
    }

    static void BuildCandidates(UIFont baseFont)
    {
        Candidates = new List<UIFont>();
        Candidates.Add(baseFont);
        List<UIFont> bigger = new List<UIFont>();
        Object[] all = Resources.FindObjectsOfTypeAll(typeof(UIFont));
        Log.LogInfo("Loaded UIFonts (" + all.Length + "), base font '" + baseFont.name + "' size " + baseFont.size + ":");
        foreach (Object o in all)
        {
            UIFont f = o as UIFont;
            if (f == null) continue;
            Texture tex = f.texture;
            Log.LogInfo("  font '" + f.name + "' size " + f.size
                + (f.replacement != null ? " -> replacement '" + f.replacement.name + "'" : "")
                + (tex != null ? ", texture '" + tex.name + "' " + tex.width + "x" + tex.height : ""));
            if (f != baseFont && f.replacement == null && f.size > baseFont.size) bigger.Add(f);
        }
        bigger.Sort(delegate(UIFont a, UIFont b) { return a.size.CompareTo(b.size); });
        Candidates.AddRange(bigger);
    }

    static void CycleFont(ConversationManager mgr)
    {
        UIFont baseFont = LabelBaseFont(mgr);
        if (baseFont == null) return;
        if (Candidates == null) BuildCandidates(baseFont);
        int idx = 0;
        for (int i = 0; i < Candidates.Count; i++)
            if (Candidates[i].name == FontName.Value) idx = i;
        if (FontName.Value == "") idx = 0;
        idx = (idx + 1) % Candidates.Count;
        UIFont next = Candidates[idx];
        FontName.Value = idx == 0 ? "" : next.name;
        // Draw at the font's native pixel size so its bitmap is not stretched.
        Scale.Value = Round((float)next.size / baseFont.size);
        Log.LogInfo("Dialogue font " + (idx + 1) + "/" + Candidates.Count + ": '" + next.name + "' size " + next.size + " (scale " + Scale.Value + ")");
    }

    static UIFont WantedFont(UIFont baseFont)
    {
        if (!Enabled.Value || FontName.Value == "") return baseFont;
        if (Candidates == null) BuildCandidates(baseFont);
        foreach (UIFont f in Candidates)
            if (f.name == FontName.Value) return f;
        return baseFont;
    }

    static float Round(float v)
    {
        return Mathf.Round(v * 100f) / 100f;
    }

    internal static void Apply(ConversationManager mgr, bool report)
    {
        ConversationAnchor anchor = AnchorField.GetValue(mgr) as ConversationAnchor;
        if (anchor == null) return;
        UILabel label = anchor.textLabel;
        if (label == null) return;

        Transform t = label.transform;
        int id = label.GetInstanceID();
        Vector3 baseScale;
        if (!BaseScales.TryGetValue(id, out baseScale))
        {
            baseScale = t.localScale;
            BaseScales[id] = baseScale;
            Log.LogInfo("Captured dialogue label base scale " + baseScale + ", maxLineWidth " + label.lineWidth);
        }

        UIFont baseFont;
        if (!BaseFonts.TryGetValue(id, out baseFont))
        {
            baseFont = label.font;
            BaseFonts[id] = baseFont;
        }
        UIFont wantFont = WantedFont(baseFont);
        bool fontChanged = false;
        if (label.font != wantFont)
        {
            label.font = wantFont;
            fontChanged = true;
        }

        float s = Enabled.Value ? Scale.Value : 1f;
        Vector3 want = new Vector3(baseScale.x * s, baseScale.y * s, baseScale.z);
        if (t.localScale != want || fontChanged)
        {
            t.localScale = want;
            label.MarkAsChanged();
            ResetTextPanelMethod.Invoke(mgr, null);
            report = true;
        }

        if (report) LogLayout(anchor, label);
    }

    static void LogLayout(ConversationAnchor anchor, UILabel label)
    {
        Vector3 sc = label.transform.localScale;
        Vector2 rel = label.relativeSize;
        float textH = rel.y * sc.y;
        string clip = "?";
        float clipH = 0f;
        if (anchor.textDragContentsPanel != null)
        {
            Vector4 cr = anchor.textDragContentsPanel.clipRange;
            clip = cr.z + "x" + cr.w;
            clipH = cr.w;
        }
        Log.LogInfo("Layout: font '" + (label.font != null ? label.font.name + "' size " + label.font.size : "?'") + ", label scale " + sc.x + ", text " + (rel.x * sc.x) + "x" + textH
            + "px, wrap " + label.lineWidth + "px, panel clip " + clip
            + (clipH > 0f && textH > clipH ? "  (OVERFLOWS - scrolls)" : ""));
    }
}

[HarmonyPatch(typeof(ConversationManager), "ShowNodeText")]
static class ShowNodeTextPatch
{
    static void Postfix(ConversationManager __instance)
    {
        DialogueFontPlugin.Current = __instance;
        DialogueFontPlugin.Apply(__instance, false);
    }
}

using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem.UI;

// Builds the HUD / level-up / game-over Canvas (uGUI + TextMeshPro) in SampleScene.
// unity command script run --file AgentScripts/BuildUI.cs --entry BuildUI.All
public static class BuildUI
{
    const string G = "Assets/GameAssets/UI/GameUI/";
    const string P = "Assets/GameAssets/UI/FromPackage/";
    static TMP_FontAsset display, mono;

    static Sprite Spr(string path) { var s = AssetDatabase.LoadAssetAtPath<Sprite>(path); if (!s) Debug.LogError("missing sprite " + path); return s; }

    static RectTransform Rt(string name, Transform parent, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = aMin; r.anchorMax = aMax; r.pivot = pivot; r.anchoredPosition = pos; r.sizeDelta = size;
        return r;
    }

    static RectTransform Stretch(string name, Transform parent, float l = 0, float b = 0, float r = 0, float t = 0)
    {
        var rt = Rt(name, parent, Vector2.zero, Vector2.one, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
        return rt;
    }

    static UnityEngine.UI.Image Img(RectTransform rt, Sprite s, Color c, bool raycast = false)
    {
        var i = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
        i.sprite = s; i.color = c; i.raycastTarget = raycast; i.preserveAspect = false;
        return i;
    }

    static TextMeshProUGUI Txt(string name, Transform parent, string text, TMP_FontAsset font, float size, Color col, TextAlignmentOptions align,
                               Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 sz, bool wrap = false)
    {
        var rt = Rt(name, parent, aMin, aMax, pivot, pos, sz);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font; t.fontSize = size; t.color = col; t.alignment = align; t.text = text; t.raycastTarget = false;
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = Mathf.Max(12f, size * 0.35f);
        return t;
    }

    static readonly Vector2 C = new Vector2(.5f, .5f);
    static readonly Color Light = new Color(0.86f, 1f, 0.74f);
    static readonly Color Green = new Color(0.56f, 1f, 0.42f);

    // bar = frame (border + dark interior) with a fill that has the frame's exact outline, inset a few pixels; returns the fill
    const float BarAspect = 1370f / 158f;
    static UnityEngine.UI.Image Bar(Transform parent, Vector2 pos, float width, Vector2 anchor, Vector2 pivot, Color fill)
    {
        var size = new Vector2(width, width / BarAspect);
        var root = Rt("Bar", parent, anchor, anchor, pivot, pos, size);
        Img(Stretch("Frame", root), Spr(G + "bar_frame.png"), Color.white);
        const float inset = 4f;
        var f = Img(Stretch("Fill", root, inset * 1.6f, inset, inset * 1.6f, inset), Spr(G + "bar_fill_shape.png"), fill);
        f.type = UnityEngine.UI.Image.Type.Filled; f.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal; f.fillOrigin = 0; f.fillAmount = 1f;
        return f;
    }

    public static string All()
    {
        display = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/GameAssets/UI/Fonts/Open24 SDF.asset");
        mono = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/GameAssets/UI/Fonts/SaxMono SDF.asset");
        if (!display || !mono) return "fonts missing - run ImportUI first";

        EditorSceneManager.SaveOpenScenes();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Main.unity", OpenSceneMode.Single);
        foreach (var n in new[] { "HUD", "EventSystem" }) { var old = GameObject.Find(n); if (old) Object.DestroyImmediate(old); }

        // ---- canvas ----
        var canvasGo = new GameObject("HUD", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
        var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
        var scaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
        scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; scaler.matchWidthOrHeight = 0.5f;
        var ui = canvasGo.AddComponent<GameUI>();
        var root = (RectTransform)canvasGo.transform;

        // ---- XP bar (top centre); level + gear count sit inside the bar ----
        var xp = Rt("XpBar", root, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -26), new Vector2(560, 560f / (1370f / 158f)));
        ui.xpFill = Bar(xp, Vector2.zero, 560f, C, C, new Color(0.62f, 1f, 0.35f));
        ui.levelText = Txt("LevelText", xp, "LV 1", display, 44, Color.white, TextAlignmentOptions.MidlineLeft, new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(0, .5f), new Vector2(40, 0), new Vector2(200, 52));
        ui.gearsText = Txt("GearsText", xp, "0 / 5", display, 38, Color.white, TextAlignmentOptions.MidlineRight, new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(1, .5f), new Vector2(-40, 0), new Vector2(200, 52));

        // ---- health panel (top left) ----
        var hp = Rt("HealthPanel", root, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(34, -30), new Vector2(560, 120));
        Txt("HullLabel", hp, "HULL", mono, 28, new Color(0.62f, 0.9f, 0.5f), TextAlignmentOptions.BottomLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, 0), new Vector2(160, 34));
        ui.healthFill = Bar(hp, new Vector2(0, -36), 540f, new Vector2(0, 1), new Vector2(0, 1), Green);
        ui.healthText = Txt("HealthText", ui.healthFill.transform.parent, "200 / 200", display, 40, Color.white, TextAlignmentOptions.Midline, C, C, C, Vector2.zero, new Vector2(400, 50));

        // ---- stats panel (top right) ----
        var st = Rt("StatsPanel", root, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-30, -26), new Vector2(410, 160));
        var sbg = Img(Stretch("Background", st), Spr(G + "panel_square.png"), new Color(1, 1, 1, 0.96f)); sbg.type = UnityEngine.UI.Image.Type.Sliced;
        Txt("KillsLabel", st, "KILLS", mono, 30, new Color(0.7f, 0.95f, 0.55f), TextAlignmentOptions.MidlineLeft, C, C, C, new Vector2(-92, 34), new Vector2(140, 44));
        ui.killsText = Txt("KillsValue", st, "0", display, 62, Color.white, TextAlignmentOptions.MidlineRight, C, C, C, new Vector2(66, 34), new Vector2(150, 60));
        Txt("TimeLabel", st, "TIME", mono, 30, new Color(0.7f, 0.95f, 0.55f), TextAlignmentOptions.MidlineLeft, C, C, C, new Vector2(-92, -30), new Vector2(140, 44));
        ui.timeText = Txt("TimeValue", st, "0:00", display, 62, Color.white, TextAlignmentOptions.MidlineRight, C, C, C, new Vector2(66, -30), new Vector2(150, 60));

        // ---- level-up overlay ----
        var lu = Stretch("LevelUp", root);
        Img(lu, null, new Color(0.02f, 0.05f, 0.02f, 0.78f), true);
        Txt("Title", lu, "LEVEL UP", display, 170, Green, TextAlignmentOptions.Center, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -90), new Vector2(1200, 190));
        Txt("Hint", lu, "CHOOSE AN UPGRADE  -  CLICK OR PRESS  1  /  2  /  3", mono, 32, Light, TextAlignmentOptions.Center, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -285), new Vector2(1400, 50));
        ui.levelUpRoot = lu.gameObject;
        ui.cards = new GameUI.Card[3];
        string[] cardSprites = { "panel_card_a.png", "panel_card_a.png", "panel_card_a.png" };
        for (int i = 0; i < 3; i++)
        {
            var card = Rt("Card" + (i + 1), lu, C, C, C, new Vector2((i - 1) * 470, -70), new Vector2(400, 480));
            var img = Img(card, Spr(G + cardSprites[i]), new Color(0.88f, 0.88f, 0.88f), true);
            var btn = card.gameObject.AddComponent<UnityEngine.UI.Button>(); btn.targetGraphic = img;
            var cb = btn.colors; cb.normalColor = new Color(0.88f, 0.88f, 0.88f); cb.highlightedColor = Color.white; cb.pressedColor = new Color(0.65f, 0.65f, 0.65f); cb.selectedColor = cb.normalColor; cb.fadeDuration = 0.08f; btn.colors = cb;
            var c = new GameUI.Card { root = card.gameObject, button = btn };
            c.number = Txt("Number", card, (i + 1).ToString(), display, 70, Green, TextAlignmentOptions.TopLeft, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(64, -20), new Vector2(100, 84));
            c.title = Txt("Title", card, "UPGRADE", mono, 40, Color.white, TextAlignmentOptions.Center, C, C, C, new Vector2(18, 78), new Vector2(320, 120), true);
            c.desc = Txt("Desc", card, "description", mono, 26, new Color(0.78f, 0.95f, 0.66f), TextAlignmentOptions.Top, C, C, new Vector2(.5f, 1), new Vector2(12, 24), new Vector2(296, 150), true);
            c.level = Txt("Level", card, "LEVEL 1 / 5", display, 44, Green, TextAlignmentOptions.Center, C, C, C, new Vector2(18, -112), new Vector2(300, 50));
            ui.cards[i] = c;
        }

        // ---- game over ----
        var go = Stretch("GameOver", root);
        Img(go, null, new Color(0.02f, 0.04f, 0.02f, 0.72f), true);
        Img(Rt("Banner", go, C, C, C, new Vector2(0, 40), new Vector2(1150, 430)), Spr(G + "banner.png"), Color.white);
        ui.overTitle = Txt("Title", go, "DESTROYED", display, 170, new Color(1f, 0.42f, 0.34f), TextAlignmentOptions.Center, C, C, C, new Vector2(0, 90), new Vector2(1000, 190));
        ui.overStats = Txt("Stats", go, "LEVEL 1     KILLS 0     TIME 0:00", mono, 36, Light, TextAlignmentOptions.Center, C, C, C, new Vector2(0, -50), new Vector2(1000, 60));
        var rb = Rt("RestartButton", go, C, C, C, new Vector2(0, -285), new Vector2(460, 140));
        var rimg = Img(rb, Spr(G + "button_a.png"), new Color(0.88f, 0.88f, 0.88f), true);
        ui.restartButton = rb.gameObject.AddComponent<UnityEngine.UI.Button>(); ui.restartButton.targetGraphic = rimg;
        var rc = ui.restartButton.colors; rc.normalColor = new Color(0.88f, 0.88f, 0.88f); rc.highlightedColor = Color.white; rc.pressedColor = new Color(0.65f, 0.65f, 0.65f); rc.selectedColor = rc.normalColor; ui.restartButton.colors = rc;
        Txt("Label", rb, "RESTART  [R]", display, 62, Color.white, TextAlignmentOptions.Center, C, C, C, new Vector2(-12, 4), new Vector2(380, 80));
        ui.gameOverRoot = go.gameObject;
        lu.gameObject.SetActive(false); go.gameObject.SetActive(false);

        // ---- event system for the new Input System ----
        var es = new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(InputSystemUIInputModule));
        es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

        EditorUtility.SetDirty(ui);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return "HUD built";
    }
}

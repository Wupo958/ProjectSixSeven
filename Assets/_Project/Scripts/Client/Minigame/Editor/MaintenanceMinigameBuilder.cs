using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
 
public static class MaintenanceMinigameBuilder
{
    private static Sprite s_panelSprite;
    private static Sprite s_circleSprite;
 
    [MenuItem("Tools/PCCMT/Create Maintenance Minigame UIs")]
    private static void Build()
    {
        MinigameHost host = Object.FindFirstObjectByType<MinigameHost>(FindObjectsInactive.Include);
        if (host == null)
        {
            EditorUtility.DisplayDialog("Minigame UIs",
                "No MinigameHost found. Open the gameplay scene that has your minigames (ProcGenTest) and try again.", "OK");
            return;
        }
        if (host.GetComponentInParent<Canvas>(true) == null)
        {
            EditorUtility.DisplayDialog("Minigame UIs", "The MinigameHost is not inside a Canvas, so the UIs would be invisible.", "OK");
            return;
        }
 
        s_panelSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        s_circleSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
 
        var created = new List<MinigameBase>();
        var skipped = new List<string>();
 
        Create(host, "RhythmMinigame", BuildRhythm, created, skipped);
        Create(host, "TimingHoldMinigame", BuildTimingHold, created, skipped);
        Create(host, "PendulumMinigame", BuildPendulum, created, skipped);
        Create(host, "AlignMinigame", BuildAlign, created, skipped);
        Create(host, "ReloadMinigame", BuildReload, created, skipped);
        Create(host, "CurrentMinigame", BuildCurrent, created, skipped);
        Create(host, "CircuitBreakerMinigame", BuildBreaker, created, skipped);
        Create(host, "WiresMinigame", BuildWires, created, skipped);
 
        AddToHost(host, created);
        EditorSceneManager.MarkSceneDirty(host.gameObject.scene);
 
        string message = $"Created {created.Count} minigame UI(s) under \"{host.name}\".";
        if (skipped.Count > 0) message += $"\nAlready there (skipped): {string.Join(", ", skipped)}.";
        EditorUtility.DisplayDialog("Minigame UIs", message + "\n\nSave the scene (Ctrl+S).", "OK");
    }
 
    private static void Create(MinigameHost host, string name, System.Func<Transform, string, MinigameBase> build,
                               List<MinigameBase> created, List<string> skipped)
    {
        if (host.transform.Find(name) != null) { skipped.Add(name); return; }
 
        MinigameBase game = build(host.transform, name);
        game.gameObject.SetActive(false);  
        created.Add(game);
    }
 
    // ----- the five minigames --------------------------------------------------------
 
    private static MinigameBase BuildRhythm(Transform parent, string name)
    {
        RectTransform panel = Panel(parent, name, new Vector2(520, 240));
        TMP_Text label = Label(panel);
        Image lamp = Element(panel, "Lamp", s_circleSprite, new Color(0.25f, 0.25f, 0.25f), new Vector2(80, 80), new Vector2(0, -45));
 
        var game = panel.gameObject.AddComponent<RhythmMinigame>();
        Wire(game, (int)MinigameType.Rhythm, ("_label", label), ("_lamp", lamp));
        return game;
    }
 
    private static MinigameBase BuildTimingHold(Transform parent, string name)
    {
        RectTransform panel = Panel(parent, name, new Vector2(520, 240));
        TMP_Text label = Label(panel);
        Image lamp = Element(panel, "Lamp", s_circleSprite, new Color(0.25f, 0.25f, 0.25f), new Vector2(80, 80), new Vector2(0, -45));
 
        var game = panel.gameObject.AddComponent<TimingHoldMinigame>();
        Wire(game, (int)MinigameType.TimingHold, ("_label", label), ("_lamp", lamp));
        return game;
    }
 
    private static MinigameBase BuildPendulum(Transform parent, string name)
    {
        RectTransform panel = Panel(parent, name, new Vector2(560, 220));
        TMP_Text label = Label(panel);
 
        Image track = Element(panel, "Track", s_panelSprite, new Color(1f, 1f, 1f, 0.15f), new Vector2(480, 28), new Vector2(0, -50), Image.Type.Sliced);
        Image zone = Element(track.transform, "Zone", s_panelSprite, new Color(0.3f, 0.9f, 0.4f, 0.5f), new Vector2(140, 28), Vector2.zero, Image.Type.Sliced);
        Image marker = Element(track.transform, "Marker", s_panelSprite, Color.white, new Vector2(12, 44), Vector2.zero, Image.Type.Sliced);
 
        var game = panel.gameObject.AddComponent<PendulumMinigame>();
        Wire(game, (int)MinigameType.Pendulum,
             ("_label", label), ("_track", track.rectTransform), ("_zone", zone.rectTransform),
             ("_marker", marker.rectTransform), ("_markerImage", marker));
        return game;
    }
 
    private static MinigameBase BuildAlign(Transform parent, string name)
    {
        RectTransform panel = Panel(parent, name, new Vector2(440, 360));
        TMP_Text label = Label(panel);
 
        Image area = Element(panel, "Area", s_panelSprite, new Color(1f, 1f, 1f, 0.08f), new Vector2(220, 220), new Vector2(0, -60), Image.Type.Sliced);
        Image target = Element(area.transform, "Target", s_circleSprite, new Color(0.3f, 0.9f, 0.4f, 0.35f), new Vector2(44, 44), Vector2.zero);
        Image dot = Element(area.transform, "Dot", s_circleSprite, new Color(1f, 0.35f, 0.3f), new Vector2(18, 18), Vector2.zero);
 
        var game = panel.gameObject.AddComponent<AlignMinigame>();
        Wire(game, (int)MinigameType.Align,
             ("_label", label), ("_area", area.rectTransform), ("_target", target.rectTransform),
             ("_dot", dot.rectTransform), ("_dotImage", dot));
        return game;
    }
 
    private static MinigameBase BuildReload(Transform parent, string name)
    {
        RectTransform panel = Panel(parent, name, new Vector2(360, 240));
        TMP_Text label = Label(panel);
 
        Element(panel, "CircleBack", s_circleSprite, new Color(1f, 1f, 1f, 0.15f), new Vector2(90, 90), new Vector2(0, -50));
        Image fill = Element(panel, "CircleFill", s_circleSprite, new Color(1f, 0.72f, 0.25f), new Vector2(90, 90), new Vector2(0, -50), Image.Type.Filled);
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = (int)Image.Origin360.Top;
        fill.fillClockwise = true;
        fill.fillAmount = 0f;
 
        var game = panel.gameObject.AddComponent<ProgressMinigame>();
        Wire(game, (int)MinigameType.Reload, ("_label", label), ("_circle", fill));
        return game;
    }

    private static MinigameBase BuildCurrent(Transform parent, string name)
    {
        RectTransform panel = Panel(parent, name, new Vector2(560, 240));
        TMP_Text label = Label(panel);
        Image lamp = Element(panel, "Lamp", s_circleSprite, new Color(0.3f, 0.9f, 0.4f), new Vector2(56, 56), new Vector2(0, -30));

        Element(panel, "MeterBack", s_panelSprite, new Color(1f, 1f, 1f, 0.15f), new Vector2(440, 22), new Vector2(0, -85), Image.Type.Sliced);
        Image meter = Element(panel, "Meter", s_panelSprite, new Color(0.55f, 0.8f, 1f), new Vector2(440, 22), new Vector2(0, -85), Image.Type.Filled);
        meter.fillMethod = Image.FillMethod.Horizontal;
        meter.fillAmount = 0f;

        var game = panel.gameObject.AddComponent<CurrentMinigame>();
        Wire(game, (int)MinigameType.Current, ("_label", label), ("_meter", meter), ("_lamp", lamp));
        return game;
    }
 
    // ----- helpers -----------------------------------------------------------------------
 
    private static RectTransform Panel(Transform parent, string name, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        Undo.RegisterCreatedObjectUndo(go, "Create minigame UI");
        go.transform.SetParent(parent, false);
 
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
 
        var image = go.GetComponent<Image>();
        image.sprite = s_panelSprite;
        image.type = Image.Type.Sliced;
        image.color = new Color(0f, 0f, 0f, 0.75f);
        image.raycastTarget = false;
        return rt;
    }
 
    private static TMP_Text Label(RectTransform panel)
    {
        var go = new GameObject("Label", typeof(RectTransform));
        go.transform.SetParent(panel, false);
 
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.offsetMin = new Vector2(16f, -86f);
        rt.offsetMax = new Vector2(-16f, -12f);
 
        var text = go.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = 26;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.richText = true;
        text.raycastTarget = false;
        text.text = "";
        return text;
    }
 
    private static Image Element(Transform parent, string name, Sprite sprite, Color color, Vector2 size, Vector2 pos, Image.Type type = Image.Type.Simple)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
 
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = pos;
 
        var image = go.GetComponent<Image>();
        image.sprite = sprite;
        image.type = type;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }
 
    private static void Wire(MinigameBase game, int type, params (string field, Object value)[] fields)
    {
        var so = new SerializedObject(game);
        so.FindProperty("_type").intValue = type;
        foreach (var (field, value) in fields)
        {
            SerializedProperty p = so.FindProperty(field);
            if (p != null) p.objectReferenceValue = value;
            else Debug.LogWarning($"{game.GetType().Name}: field {field} not found.");
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }
 
    private static void AddToHost(MinigameHost host, List<MinigameBase> games)
    {
        if (games.Count == 0) return;
 
        var so = new SerializedObject(host);
        SerializedProperty list = so.FindProperty("_minigames");
        if (list == null)
        {
            Debug.LogWarning("MinigameHost has no _minigames list; add the new minigames by hand.");
            return;
        }
 
        Undo.RecordObject(host, "Add minigames");
        foreach (MinigameBase game in games)
        {
            int i = list.arraySize;
            list.InsertArrayElementAtIndex(i);
            list.GetArrayElementAtIndex(i).objectReferenceValue = game;
        }
        so.ApplyModifiedProperties();
    }

    private static MinigameBase BuildBreaker(Transform parent, string name)
    {
        RectTransform panel = Panel(parent, name, new Vector2(640, 380));
        TMP_Text label = Label(panel);

        for (int row = 0; row < 2; row++)
            for (int col = 0; col < 5; col++)
                Breaker(panel, $"Breaker {row * 5 + col + 1}", new Vector2(-220 + col * 110, 10 - row * 150));

        var game = panel.gameObject.AddComponent<CircuitBreakerMinigame>();
        Wire(game, (int)MinigameType.CircuitBreaker, ("_label", label));
        return game;
    }

    private static void Breaker(Transform parent, string name, Vector2 pos)
    {
        Image body = Element(parent, name, s_panelSprite, new Color(0.25f, 0.25f, 0.28f), new Vector2(56, 84), pos, Image.Type.Sliced);
        body.raycastTarget = true;
        Button button = body.gameObject.AddComponent<Button>();
        button.targetGraphic = body;

        Image handle = Element(body.transform, "Handle", s_panelSprite, new Color(0.85f, 0.85f, 0.85f), new Vector2(18, 34), Vector2.zero, Image.Type.Sliced);
        handle.rectTransform.pivot = new Vector2(0.5f, 0f);
        handle.rectTransform.anchoredPosition = Vector2.zero;

        Image lamp = Element(body.transform, "Lamp", s_circleSprite, new Color(0.45f, 1f, 0.45f), new Vector2(18, 18), new Vector2(0, 58));

        var breaker = body.gameObject.AddComponent<BreakerSwitch>();
        var so = new SerializedObject(breaker);
        so.FindProperty("_button").objectReferenceValue = button;
        so.FindProperty("_handle").objectReferenceValue = handle.rectTransform;
        so.FindProperty("_lamp").objectReferenceValue = lamp;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static MinigameBase BuildWires(Transform parent, string name)
    {
        RectTransform panel = Panel(parent, name, new Vector2(620, 380));
        TMP_Text label = Label(panel);

        Image left = Element(panel, "LeftBlock", s_panelSprite, new Color(0.18f, 0.18f, 0.2f), new Vector2(170, 110), new Vector2(-140, -110), Image.Type.Sliced);
        Image right = Element(panel, "RightBlock", s_panelSprite, new Color(0.18f, 0.18f, 0.2f), new Vector2(170, 110), new Vector2(140, -110), Image.Type.Sliced);

        var game = panel.gameObject.AddComponent<WiresMinigame>();
        Wire(game, (int)MinigameType.Wires,
            ("_label", label), ("_leftBlock", left.rectTransform), ("_rightBlock", right.rectTransform),
            ("_plugSprite", s_circleSprite));

        var so = new SerializedObject(game);
        so.FindProperty("_usesMouse").boolValue = true;
        so.ApplyModifiedPropertiesWithoutUndo();
        return game;
    }
}
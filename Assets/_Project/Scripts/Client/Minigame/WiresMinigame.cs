using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
 
public sealed class WiresMinigame : MinigameBase
{
    [Header("Input")]
    [SerializeField] private Key _cancelKey = Key.Escape;
 
    [Header("UI")]
    [SerializeField] private TMP_Text _label;
 
    [Tooltip("The two connector blocks. Plugs are placed along their top edge.")]
    [SerializeField] private RectTransform _leftBlock;
    [SerializeField] private RectTransform _rightBlock;
 
    [SerializeField] private Sprite _plugSprite;
    [SerializeField, Min(8f)] private float _plugSize = 26f;
 
    [Header("Wires")]
    [SerializeField] private Color[] _colors =
    {
        new Color(0.9f, 0.2f, 0.2f),    //red
        new Color(0.25f, 0.45f, 1f),    //blue
        new Color(1f, 0.85f, 0.2f),     //yellow
        new Color(0.3f, 0.85f, 0.35f),  //green
        new Color(0.92f, 0.92f, 0.92f), //white
        new Color(1f, 0.55f, 0.15f),    //orange
    };
 
    [SerializeField, Min(1f)] private float _wireThickness = 8f;
 
    [Tooltip("How high a wire bulges above its plugs, in UI pixels.")]
    [SerializeField] private float _arcHeight = 70f;
 
    [Header("Audio (optional)")]
    [SerializeField] private AudioSource _audio;
    [SerializeField] private AudioClip _connectClip;
    [SerializeField] private AudioClip _wrongClip;
 
    private readonly List<WireNode> _nodes = new List<WireNode>();
    private readonly List<UIWire> _wires = new List<UIWire>();
 
    private RectTransform _panel;
    private Camera _canvasCamera;   
    private UIWire _liveWire;      
    private WireNode _selected;
    private int _count;
    private int _connected;
    private float _wrongUntil;
 
    private void Awake()
    {
        _panel = (RectTransform)transform;
 
        Canvas canvas = GetComponentInParent<Canvas>(true);
        if (canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
            _canvasCamera = canvas.rootCanvas.worldCamera;
    }
 
    // ----- round setup -----------------------------------------------------------------
 
    protected override void OnBegin()
    {
        Clear();
 
        _count = Mathf.Clamp(Difficulty, 1, _colors.Length);
        int[] left = Shuffled(_count);
        int[] right = Shuffled(_count);
        for (int tries = 0; _count > 1 && tries < 10 && Same(left, right); tries++) right = Shuffled(_count);
 
        for (int slot = 0; slot < _count; slot++)
        {
            CreatePlug(_leftBlock, slot, left[slot], true);
            CreatePlug(_rightBlock, slot, right[slot], false);
        }
 
        _liveWire = CreateWire();
        _liveWire.gameObject.SetActive(false);
 
        _selected = null;
        _connected = 0;
        _wrongUntil = 0f;
        RefreshLabel();
    }
 
    private void CreatePlug(RectTransform block, int slot, int colorIndex, bool isLeft)
    {
        var go = new GameObject("Plug", typeof(RectTransform), typeof(Image), typeof(WireNode));
        go.transform.SetParent(block, false);
 
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);  
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = Vector2.one * _plugSize;
 
        float spacing = Mathf.Min(block.rect.width / _count, _plugSize * 1.8f);
        rt.anchoredPosition = new Vector2((slot - (_count - 1) * 0.5f) * spacing, 0f);
 
        var image = go.GetComponent<Image>();
        image.sprite = _plugSprite;
        image.color = _colors[colorIndex];
        image.raycastTarget = false;
 
        WireNode node = go.GetComponent<WireNode>();
        node.Setup(isLeft, colorIndex);
        _nodes.Add(node);
    }
 
    private UIWire CreateWire()
    {
        var go = new GameObject("Wire", typeof(RectTransform), typeof(CanvasRenderer), typeof(UIWire));
        go.transform.SetParent(_panel, false);
 
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.pivot = _panel.pivot;
 
        UIWire wire = go.GetComponent<UIWire>();
        wire.raycastTarget = false;
        wire.Thickness = _wireThickness;
        _wires.Add(wire);
        return wire;
    }
 
    private void Clear()
    {
        foreach (WireNode node in _nodes) if (node != null) Destroy(node.gameObject);
        foreach (UIWire wire in _wires) if (wire != null) Destroy(wire.gameObject);
        _nodes.Clear();
        _wires.Clear();
        _liveWire = null;
        _selected = null;
    }
 
    // ----- playing ------------------------------------------------------------------------
 
    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null && kb[_cancelKey].wasPressedThisFrame) { Cancel(); return; }
 
        Mouse mouse = Mouse.current;
        if (mouse == null) return;
        Vector2 screen = mouse.position.ReadValue();
 
        if (mouse.rightButton.wasPressedThisFrame) Select(null);
        if (mouse.leftButton.wasPressedThisFrame)
        {
            Press(PlugAt(screen));
            if (!isActiveAndEnabled) return;   
        }
 
        if (_selected != null &&
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_panel, screen, _canvasCamera, out Vector2 mouseLocal))
        {
            _liveWire.SetPoints(LocalOf(_selected), mouseLocal, _arcHeight * 0.5f);
        }
 
        RefreshLabel();
    }
 
    private void Press(WireNode plug)
    {
        if (plug == null || plug.Connected) { Select(null); return; }
 
        if (_selected == null || plug.IsLeft == _selected.IsLeft) { Select(plug); return; }
 
        if (plug.ColorIndex == _selected.ColorIndex) Connect(_selected, plug);
        else Wrong();
    }
 
    private void Connect(WireNode a, WireNode b)
    {
        UIWire wire = CreateWire();
        wire.color = _colors[a.ColorIndex];
        wire.SetPoints(LocalOf(a), LocalOf(b), _arcHeight);
 
        a.Connected = true;
        b.Connected = true;
        Select(null);
        Play(_connectClip);
 
        _connected++;
        if (_connected >= _count) Succeed();
    }
 
    private void Wrong()
    {
        Select(null);
        _wrongUntil = Time.time + 0.8f;
        Play(_wrongClip);
    }
 
    private void Select(WireNode plug)
    {
        if (_selected != null) _selected.Highlight(false);
        _selected = plug;
        if (_selected != null) _selected.Highlight(true);
 
        if (_liveWire == null) return;
        _liveWire.gameObject.SetActive(_selected != null);
        if (_selected != null) _liveWire.color = _colors[_selected.ColorIndex];
    }
 
    private WireNode PlugAt(Vector2 screen)
    {
        foreach (WireNode node in _nodes)
            if (node.Contains(screen, _canvasCamera)) return node;
        return null;
    }
 
    // ----- helpers ------------------------------------------------------------------------
 
    private Vector2 LocalOf(WireNode node) => _panel.InverseTransformPoint(node.transform.position);
 
    private void RefreshLabel()
    {
        if (_label == null) return;
        _label.text = Time.time < _wrongUntil
            ? "<color=#FF6655>Those don't belong together</color>"
            : $"Connect the matching colours   {_connected}/{_count}";
    }
 
    private void Play(AudioClip clip)
    {
        if (_audio != null && clip != null) _audio.PlayOneShot(clip);
    }
 
    private static int[] Shuffled(int count)
    {
        var order = new int[count];
        for (int i = 0; i < count; i++) order[i] = i;
        for (int i = count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }
        return order;
    }
 
    private static bool Same(int[] a, int[] b)
    {
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }
}
 
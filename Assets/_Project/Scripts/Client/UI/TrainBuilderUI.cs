using System.Collections.Generic;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
 
public sealed class TrainBuilderUI : MonoBehaviour
{
    [Header("Panel")]
    [SerializeField] private GameObject _panel;
 
    [Tooltip("Only the host may edit the train.")]
    [SerializeField] private bool _hostOnly = false;
 
    [Header("List")]
    [Tooltip("Object with a Vertical Layout Group; rows are created inside it.")]
    [SerializeField] private Transform _rowContainer;
 
    [Tooltip("A disabled row inside the container, cloned for every wagon.")]
    [SerializeField] private TrainBuilderRow _rowTemplate;
 
    [SerializeField] private Button _addButton;
    [SerializeField] private TMP_Text _countLabel;

    [Tooltip("Optional. Shows the team's resources and the prices once building costs something.")]
    [SerializeField] private TMP_Text _resourcesLabel;
 
    [Header("New wagons")]
    [Tooltip("Registry id used for the front half of a newly added wagon.")]
    [SerializeField] private int _defaultFrontId = 0;
    [Tooltip("Registry id used for the back half of a newly added wagon.")]
    [SerializeField] private int _defaultBackId = 0;

    [Tooltip("Lobby: opens by itself once the train config exists. No key, no cursor locking, no player to freeze.")]
    [SerializeField] private bool _lobbyMode = true;

    [SerializeField] private GameObject offerView;
    [SerializeField] private Transform offerContainer;
    [SerializeField] private TrainBuilderOffer offerTemplate;

    private readonly List<TrainBuilderRow> _rows = new List<TrainBuilderRow>();
    private List<TrainBuilderOffer> offerRows = new List<TrainBuilderOffer>();
    private TrainConfig _config;
    private GameSession _session;
    private bool _open;

    public static bool IsOpenInGame { get; private set; }
    public static int ClosedFrame { get; private set; } = -1;
 
    private void Awake()
    {
        if (_panel != null) _panel.SetActive(false);
        if (_rowTemplate != null) _rowTemplate.gameObject.SetActive(false);
        if (_addButton != null) _addButton.onClick.AddListener(OnAddClicked);
        offerTemplate.gameObject.SetActive(false);
    }
 
    private void OnDestroy()
    {
        if (!_lobbyMode && _open)
        {
            IsOpenInGame = false;
        }

        if (_config != null) _config.LayoutChanged -= Refresh;

        if (_session != null)
        {
            _session.ResourcesChanged -= Refresh;
        }
    }

    private void Update()
    {
        if (_config == null && TrainConfig.Instance != null)
        {
            _config = TrainConfig.Instance;
            _config.LayoutChanged += Refresh;
        }

        if (_session == null && GameSession.Instance != null)
        {
            _session = GameSession.Instance;
            _session.ResourcesChanged += Refresh;
            Refresh();
        }

        if (_lobbyMode)
        {
            if (!_open && _config != null && _config.IsSpawned) SetOpen(true);
            return;
        }
 
        if (PauseMenu.IsOpen)
        {
            return;
        }

        if (GameInput.Get("TrainBuilder").WasPressedThisFrame())
        {
            SetOpen(!_open);
        }
        else if (_open && GameInput.Get("Pause").WasPressedThisFrame())
        {
            SetOpen(false);
        }
    }
 
    private void SetOpen(bool open)
    {
        if (open)
        {
            if (_config == null || !_config.IsSpawned) return;
            if (_hostOnly && !NetworkManager.Singleton.IsHost) return;
            if (LocalPlayerIsBusy()) return;
        }
 
        _open = open;
        if (_panel != null) _panel.SetActive(open);

        if (!_lobbyMode)
        {
            IsOpenInGame = open;
            if (!open)
            {
                ClosedFrame = Time.frameCount;
            }

            SuspendLocalPlayer(open);
            Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = open;
        }
 
        if (open) Refresh();
    }
 
    // ----- drawing ---------------------------------------------------------
 
    private void Refresh()
    {
        if (!_open || _config == null || _rowTemplate == null) return;
 
        int count = _config.WagonCount;
 
        while (_rows.Count < count)
        {
            TrainBuilderRow row = Instantiate(_rowTemplate, _rowContainer);
            row.gameObject.SetActive(true);
            row.Init(_config.Registry, this);
            _rows.Add(row);
        }
 
        while (_rows.Count > count)
        {
            int last = _rows.Count - 1;
            Destroy(_rows[last].gameObject);
            _rows.RemoveAt(last);
        }
 
        bool charging = IsCharging();
        bool canAffordUpgrade = CanAfford(_config.UpgradeCost);
        for (int i = 0; i < count; i++)
        {
            _rows[i].Show(i, count, _config.GetWagon(i), charging, canAffordUpgrade);
        }

        if (_addButton != null)
        {
            _addButton.gameObject.SetActive(!charging);
            _addButton.interactable = count < _config.MaxWagons && CanAfford(_config.AddWagonCost);
        }

        RefreshOffers(charging, count < _config.MaxWagons && CanAfford(_config.AddWagonCost));

        if (_countLabel != null) _countLabel.text = $"Wagons: {count}/{_config.MaxWagons}";

        RefreshResources(charging);
    }

    private void RefreshOffers(bool isInStation, bool canBuy)
    {
        offerView.SetActive(isInStation);

        int count = _config.OfferCount;
        while (offerRows.Count < count)
        {
            TrainBuilderOffer offerRow = Instantiate(offerTemplate, offerContainer);
            offerRow.gameObject.SetActive(true);
            offerRow.Init(this);
            offerRows.Add(offerRow);
        }

        while (offerRows.Count > count)
        {
            int last = offerRows.Count - 1;
            Destroy(offerRows[last].gameObject);
            offerRows.RemoveAt(last);
        }

        for (int i = 0; i < count; i++)
        {
            offerRows[i].Show(i, _config.GetOffer(i), _config.Registry, _config.AddWagonCost, canBuy);
        }
    }

    private void RefreshResources(bool charging)
    {
        if (_resourcesLabel == null)
        {
            return;
        }

        _resourcesLabel.gameObject.SetActive(charging);
        if (!charging)
        {
            return;
        }

        _resourcesLabel.text = "Resources: " + _session.TeamResources
            + "   (new wagon " + _config.AddWagonCost
            + ", upgrade " + _config.UpgradeCost + ")";
    }

    private bool IsCharging()
    {
        if (_session == null)
        {
            return false;
        }

        return _session.RunStarted;
    }

    private bool CanAfford(int cost)
    {
        if (_session == null)
        {
            return true;
        }

        return _session.CanAfford(cost);
    }

    // ----- requests (called by rows) ---------------------------------------

    public void OnRowChanged(int index, int frontId, int backId)
    {
        if (_config == null)
        {
            return;
        }

        int changedHalves = _config.CountChangedHalves(_config.GetWagon(index), frontId, backId);
        if (!CanAfford(changedHalves * _config.ChangeHalfCost))
        {
            Refresh();
            return;
        }

        _config.SetWagonServerRpc(index, frontId, backId);
    }

    public void OnRowUpgraded(int index)
    {
        if (_config == null || !CanAfford(_config.UpgradeCost))
        {
            return;
        }

        _config.UpgradeWagonServerRpc(index);
    }

    public void OnRowFlipped(int index)
    {
        _config.FlipWagonServerRpc(index);
    }

    public void OnRowMoved(int index, int direction)
    {
        _config.MoveWagonServerRpc(index, direction);
    }

    public void OnOfferBought(int offerIndex)
    {
        if (!CanAfford(_config.AddWagonCost))
        {
            return;
        }

        _config.BuyOfferServerRpc(offerIndex, _config.GetOffer(offerIndex));
    }

    public void OnRowRemoved(int index)
    {
        if (_config != null) _config.RemoveWagonServerRpc(index);
    }

    private void OnAddClicked()
    {
        if (_config == null || !CanAfford(_config.AddWagonCost))
        {
            return;
        }

        _config.AddWagonServerRpc(_defaultFrontId, _defaultBackId);
    }
 
    // ----- local player ----------------------------------------------------
 
    private static GameObject LocalPlayer()
    {
        NetworkManager nm = NetworkManager.Singleton;
        NetworkObject obj = nm != null && nm.LocalClient != null ? nm.LocalClient.PlayerObject : null;
        return obj != null ? obj.gameObject : null;
    }
 
    private static bool LocalPlayerIsBusy()
    {
        GameObject player = LocalPlayer();
        if (player == null) return false;
 
        PlayerInteractor interactor = player.GetComponentInChildren<PlayerInteractor>();
        FirstPersonController controller = player.GetComponent<FirstPersonController>();
 
        return (interactor != null && interactor.Busy) || (controller != null && controller.ControlSuspended);
    }
 
    private static void SuspendLocalPlayer(bool suspend)
    {
        GameObject player = LocalPlayer();
        if (player == null) return;
 
        PlayerInteractor interactor = player.GetComponentInChildren<PlayerInteractor>();
        FirstPersonController controller = player.GetComponent<FirstPersonController>();
 
        if (interactor != null) interactor.Busy = suspend;
        if (controller != null) controller.ControlSuspended = suspend;
    }
}

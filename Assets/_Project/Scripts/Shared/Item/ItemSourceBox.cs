using UnityEngine;
 
public sealed class ItemSourceBox : Interactable
{
    [SerializeField] private ItemDefinition _item;
 
    [Tooltip("Verb shown in the prompt.")]
    [SerializeField] private string _verb = "Take";
 
    [Tooltip("How many storage slots this box counts as when a fire makes stored ammo explode.")]
    [SerializeField, Min(1)] private int _storageSlots = 1;
 
    private StationHub _hub;
    private int _index = -1;
    private bool _destroyed;
 
    public ItemDefinition Item => _item;
    public int StorageSlots => _storageSlots;
 
    // ----- interaction -------------------------------------------------------------
 
    public override bool CanInteract(PlayerInteractor player)
    {
        return _item != null && player.Inventory != null && !player.Inventory.HasItem;
    }
 
    public override string GetPrompt(PlayerInteractor player)
    {
        if (_item == null) return string.Empty;
 
        if (player.Inventory != null && player.Inventory.HasItem)
            return $"Hands full ({player.Inventory.Held.DisplayName})";
 
        return $"[E] {_verb} {_item.DisplayName}";
    }
 
    public override void Interact(PlayerInteractor player)
    {
        player.Inventory?.TryPickUp(_item);
    }
 
    // ----- destruction (boxes on the train) -------------------------------------------
 
    public void BindBox(StationHub hub, int index)
    {
        _hub = hub;
        _index = index;
    }
 
    public void DestroyServer()
    {
        if (_hub != null && _index >= 0) _hub.DestroyBox(_index);
    }
 
    public void SetDestroyed(bool destroyed)
    {
        if (destroyed == _destroyed) return;
        _destroyed = destroyed;
        gameObject.SetActive(!destroyed);
    }
}
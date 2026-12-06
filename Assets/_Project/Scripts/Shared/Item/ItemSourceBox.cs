using UnityEngine;

public class ItemSourceBox : Interactable
{
    [SerializeField] private ItemDefinition _item;
    [SerializeField] private string _verb = "Take";
    [SerializeField, Min(1)] private int _storageSlots = 1;

    private StationHub hub;
    private int index = -1;
    private bool isDestroyed;

    public ItemDefinition Item
    {
        get
        {
            return _item;
        }
    }

    public int StorageSlots
    {
        get
        {
            return _storageSlots;
        }
    }

    public override bool CanInteract(PlayerInteractor player)
    {
        return true;
    }

    public override string GetPrompt(PlayerInteractor player)
    {
        PlayerInventory inventory = player.Inventory;

        if (IsHoldingOwnItem(inventory))
        {
            return GameInput.KeyLabel("Interact") + " Put back " + _item.DisplayName;
        }

        if (inventory.HasItem)
        {
            return GameInput.KeyLabel("Interact") + " Swap " + inventory.Held.DisplayName + " for " + _item.DisplayName;
        }

        return GameInput.KeyLabel("Interact") + " " + _verb + " " + _item.DisplayName;
    }

    public override void Interact(PlayerInteractor player)
    {
        PlayerInventory inventory = player.Inventory;

        if (IsHoldingOwnItem(inventory))
        {
            inventory.ConsumeHeld();
            return;
        }

        if (inventory.HasItem)
        {
            inventory.Drop();
        }

        inventory.TryPickUp(_item);
    }

    public void BindBox(StationHub stationHub, int boxIndex)
    {
        hub = stationHub;
        index = boxIndex;
    }

    public void DestroyServer()
    {
        if (hub != null && index >= 0)
        {
            hub.DestroyBox(index);
        }
    }

    public void SetDestroyed(bool destroyed)
    {
        if (destroyed == isDestroyed)
        {
            return;
        }

        isDestroyed = destroyed;
        gameObject.SetActive(!destroyed);
    }

    private bool IsHoldingOwnItem(PlayerInventory inventory)
    {
        return inventory.Held == _item;
    }
}

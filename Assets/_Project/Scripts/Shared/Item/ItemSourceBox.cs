using UnityEngine;

public class ItemSourceBox : Interactable
{
    [SerializeField] private ItemDefinition _item;
    [SerializeField] private string _verb = "Take";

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

    private bool IsHoldingOwnItem(PlayerInventory inventory)
    {
        return inventory.Held == _item;
    }
}

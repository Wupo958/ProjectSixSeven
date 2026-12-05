using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TrainBuilderOffer : MonoBehaviour
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private Button buyButton;

    private TrainBuilderUI owner;
    private int offerIndex;

    public void Init(TrainBuilderUI builder)
    {
        owner = builder;
        buyButton.onClick.AddListener(OnBuyClicked);
    }

    public void Show(int index, WagonSlotData offer, WagonHalfRegistry registry, int cost, bool canBuy)
    {
        offerIndex = index;
        label.text = registry.NameOf(offer.Front) + " / " + registry.NameOf(offer.Back) + "   (" + cost + ")";
        buyButton.interactable = canBuy;
    }

    private void OnBuyClicked()
    {
        owner.OnOfferBought(offerIndex);
    }
}

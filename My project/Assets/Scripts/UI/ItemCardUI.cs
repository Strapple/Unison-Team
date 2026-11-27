using UnityEngine;
using UnityEngine.EventSystems;

public class ItemCardUI : MonoBehaviour, IPointerClickHandler
{
    public string itemName;
    public int currentAmount = 0;

    public void OnPointerClick(PointerEventData eventData)
    {
        int availableStock = 0;
        if (itemName == "Pangan") availableStock = GameManager.Instance.inventoryPangan;
        else if (itemName == "Bangunan") availableStock = GameManager.Instance.inventoryBangunan;
        else if (itemName == "Kesehatan") availableStock = GameManager.Instance.inventoryKesehatan;
        else if (itemName == "Darurat") availableStock = GameManager.Instance.inventoryDarurat;

        if (eventData.button == PointerEventData.InputButton.Left)
        {
            if (currentAmount < availableStock)
            {
                currentAmount++;
                QuestPopupManager.Instance.OnItemAmountChanged(itemName, 1);
            }
        }
        else if (eventData.button == PointerEventData.InputButton.Right)
        {
            if (currentAmount > 0)
            {
                currentAmount--;
                QuestPopupManager.Instance.OnItemAmountChanged(itemName, -1);
            }
        }
    }

    public void ResetAmount()
    {
        currentAmount = 0;
    }
}
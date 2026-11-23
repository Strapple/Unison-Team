using UnityEngine;

public class PlayerPickup : MonoBehaviour
{
    [Header("Visual Ikon (Di Atas Kepala)")]
    public SpriteRenderer iconRenderer;
    public Sprite spritePangan;
    public Sprite spriteBangunan;

    [Header("Audio SFX")]
    public SFXPlayer sfxAmbil;
    public SFXPlayer sfxKasir;

    private bool isCarrying = false;
    private string carriedItemType = "";
    private Animator anim;

    void Start()
    {
        anim = GetComponentInChildren<Animator>();
        if (iconRenderer != null) iconRenderer.gameObject.SetActive(false);
    }

    private void OnTriggerEnter(Collider other)
    {
        // GANTI NAMA OBJEK KRAT DI UNITY MENJADI "Krat_Pangan" DAN "Krat_Bangunan"
        if (other.gameObject.name == "Krat_Pangan" && !isCarrying) PickUpItem("Pangan", spritePangan);
        else if (other.gameObject.name == "Krat_Bangunan" && !isCarrying) PickUpItem("Bangunan", spriteBangunan);

        if (other.gameObject.name == "Kasir_Area" && isCarrying) DropItem();
    }

    void PickUpItem(string itemType, Sprite itemSprite)
    {
        isCarrying = true;
        carriedItemType = itemType;

        if (anim != null) anim.SetBool("isBawaBarang", true);

        if (iconRenderer != null && itemSprite != null)
        {
            iconRenderer.sprite = itemSprite;
            iconRenderer.gameObject.SetActive(true);
        }

        if (sfxAmbil != null) sfxAmbil.PlaySFX();
        Debug.Log("Mengambil: " + itemType);
    }

    void DropItem()
    {
        isCarrying = false;

        if (anim != null) anim.SetBool("isBawaBarang", false);
        if (iconRenderer != null) iconRenderer.gameObject.SetActive(false);

        MiniGameManager.Instance.AddItemToReceipt(carriedItemType);
        carriedItemType = "";

        if (sfxKasir != null) sfxKasir.PlaySFX();
        Debug.Log("Menaruh di Kasir");
    }
}
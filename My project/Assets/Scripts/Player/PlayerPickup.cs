using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerPickup : MonoBehaviour
{
    [Header("Visual Ikon (Di Atas Kepala)")]
    public SpriteRenderer iconRenderer;
    public Sprite spritePangan;
    public Sprite spriteBangunan;
    public Sprite spriteKesehatan;
    public Sprite spriteDarurat;

    [Header("Audio SFX")]
    public SFXPlayer sfxAmbil;
    public SFXPlayer sfxKasir;

    [Header("UI Prompt")]
    public GameObject promptPanel;
    public Text promptText;

    private bool isCarrying = false;
    private string carriedItemType = "";
    private Animator anim;
    private GameObject currentCrate = null;

    void Start()
    {
        anim = GetComponentInChildren<Animator>();
        if (iconRenderer != null) iconRenderer.gameObject.SetActive(false);
        if (promptPanel != null) promptPanel.SetActive(false);
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        UpdatePromptUI();

        if (Keyboard.current.eKey.wasPressedThisFrame && currentCrate != null && !isCarrying)
        {
            bool tutorialActive = TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive;
            if (tutorialActive)
            {
                if (!TutorialManager.Instance.AllowOnlyStep(3)) return;
                if (currentCrate.name != "Krat_Bangunan") return;
            }

            if (currentCrate.name == "Krat_Pangan") PickUpItem("Pangan", spritePangan);
            else if (currentCrate.name == "Krat_Bangunan") PickUpItem("Bangunan", spriteBangunan);
            else if (currentCrate.name == "Krat_Kesehatan") PickUpItem("Kesehatan", spriteKesehatan);
            else if (currentCrate.name == "Krat_Darurat") PickUpItem("Darurat", spriteDarurat);
        }

        if (Keyboard.current.fKey.wasPressedThisFrame && isCarrying)
        {
            if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive) return;
            DiscardItem();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.name == "Krat_Pangan" || other.gameObject.name == "Krat_Bangunan" ||
            other.gameObject.name == "Krat_Kesehatan" || other.gameObject.name == "Krat_Darurat")
        {
            currentCrate = other.gameObject;
        }

        if (other.gameObject.name == "Kasir_Area" && isCarrying)
        {
            DepositToCashier();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject == currentCrate)
        {
            currentCrate = null;
        }
    }

    void UpdatePromptUI()
    {
        if (promptPanel == null || promptText == null) return;

        if (isCarrying)
        {
            promptPanel.SetActive(true);
            promptText.text = $"Klik [F] untuk menyimpan {carriedItemType} kembali";
        }
        else if (currentCrate != null)
        {
            promptPanel.SetActive(true);
            if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive && currentCrate.name != "Krat_Bangunan")
            {
                promptText.text = "Tutorial: Ambil Bangunan di Krat Bangunan!";
                return;
            }

            string itemName = "";
            if (currentCrate.name == "Krat_Pangan") itemName = "Pangan";
            else if (currentCrate.name == "Krat_Bangunan") itemName = "Bangunan";
            else if (currentCrate.name == "Krat_Kesehatan") itemName = "Kesehatan";
            else if (currentCrate.name == "Krat_Darurat") itemName = "Darurat";

            promptText.text = $"Klik [E] untuk mengambil {itemName}";
        }
        else
        {
            promptPanel.SetActive(false);
        }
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
            StartCoroutine(PopIconRoutine());
        }
        if (sfxAmbil != null) sfxAmbil.PlaySFX();
        FloatingFeedback.SpawnScreenText($"Ambil {itemType}!", new Color(1f, 0.9f, 0.35f), new Vector2(0f, 120f), 30);

        // TAMBAHAN TUTORIAL
        TutorialManager.Instance?.NextStep();
    }

    void DepositToCashier()
    {
        isCarrying = false;
        if (anim != null) anim.SetBool("isBawaBarang", false);
        if (iconRenderer != null) iconRenderer.gameObject.SetActive(false);

        string depositedItem = carriedItemType;
        MiniGameManager.Instance.AddItemToReceipt(carriedItemType);
        carriedItemType = "";

        if (sfxKasir != null) sfxKasir.PlaySFX();
        FloatingFeedback.SpawnScreenText($"+1 {depositedItem} di Kasir!", new Color(0.35f, 1f, 0.45f), new Vector2(0f, 120f), 32);

        // TAMBAHAN TUTORIAL: Cek apakah sudah 3 Bangunan di kasir
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive)
        {
            int count = MiniGameManager.Instance.GetReceiptCount("Bangunan");
            if (count < 3)
            {
                TutorialManager.Instance.GoToStep(3);
                TutorialManager.Instance.SetInstructionText($"Ambil lagi Bangunan di Krat Bangunan dan bawa ke Kasir! ({count}/3)");
            }
            else
            {
                TutorialManager.Instance.NextStep();
            }
        }
    }

    void DiscardItem()
    {
        isCarrying = false;
        carriedItemType = "";

        if (anim != null) anim.SetBool("isBawaBarang", false);
        if (iconRenderer != null) iconRenderer.gameObject.SetActive(false);

        if (sfxAmbil != null) sfxAmbil.PlaySFX();
    }

    System.Collections.IEnumerator PopIconRoutine()
    {
        if (iconRenderer == null) yield break;
        Vector3 baseScale = iconRenderer.transform.localScale;
        if (baseScale == Vector3.zero) baseScale = Vector3.one;
        float duration = 0.18f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float mult = Mathf.Lerp(1.45f, 1.0f, t);
            iconRenderer.transform.localScale = baseScale * mult;
            yield return null;
        }
        iconRenderer.transform.localScale = baseScale;
    }
}
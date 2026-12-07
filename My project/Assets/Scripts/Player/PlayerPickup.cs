using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PlayerPickup : MonoBehaviour
{
    [System.Serializable]
    public class ItemSlotConfig
    {
        public string itemType;
        [Tooltip("Titik koordinat (Empty GameObject) di troli untuk menumpuk barang ini")]
        public Transform stackPoint;
        [Tooltip("Prefab 3D barang yang akan dimunculkan di troli")]
        public GameObject itemPrefab;
        [Tooltip("Tinggi tiap 1 item (offset sumbu Y). Isi 0 untuk hitung otomatis dari tinggi mesh")]
        public float stackHeightY = 0f;

        [HideInInspector] public List<GameObject> spawnedObjects = new List<GameObject>();
    }

    [Header("Referensi Troli Pajangan")]
    public GameObject displayTrolleyObject;

    [Header("Konfigurasi 4 Titik Tumpukan Barang di Troli")]
    public ItemSlotConfig slotPangan;
    public ItemSlotConfig slotBangunan;
    public ItemSlotConfig slotKesehatan;
    public ItemSlotConfig slotDarurat;

    [Header("Collider Troli (CharacterController)")]
    public CharacterController playerController;
    public Vector3 normalCenter = new Vector3(0f, 1f, 0f);
    public float normalRadius = 0.4f;

    [Tooltip("Center CharacterController saat pegang troli (geser Z ke depan)")]
    public Vector3 trolleyCenter = new Vector3(0f, 1f, 0.45f);
    public float trolleyRadius = 0.75f;

    [Header("Audio SFX")]
    public SFXPlayer sfxAmbil;
    public SFXPlayer sfxKasir;

    [Header("Animasi Kasir")]
    public Animator cashierAnimator;

    [Header("UI Prompt")]
    public GameObject promptPanel;
    public Text promptText;

    [Header("Mobile Buttons")]
    public Button mobileInteractButton;
    public Text mobileInteractText;
    public Button mobileCancelButton;
    public Text mobileCancelText;

    private bool hasTrolley = false;
    private Animator anim;
    private GameObject currentCrate = null;
    private bool isNearDisplayTrolley = false;

    private List<string> carriedItemsHistory = new List<string>();

    void Start()
    {
        anim = GetComponentInChildren<Animator>();
        if (promptPanel != null) promptPanel.SetActive(false);
        if (displayTrolleyObject != null) displayTrolleyObject.SetActive(true);

        if (playerController == null) playerController = GetComponent<CharacterController>();
        if (playerController != null)
        {
            normalCenter = playerController.center;
            normalRadius = playerController.radius;
        }

        if (mobileInteractButton != null)
            mobileInteractButton.onClick.AddListener(OnInteractButtonClicked);
        if (mobileCancelButton != null)
            mobileCancelButton.onClick.AddListener(OnCancelButtonClicked);
    }

    void Update()
    {
        UpdatePromptUI();
        UpdateMobileButtonsUI();

        if (TutorialManager.Instance != null && TutorialManager.Instance.IsInputBlocked)
            return;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.eKey.wasPressedThisFrame)
                TryInteract();

            if (Keyboard.current.fKey.wasPressedThisFrame)
                TryDiscardOrReturnTrolley();
        }
    }

    public void OnInteractButtonClicked()
    {
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsInputBlocked)
            return;
        TryInteract();
    }

    public void OnCancelButtonClicked()
    {
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsInputBlocked)
            return;
        TryDiscardOrReturnTrolley();
    }

    void TryInteract()
    {
        bool tutorialActive = TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive;

        if (isNearDisplayTrolley && !hasTrolley)
        {
            if (tutorialActive && !TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.TakeTrolley))
                return;

            TakeTrolley();
            return;
        }

        if (currentCrate != null && hasTrolley)
        {
            if (tutorialActive)
            {
                if (!TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.PickUpBangunan))
                    return;
                if (currentCrate.name != "Krat_Bangunan")
                    return;
                if (GetCarriedCount("Bangunan") >= 3)
                    return;
            }

            if (currentCrate.name == "Krat_Pangan") PickUpItem("Pangan");
            else if (currentCrate.name == "Krat_Bangunan") PickUpItem("Bangunan");
            else if (currentCrate.name == "Krat_Kesehatan") PickUpItem("Kesehatan");
            else if (currentCrate.name == "Krat_Darurat") PickUpItem("Darurat");
        }
    }

    void TryDiscardOrReturnTrolley()
    {
        if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive)
            return;

        if (carriedItemsHistory.Count > 0)
        {
            DiscardLastItem();
        }
        else if (hasTrolley)
        {
            ReturnTrolleyToRoom();
        }
    }

    void UpdateMobileButtonsUI()
    {
        bool canTakeTrolley = isNearDisplayTrolley && !hasTrolley;
        bool canPickItem = currentCrate != null && hasTrolley;

        if (mobileInteractButton != null)
        {
            bool tutorialActive = TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive;
            bool tutorialBlocksTake = tutorialActive && canTakeTrolley && !TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.TakeTrolley);
            bool tutorialBlocksPick = tutorialActive && canPickItem &&
                (!TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.PickUpBangunan) ||
                 currentCrate.name != "Krat_Bangunan" ||
                 GetCarriedCount("Bangunan") >= 3);

            bool canInteract = (canTakeTrolley && !tutorialBlocksTake) || (canPickItem && !tutorialBlocksPick);
            mobileInteractButton.interactable = canInteract;

            if (mobileInteractText != null)
            {
                if (canTakeTrolley) mobileInteractText.text = "Ambil\nTroli";
                else if (canPickItem) mobileInteractText.text = "Ambil";
                else mobileInteractText.text = "Interaksi";
            }
        }

        if (mobileCancelButton != null)
        {
            bool tutorialActive = TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive;
            bool canCancel = !tutorialActive && (carriedItemsHistory.Count > 0 || hasTrolley);
            mobileCancelButton.interactable = canCancel;

            if (mobileCancelText != null)
            {
                if (carriedItemsHistory.Count > 0) mobileCancelText.text = "Batal";
                else if (hasTrolley) mobileCancelText.text = "Lepas\nTroli";
                else mobileCancelText.text = "Batal";
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if ((displayTrolleyObject != null && other.gameObject == displayTrolleyObject) || other.gameObject.name == "Troli")
        {
            if (displayTrolleyObject == null) displayTrolleyObject = other.gameObject;
            isNearDisplayTrolley = true;
        }

        if (other.gameObject.name == "Krat_Pangan" || other.gameObject.name == "Krat_Bangunan" ||
            other.gameObject.name == "Krat_Kesehatan" || other.gameObject.name == "Krat_Darurat")
        {
            currentCrate = other.gameObject;
        }

        if (other.gameObject.name == "Kasir_Area" && carriedItemsHistory.Count > 0)
        {
            DepositAllToCashier();
        }

        if (other.gameObject.name == "Shop_Area" && hasTrolley && carriedItemsHistory.Count == 0)
        {
            ReturnTrolleyToRoom();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject == displayTrolleyObject || other.gameObject.name == "Troli")
        {
            isNearDisplayTrolley = false;
        }

        if (other.gameObject == currentCrate)
        {
            currentCrate = null;
        }
    }

    ItemSlotConfig GetSlotConfig(string itemType)
    {
        switch (itemType)
        {
            case "Pangan": return slotPangan;
            case "Bangunan": return slotBangunan;
            case "Kesehatan": return slotKesehatan;
            case "Darurat": return slotDarurat;
            default: return null;
        }
    }

    int GetCarriedCount(string itemType)
    {
        int count = 0;
        foreach (string item in carriedItemsHistory)
        {
            if (item == itemType) count++;
        }
        return count;
    }

    int GetCurrentTrolleyTotalCost()
    {
        if (MiniGameManager.Instance == null) return 0;
        int total = 0;
        foreach (string item in carriedItemsHistory)
        {
            total += MiniGameManager.Instance.GetItemPrice(item);
        }
        return total;
    }

    void UpdatePromptUI()
    {
        if (promptPanel == null || promptText == null) return;

        if (isNearDisplayTrolley && !hasTrolley)
        {
            promptPanel.SetActive(true);
            promptText.text = "Klik [E] untuk mengambil Troli";
        }
        else if (currentCrate != null)
        {
            promptPanel.SetActive(true);

            if (!hasTrolley)
            {
                promptText.text = "Ambil Troli di ruangan terlebih dahulu!";
                return;
            }

            if (TutorialManager.Instance != null && TutorialManager.Instance.IsTutorialActive)
            {
                if (currentCrate.name != "Krat_Bangunan")
                {
                    promptText.text = "Tutorial: Ambil Bangunan di Krat Bangunan!";
                    return;
                }
                int carriedBangunan = GetCarriedCount("Bangunan");
                if (carriedBangunan >= 3)
                {
                    promptText.text = "Sudah 3 Bangunan di troli! Bawa ke Kasir!";
                    return;
                }
            }

            string itemName = "";
            if (currentCrate.name == "Krat_Pangan") itemName = "Pangan";
            else if (currentCrate.name == "Krat_Bangunan") itemName = "Bangunan";
            else if (currentCrate.name == "Krat_Kesehatan") itemName = "Kesehatan";
            else if (currentCrate.name == "Krat_Darurat") itemName = "Darurat";

            int price = MiniGameManager.Instance != null ? MiniGameManager.Instance.GetItemPrice(itemName) : 0;

            if (carriedItemsHistory.Count > 0)
                promptText.text = $"Klik [E] tambah {itemName} (${price}) | [F] batal ({carriedItemsHistory.Count})";
            else
                promptText.text = $"Klik [E] ambil {itemName} (${price})";
        }
        else if (carriedItemsHistory.Count > 0)
        {
            promptPanel.SetActive(true);
            string lastItem = carriedItemsHistory[carriedItemsHistory.Count - 1];
            promptText.text = $"Bawa {carriedItemsHistory.Count} barang ke Kasir | [F] batal {lastItem}";
        }
        else if (hasTrolley)
        {
            promptPanel.SetActive(true);
            promptText.text = "Ambil barang di krat | [F] lepas Troli";
        }
        else
        {
            promptPanel.SetActive(false);
        }
    }

    void TakeTrolley()
    {
        hasTrolley = true;
        isNearDisplayTrolley = false;

        if (playerController != null)
        {
            playerController.center = trolleyCenter;
            playerController.radius = trolleyRadius;
        }

        if (displayTrolleyObject != null) displayTrolleyObject.SetActive(false);
        if (anim != null) anim.SetBool("hasTroli", true);

        if (sfxAmbil != null) sfxAmbil.PlaySFX();
        FloatingFeedback.SpawnScreenText("Mengambil Troli!", new Color(0.4f, 0.85f, 1f), new Vector2(0f, 120f), 30);

        if (TutorialManager.Instance != null && TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.TakeTrolley))
        {
            TutorialManager.Instance.NextStep();
        }
    }

    public void ReturnTrolleyToRoom()
    {
        hasTrolley = false;
        isNearDisplayTrolley = false;
        ClearAllTrolleyVisuals();

        if (playerController != null)
        {
            playerController.center = normalCenter;
            playerController.radius = normalRadius;
        }

        if (displayTrolleyObject != null) displayTrolleyObject.SetActive(true);
        if (anim != null) anim.SetBool("hasTroli", false);
    }

    void PickUpItem(string itemType)
    {
        if (MiniGameManager.Instance != null && !MiniGameManager.Instance.CanAffordAdditionalItem(itemType, GetCurrentTrolleyTotalCost()))
        {
            FloatingFeedback.SpawnScreenText("Uang tidak cukup!", new Color(1f, 0.35f, 0.35f), new Vector2(0f, 120f), 30);
            return;
        }

        ItemSlotConfig slot = GetSlotConfig(itemType);
        if (slot == null) return;

        carriedItemsHistory.Add(itemType);

        if (MiniGameManager.Instance != null)
        {
            MiniGameManager.Instance.RefreshShopUI();
        }

        if (slot.itemPrefab != null && slot.stackPoint != null)
        {
            int stackIndex = slot.spawnedObjects.Count;
            GameObject spawned = Instantiate(slot.itemPrefab, slot.stackPoint);
            spawned.transform.localRotation = Quaternion.identity;

            float heightStep = slot.stackHeightY;
            if (heightStep <= 0f)
            {
                Renderer rend = spawned.GetComponentInChildren<Renderer>();
                if (rend != null)
                {
                    float parentScaleY = slot.stackPoint.lossyScale.y;
                    heightStep = parentScaleY > 0f ? (rend.bounds.size.y / parentScaleY) : rend.bounds.size.y;
                }
            }

            spawned.transform.localPosition = new Vector3(0f, stackIndex * heightStep, 0f);

            slot.spawnedObjects.Add(spawned);
            StartCoroutine(PopObjectRoutine(spawned.transform));
        }

        if (sfxAmbil != null) sfxAmbil.PlaySFX();
        FloatingFeedback.SpawnScreenText($"+1 {itemType} ({slot.spawnedObjects.Count})", new Color(1f, 0.9f, 0.35f), new Vector2(0f, 120f), 30);

        if (TutorialManager.Instance != null && TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.PickUpBangunan))
        {
            int totalBangunan = MiniGameManager.Instance.GetReceiptCount("Bangunan") + GetCarriedCount("Bangunan");
            if (totalBangunan >= 3)
            {
                TutorialManager.Instance.NextStep();
            }
            else
            {
                TutorialManager.Instance.SetInstructionText($"Ambil lagi Bangunan ke dalam Troli! ({totalBangunan}/3)");
            }
        }
    }

    void DepositAllToCashier()
    {
        int totalDeposited = carriedItemsHistory.Count;

        foreach (string itemType in carriedItemsHistory)
        {
            MiniGameManager.Instance.AddItemToReceipt(itemType);
        }

        ClearAllTrolleyVisuals();

        if (cashierAnimator != null)
        {
            cashierAnimator.SetTrigger("isTyping");
        }

        if (sfxKasir != null) sfxKasir.PlaySFX();
        FloatingFeedback.SpawnScreenText($"+{totalDeposited} Barang disetor ke Kasir!", new Color(0.35f, 1f, 0.45f), new Vector2(0f, 120f), 32);

        if (TutorialManager.Instance != null && TutorialManager.Instance.IsActionAllowed(TutorialManager.TutorialActionType.DepositToCashier))
        {
            int count = MiniGameManager.Instance.GetReceiptCount("Bangunan");
            if (count >= 3)
            {
                TutorialManager.Instance.NextStep();
            }
            else
            {
                TutorialManager.Instance.GoToActionStep(TutorialManager.TutorialActionType.PickUpBangunan);
                TutorialManager.Instance.SetInstructionText($"Masih kurang! Ambil lagi Bangunan di Krat Bangunan ({count}/3)");
            }
        }
    }

    public int GetTrolleyItemCount(string itemType)
    {
        return GetCarriedCount(itemType);
    }

    void DiscardLastItem()
    {
        if (carriedItemsHistory.Count == 0) return;

        int lastIndex = carriedItemsHistory.Count - 1;
        string itemType = carriedItemsHistory[lastIndex];
        carriedItemsHistory.RemoveAt(lastIndex);

        if (MiniGameManager.Instance != null)
        {
            MiniGameManager.Instance.RefreshShopUI();
        }

        ItemSlotConfig slot = GetSlotConfig(itemType);
        if (slot != null && slot.spawnedObjects.Count > 0)
        {
            int topObjIndex = slot.spawnedObjects.Count - 1;
            GameObject topObj = slot.spawnedObjects[topObjIndex];
            slot.spawnedObjects.RemoveAt(topObjIndex);

            if (topObj != null) Destroy(topObj);
        }

        if (sfxAmbil != null) sfxAmbil.PlaySFX();
        FloatingFeedback.SpawnScreenText($"Batal ambil {itemType}", new Color(1f, 0.5f, 0.4f), new Vector2(0f, 120f), 28);
    }

    public void ClearAllTrolleyVisuals()
    {
        carriedItemsHistory.Clear();
        ClearSlotList(slotPangan);
        ClearSlotList(slotBangunan);
        ClearSlotList(slotKesehatan);
        ClearSlotList(slotDarurat);

        if (MiniGameManager.Instance != null)
        {
            MiniGameManager.Instance.RefreshShopUI();
        }
    }

    void ClearSlotList(ItemSlotConfig slot)
    {
        if (slot == null) return;
        foreach (GameObject obj in slot.spawnedObjects)
        {
            if (obj != null) Destroy(obj);
        }
        slot.spawnedObjects.Clear();
    }

    System.Collections.IEnumerator PopObjectRoutine(Transform target)
    {
        if (target == null) yield break;
        Vector3 baseScale = target.localScale;
        if (baseScale == Vector3.zero) baseScale = Vector3.one;

        float duration = 0.18f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            if (target == null) yield break;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float mult = Mathf.Lerp(1.35f, 1.0f, t);
            target.localScale = baseScale * mult;
            yield return null;
        }
        if (target != null) target.localScale = baseScale;
    }

    private void OnDrawGizmosSelected()
    {
        CharacterController cc = playerController != null ? playerController : GetComponent<CharacterController>();
        if (cc == null) return;

        Gizmos.color = Color.cyan;
        Matrix4x4 oldMatrix = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;

        float halfHeight = Mathf.Max(cc.height * 0.5f, trolleyRadius);
        Vector3 topSphere = trolleyCenter + Vector3.up * (halfHeight - trolleyRadius);
        Vector3 bottomSphere = trolleyCenter - Vector3.up * (halfHeight - trolleyRadius);

        Gizmos.DrawWireSphere(topSphere, trolleyRadius);
        Gizmos.DrawWireSphere(bottomSphere, trolleyRadius);

        Gizmos.matrix = oldMatrix;
    }
}
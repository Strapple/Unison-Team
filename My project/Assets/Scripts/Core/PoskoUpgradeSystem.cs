using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Sistem progresi jangka panjang Posko & diskon harian Shop:
/// - 4 Upgrade permanen sepanjang playthrough (Mesin Truk, Bongkar Cepat, Troli Gesit, Koneksi Supplier)
/// - 1 Kategori barang diskon 25% setiap hari di Shop
/// - Panel UI Upgrade bergaya cozy yang otomatis muncul saat dipanggil dari SummaryManager.
/// </summary>
public class PoskoUpgradeSystem : MonoBehaviour
{
    public static PoskoUpgradeSystem Instance { get; private set; }

    public enum UpgradeType
    {
        TruckSpeed,
        UnloadSpeed,
        ShopSpeed,
        SupplierDiscount
    }

    public const int MaxLevel = 3;

    [Header("Current Upgrade Levels")]
    public int truckSpeedLevel = 0;
    public int unloadSpeedLevel = 0;
    public int shopSpeedLevel = 0;
    public int supplierDiscountLevel = 0;

    [Header("Daily Shop Promo")]
    public string dailyDiscountItem = "Pangan";
    [Range(0f, 0.5f)] public float dailyDiscountRate = 0.25f;

    private static readonly string[] ShopItems = { "Pangan", "Bangunan", "Kesehatan", "Darurat" };
    private static readonly int[] TruckCosts = { 120, 200, 300 };
    private static readonly int[] UnloadCosts = { 100, 180, 260 };
    private static readonly int[] ShopCosts = { 90, 160, 240 };
    private static readonly int[] SupplierCosts = { 150, 240, 340 };

    // Procedural Cozy Upgrade Popup UI
    private GameObject upgradeModal;
    private Text txtModalMoney;
    private Text[] rowTitles = new Text[4];
    private Text[] rowDescs = new Text[4];
    private Button[] rowButtons = new Button[4];
    private Text[] rowButtonLabels = new Text[4];

    public static PoskoUpgradeSystem EnsureInstance()
    {
        if (Instance != null) return Instance;
        Instance = FindFirstObjectByType<PoskoUpgradeSystem>();
        if (Instance != null) return Instance;

        GameObject go = new GameObject("PoskoUpgradeSystem");
        Instance = go.AddComponent<PoskoUpgradeSystem>();
        return Instance;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        RollDailyDiscount();
    }

    public void ResetUpgrades()
    {
        truckSpeedLevel = 0;
        unloadSpeedLevel = 0;
        shopSpeedLevel = 0;
        supplierDiscountLevel = 0;
        RollDailyDiscount();
    }

    public void RollDailyDiscount()
    {
        dailyDiscountItem = ShopItems[Random.Range(0, ShopItems.Length)];
    }

    public bool IsDailyDiscountItem(string itemName)
    {
        return !string.IsNullOrEmpty(dailyDiscountItem)
            && !string.IsNullOrEmpty(itemName)
            && itemName.Contains(dailyDiscountItem);
    }

    public int GetDiscountedPrice(string itemName, int basePrice)
    {
        float multiplier = 1f - (supplierDiscountLevel * 0.08f);
        if (IsDailyDiscountItem(itemName))
            multiplier *= (1f - dailyDiscountRate);
        return Mathf.Max(1, Mathf.RoundToInt(basePrice * multiplier));
    }

    public float GetTruckSpeedMultiplier()
    {
        return 1f + (truckSpeedLevel * 0.20f);
    }

    public float GetWeatherSlowdownMitigation()
    {
        // Mengurangi dampak pelambatan hujan/longsor hingga 45% di Lv 3
        return truckSpeedLevel * 0.15f;
    }

    public float GetUnloadWaitMultiplier()
    {
        return Mathf.Max(0.32f, 1f - (unloadSpeedLevel * 0.22f));
    }

    public float GetShopMoveSpeedMultiplier()
    {
        return 1f + (shopSpeedLevel * 0.15f);
    }

    public int GetLevel(UpgradeType type)
    {
        switch (type)
        {
            case UpgradeType.TruckSpeed: return truckSpeedLevel;
            case UpgradeType.UnloadSpeed: return unloadSpeedLevel;
            case UpgradeType.ShopSpeed: return shopSpeedLevel;
            case UpgradeType.SupplierDiscount: return supplierDiscountLevel;
            default: return 0;
        }
    }

    public int GetNextCost(UpgradeType type)
    {
        int lvl = GetLevel(type);
        if (lvl >= MaxLevel) return -1;
        switch (type)
        {
            case UpgradeType.TruckSpeed: return TruckCosts[lvl];
            case UpgradeType.UnloadSpeed: return UnloadCosts[lvl];
            case UpgradeType.ShopSpeed: return ShopCosts[lvl];
            case UpgradeType.SupplierDiscount: return SupplierCosts[lvl];
            default: return -1;
        }
    }

    public bool TryPurchaseUpgrade(UpgradeType type)
    {
        if (GameManager.Instance == null) return false;
        int cost = GetNextCost(type);
        if (cost < 0 || GameManager.Instance.currentMoney < cost) return false;

        GameManager.Instance.currentMoney -= cost;
        switch (type)
        {
            case UpgradeType.TruckSpeed: truckSpeedLevel++; break;
            case UpgradeType.UnloadSpeed: unloadSpeedLevel++; break;
            case UpgradeType.ShopSpeed: shopSpeedLevel++; break;
            case UpgradeType.SupplierDiscount: supplierDiscountLevel++; break;
        }

        HUDManager hud = FindFirstObjectByType<HUDManager>();
        if (hud != null) hud.UpdateHUD();

        FloatingFeedback.SpawnScreenText("UPGRADE BERHASIL!", new Color(0.35f, 0.95f, 0.45f), new Vector2(0f, 130f), 36);
        RefreshUpgradeModal();
        return true;
    }

    // =========================================================================
    // PROCEDURAL COZY UPGRADE MODAL (aman tanpa modifikasi scene/prefab)
    // =========================================================================
    public void OpenUpgradeModal(Transform parentCanvas)
    {
        if (parentCanvas == null) return;
        if (upgradeModal == null)
        {
            BuildUpgradeModal(parentCanvas);
        }
        else if (upgradeModal.transform.parent != parentCanvas)
        {
            upgradeModal.transform.SetParent(parentCanvas, false);
        }

        upgradeModal.SetActive(true);
        upgradeModal.transform.SetAsLastSibling();
        RefreshUpgradeModal();
    }

    public void CloseUpgradeModal()
    {
        if (upgradeModal != null)
            upgradeModal.SetActive(false);
    }

    void BuildUpgradeModal(Transform parentCanvas)
    {
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        upgradeModal = new GameObject("PoskoUpgradeModal", typeof(RectTransform), typeof(Image));
        upgradeModal.transform.SetParent(parentCanvas, false);
        RectTransform rootRt = upgradeModal.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;
        upgradeModal.GetComponent<Image>().color = new Color(0.10f, 0.08f, 0.06f, 0.72f);

        GameObject card = new GameObject("UpgradeCard", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(upgradeModal.transform, false);
        RectTransform cardRt = card.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(680f, 510f);
        card.GetComponent<Image>().color = new Color(0.96f, 0.92f, 0.84f, 1f);

        // Header
        CreateLabel(card.transform, "UPGRADE POSKO & ARMADA", font, 26, FontStyle.Bold,
            new Color(0.24f, 0.16f, 0.10f), new Vector2(0f, 210f), new Vector2(600f, 44f), TextAnchor.MiddleCenter);

        txtModalMoney = CreateLabel(card.transform, "Kas Posko: $300", font, 19, FontStyle.Bold,
            new Color(0.20f, 0.48f, 0.25f), new Vector2(0f, 170f), new Vector2(400f, 34f), TextAnchor.MiddleCenter);

        UpgradeType[] types = {
            UpgradeType.TruckSpeed,
            UpgradeType.UnloadSpeed,
            UpgradeType.ShopSpeed,
            UpgradeType.SupplierDiscount
        };

        for (int i = 0; i < 4; i++)
        {
            float y = 98f - i * 82f;
            GameObject row = new GameObject($"Row_{types[i]}", typeof(RectTransform), typeof(Image));
            row.transform.SetParent(card.transform, false);
            RectTransform rowRt = row.GetComponent<RectTransform>();
            rowRt.anchorMin = new Vector2(0.5f, 0.5f);
            rowRt.anchorMax = new Vector2(0.5f, 0.5f);
            rowRt.anchoredPosition = new Vector2(0f, y);
            rowRt.sizeDelta = new Vector2(610f, 70f);
            row.GetComponent<Image>().color = new Color(0.91f, 0.85f, 0.74f, 1f);

            rowTitles[i] = CreateLabel(row.transform, "", font, 18, FontStyle.Bold,
                new Color(0.22f, 0.15f, 0.10f), new Vector2(-80f, 14f), new Vector2(420f, 28f), TextAnchor.MiddleLeft);
            rowDescs[i] = CreateLabel(row.transform, "", font, 14, FontStyle.Normal,
                new Color(0.38f, 0.30f, 0.22f), new Vector2(-80f, -14f), new Vector2(420f, 26f), TextAnchor.MiddleLeft);

            UpgradeType capturedType = types[i];
            Button btn = CreateButton(row.transform, "$100", font, new Color(0.26f, 0.55f, 0.32f),
                new Vector2(215f, 0f), new Vector2(145f, 44f), out Text btnLabel);
            btn.onClick.AddListener(() => TryPurchaseUpgrade(capturedType));
            rowButtons[i] = btn;
            rowButtonLabels[i] = btnLabel;
        }

        // Tombol Tutup
        Button closeBtn = CreateButton(card.transform, "TUTUP", font, new Color(0.68f, 0.30f, 0.24f),
            new Vector2(0f, -214f), new Vector2(200f, 44f), out _);
        closeBtn.onClick.AddListener(CloseUpgradeModal);
    }

    void RefreshUpgradeModal()
    {
        if (upgradeModal == null || GameManager.Instance == null) return;

        int money = GameManager.Instance.currentMoney;
        if (txtModalMoney != null)
            txtModalMoney.text = $"Kas Posko: ${money}";

        UpdateRow(0, UpgradeType.TruckSpeed, "Mesin Truk Turbo", "+20% kecepatan truk & tahan pelambatan cuaca");
        UpdateRow(1, UpgradeType.UnloadSpeed, "Tim Bongkar Cepat", "-22% waktu bongkar muat di desa bencana");
        UpdateRow(2, UpgradeType.ShopSpeed, "Sepatu & Troli Gesit", "+15% kecepatan gerak saat belanja di Shop");
        UpdateRow(3, UpgradeType.SupplierDiscount, "Koneksi Supplier", "Diskon permanen 8% per level di Shop");
    }

    void UpdateRow(int idx, UpgradeType type, string title, string desc)
    {
        int lvl = GetLevel(type);
        int cost = GetNextCost(type);
        string pips = "";
        for (int p = 0; p < MaxLevel; p++) pips += (p < lvl) ? "★" : "☆";

        if (rowTitles[idx] != null) rowTitles[idx].text = $"{title}  {pips}  (Lv {lvl}/{MaxLevel})";
        if (rowDescs[idx] != null) rowDescs[idx].text = desc;

        if (rowButtons[idx] != null && rowButtonLabels[idx] != null)
        {
            if (cost < 0)
            {
                rowButtonLabels[idx].text = "MAX";
                rowButtons[idx].interactable = false;
            }
            else
            {
                rowButtonLabels[idx].text = $"BELI ${cost}";
                rowButtons[idx].interactable = GameManager.Instance != null && GameManager.Instance.currentMoney >= cost;
            }
        }
    }

    static Text CreateLabel(Transform parent, string text, Font font, int fontSize, FontStyle style, Color color, Vector2 pos, Vector2 size, TextAnchor align)
    {
        GameObject go = new GameObject("Label", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Text t = go.GetComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = fontSize;
        t.fontStyle = style;
        t.color = color;
        t.alignment = align;
        return t;
    }

    static Button CreateButton(Transform parent, string label, Font font, Color bgColor, Vector2 pos, Vector2 size, out Text labelText)
    {
        GameObject go = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = go.GetComponent<Image>();
        img.color = bgColor;

        labelText = CreateLabel(go.transform, label, font, 16, FontStyle.Bold, Color.white, Vector2.zero, size, TextAnchor.MiddleCenter);
        return go.GetComponent<Button>();
    }
}

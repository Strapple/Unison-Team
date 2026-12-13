using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Nourish.CozyRedesign.Editor
{
    public static class UnslopResultSceneTool
    {
        private const string GameplayScenePath = "Assets/Scenes/Gameplay.unity";

        private static Color Hex(string h, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString(h, out Color c);
            c.a = alpha;
            return c;
        }

        [MenuItem("Nourish/Unslop Result Scene (SummaryPanel + TamatPanel)")]
        public static void ApplyUnslopPolish()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != GameplayScenePath)
            {
                scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);
            }

            GameObject summaryPanel = FindInScene(scene, "SummaryPanel");
            GameObject tamatPanel = FindInScene(scene, "TamatPanel");

            if (summaryPanel == null)
            {
                Debug.LogError("[UnslopResultSceneTool] SummaryPanel not found in Gameplay.unity!");
                return;
            }

            PolishSummaryPanel(summaryPanel);

            if (tamatPanel != null)
            {
                PolishTamatPanel(tamatPanel);
            }

            // Layout verification pass (temporarily activate to force Canvas layout & check all key sizes)
            VerifyLayoutSizes(summaryPanel, tamatPanel);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[UnslopResultSceneTool] Unslop polish applied cleanly to SummaryPanel and TamatPanel in Gameplay.unity.");
        }

        private static void PolishSummaryPanel(GameObject summaryPanel)
        {
            var bgImg = summaryPanel.GetComponent<UnityEngine.UI.Image>();
            if (bgImg != null) bgImg.color = Hex("#F5F1E8");

            var popup = summaryPanel.GetComponent<UIPopupJuice>();
            if (popup != null)
            {
                popup.useCalmEase = true;
                popup.startScaleMultiplier = 0.97f;
                popup.duration = 0.24f;
                popup.fadeAlpha = true;
                EditorUtility.SetDirty(popup);
            }

            TuneButtonJuice(summaryPanel);

            var shell = summaryPanel.transform.Find("WartaPosko_Shell");
            if (shell == null) return;

            // --- 1. SIDEBAR (Calm dark forest-charcoal, no busy stripes, no 4-color rainbow emblem) ---
            var sidebar = shell.Find("Portal_Sidebar") as RectTransform;
            if (sidebar != null)
            {
                sidebar.anchorMin = new Vector2(0f, 0f);
                sidebar.anchorMax = new Vector2(0f, 1f);
                sidebar.pivot = new Vector2(0f, 0.5f);
                sidebar.anchoredPosition = Vector2.zero;
                sidebar.sizeDelta = new Vector2(312f, 0f);

                var sbImg = sidebar.GetComponent<UnityEngine.UI.Image>();
                if (sbImg != null)
                {
                    sbImg.sprite = null;
                    sbImg.color = Hex("#222B26");
                }

                SetStretchTopText(sidebar.Find("Txt_Brand"), 28, 28, 32, 36, "Warta Posko", 28, Hex("#F7F3EA"), TextAnchor.MiddleLeft);
                SetStretchTopText(sidebar.Find("Txt_BrandSub"), 28, 28, 68, 24, "Buletin Posko Desa", 15, Hex("#B7C0B9"), TextAnchor.MiddleLeft);

                // Quiet editorial masthead emblem
                var emblem = sidebar.Find("Portal_Emblem") as RectTransform;
                if (emblem != null)
                {
                    emblem.anchorMin = new Vector2(0.5f, 1f);
                    emblem.anchorMax = new Vector2(0.5f, 1f);
                    emblem.pivot = new Vector2(0.5f, 1f);
                    emblem.anchoredPosition = new Vector2(0, -116);
                    emblem.sizeDelta = new Vector2(256, 136);
                    SetColor(emblem, "#2B3630");

                    SetChildActive(emblem, "Tile_0", false);
                    SetChildActive(emblem, "Tile_1", false);
                    SetChildActive(emblem, "Tile_3", false);

                    var tile2 = emblem.Find("Tile_2") as RectTransform;
                    if (tile2 != null)
                    {
                        tile2.gameObject.SetActive(true);
                        tile2.anchorMin = new Vector2(0.5f, 0.5f);
                        tile2.anchorMax = new Vector2(0.5f, 0.5f);
                        tile2.pivot = new Vector2(0.5f, 0.5f);
                        tile2.anchoredPosition = new Vector2(0, 20);
                        tile2.sizeDelta = new Vector2(224, 48);
                        var t2Img = tile2.GetComponent<UnityEngine.UI.Image>();
                        if (t2Img != null) t2Img.color = new Color(0, 0, 0, 0);

                        var t2Txt = tile2.Find("Txt")?.GetComponent<UnityEngine.UI.Text>();
                        if (t2Txt != null)
                        {
                            t2Txt.text = "Edisi 02";
                            t2Txt.fontSize = 30;
                            t2Txt.color = Hex("#F7F3EA");
                            t2Txt.alignment = TextAnchor.MiddleCenter;
                        }
                    }

                    // Signature editorial hairline rule
                    var ruleTr = emblem.Find("EditorialRule") as RectTransform;
                    if (ruleTr == null)
                    {
                        var ruleGo = new GameObject("EditorialRule", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                        ruleGo.transform.SetParent(emblem, false);
                        ruleTr = ruleGo.GetComponent<RectTransform>();
                    }
                    ruleTr.anchorMin = new Vector2(0.5f, 0.5f);
                    ruleTr.anchorMax = new Vector2(0.5f, 0.5f);
                    ruleTr.pivot = new Vector2(0.5f, 0.5f);
                    ruleTr.anchoredPosition = new Vector2(0, -12);
                    ruleTr.sizeDelta = new Vector2(184, 2);
                    var ruleImg = ruleTr.GetComponent<UnityEngine.UI.Image>();
                    if (ruleImg != null)
                    {
                        ruleImg.color = Hex("#4E7D5C");
                        ruleImg.raycastTarget = false;
                    }

                    SetStretchBottomText(emblem.Find("Txt_Edisi"), 16, 16, 16, 24, "Edisi harian", 15, Hex("#9CA8A0"), TextAnchor.MiddleCenter);
                }

                // Sidebar Tabs
                var tabUtama = sidebar.Find("Btn_TabUtama") as RectTransform;
                if (tabUtama != null)
                {
                    tabUtama.anchorMin = new Vector2(0.5f, 1f);
                    tabUtama.anchorMax = new Vector2(0.5f, 1f);
                    tabUtama.pivot = new Vector2(0.5f, 1f);
                    tabUtama.anchoredPosition = new Vector2(0, -284);
                    tabUtama.sizeDelta = new Vector2(264, 56);
                    SetColor(tabUtama, "#F7F3EA");
                    SetStretchFullText(tabUtama.Find("Txt"), 20, 20, 4, 4, "Laporan Utama", 20, Hex("#1F2622"), TextAnchor.MiddleLeft);
                }

                var tabKomentar = sidebar.Find("Btn_TabKomentar") as RectTransform;
                if (tabKomentar != null)
                {
                    tabKomentar.anchorMin = new Vector2(0.5f, 1f);
                    tabKomentar.anchorMax = new Vector2(0.5f, 1f);
                    tabKomentar.pivot = new Vector2(0.5f, 1f);
                    tabKomentar.anchoredPosition = new Vector2(0, -352);
                    tabKomentar.sizeDelta = new Vector2(264, 56);
                    SetColor(tabKomentar, "#2B3630");
                    SetChildActive(tabKomentar, "BaruPill", false);
                    SetStretchFullText(tabKomentar.Find("Txt"), 20, 20, 4, 4, "Komentar Warga", 20, Hex("#D6D2C7"), TextAnchor.MiddleLeft);
                }

                var footer = sidebar.Find("SidebarFooterPill") as RectTransform;
                if (footer != null)
                {
                    footer.anchorMin = new Vector2(0.5f, 0f);
                    footer.anchorMax = new Vector2(0.5f, 0f);
                    footer.pivot = new Vector2(0.5f, 0f);
                    footer.anchoredPosition = new Vector2(0, 32);
                    footer.sizeDelta = new Vector2(264, 44);
                    SetColor(footer, "#2B3630");
                    SetStretchFullText(footer.Find("Txt_SidebarDay"), 16, 16, 4, 4, "Posko Desa · Hari ke-2", 15, Hex("#B7C0B9"), TextAnchor.MiddleCenter);
                }
            }

            // --- 2. MAIN EDITORIAL AREA ---
            var main = shell.Find("Portal_Main") as RectTransform;
            if (main == null) return;

            main.anchorMin = Vector2.zero;
            main.anchorMax = Vector2.one;
            main.pivot = new Vector2(0.5f, 0.5f);
            main.offsetMin = new Vector2(344, 28);
            main.offsetMax = new Vector2(-32, -32);

            // Top dateline
            var dayPill = main.Find("ActiveDayPill") as RectTransform;
            if (dayPill != null)
            {
                dayPill.anchorMin = new Vector2(0f, 1f);
                dayPill.anchorMax = new Vector2(0f, 1f);
                dayPill.pivot = new Vector2(0f, 1f);
                dayPill.anchoredPosition = new Vector2(0, 0);
                dayPill.sizeDelta = new Vector2(124, 36);
                SetColor(dayPill, "#E9E3D6");
                SetStretchFullText(dayPill.Find("Txt_ActiveDay"), 8, 8, 2, 2, "Edisi 02", 15, Hex("#57605B"), TextAnchor.MiddleCenter);
            }

            SetStretchTopText(main.Find("Txt_TopTag"), 140, 0, 6, 24, "Buletin Harian Posko Desa", 15, Hex("#78807B"), TextAnchor.MiddleLeft);

            // --- 2A. PANEL UTAMA ---
            var utama = main.Find("Panel_Utama") as RectTransform;
            if (utama != null)
            {
                utama.anchorMin = Vector2.zero;
                utama.anchorMax = Vector2.one;
                utama.pivot = new Vector2(0.5f, 0.5f);
                utama.offsetMin = new Vector2(0, 84);
                utama.offsetMax = new Vector2(0, -52);

                var bigNum = utama.Find("Txt_BigIssueNum") as RectTransform;
                if (bigNum != null)
                {
                    bigNum.anchorMin = new Vector2(0f, 1f);
                    bigNum.anchorMax = new Vector2(0f, 1f);
                    bigNum.pivot = new Vector2(0f, 1f);
                    bigNum.anchoredPosition = new Vector2(0, 4);
                    bigNum.sizeDelta = new Vector2(160, 108);
                    ApplyTextStyle(bigNum, null, 92, Hex("#1F2622"), TextAnchor.MiddleLeft);
                }

                // Crisp 4px vertical editorial rule
                var bar = utama.Find("AmberBar") as RectTransform;
                if (bar != null)
                {
                    bar.anchorMin = new Vector2(0f, 1f);
                    bar.anchorMax = new Vector2(0f, 1f);
                    bar.pivot = new Vector2(0f, 1f);
                    bar.anchoredPosition = new Vector2(168, -12);
                    bar.sizeDelta = new Vector2(4, 84);
                    SetColor(bar, "#3B7A54");
                }

                var issueSub = utama.Find("Txt_IssueSub") as RectTransform;
                if (issueSub != null)
                {
                    issueSub.anchorMin = new Vector2(0f, 1f);
                    issueSub.anchorMax = new Vector2(0f, 1f);
                    issueSub.pivot = new Vector2(0f, 1f);
                    issueSub.anchoredPosition = new Vector2(4, -112);
                    issueSub.sizeDelta = new Vector2(204, 28);
                    ApplyTextStyle(issueSub, "Hari ke-2", 20, Hex("#57605B"), TextAnchor.MiddleLeft);
                }

                // StampCard
                var stamp = utama.Find("StampCard") as RectTransform;
                if (stamp != null)
                {
                    stamp.anchorMin = new Vector2(0f, 1f);
                    stamp.anchorMax = new Vector2(0f, 1f);
                    stamp.pivot = new Vector2(0f, 1f);
                    stamp.anchoredPosition = new Vector2(0, -156);
                    stamp.sizeDelta = new Vector2(216, 148);
                    SetColor(stamp, "#FDFBF7");

                    SetStretchTopText(stamp.Find("Lbl"), 20, 20, 16, 22, "Status hari", 15, Hex("#78807B"), TextAnchor.MiddleLeft);
                    SetStretchTopText(stamp.Find("Txt_StampStatus"), 20, 20, 42, 32, null, 24, Hex("#A83E32"), TextAnchor.MiddleLeft);
                    SetStretchBottomText(stamp.Find("Txt_StampNote"), 20, 20, 16, 56, null, 15, Hex("#57605B"), TextAnchor.UpperLeft);
                }

                // HeroHeadlineCard
                var heroCard = utama.Find("HeroHeadlineCard") as RectTransform;
                if (heroCard != null)
                {
                    heroCard.anchorMin = new Vector2(0f, 1f);
                    heroCard.anchorMax = new Vector2(1f, 1f);
                    heroCard.pivot = new Vector2(0.5f, 1f);
                    heroCard.offsetMin = new Vector2(240, -304);
                    heroCard.offsetMax = new Vector2(0, 0);
                    SetColor(heroCard, "#FDFBF7");

                    var heroBanner = heroCard.Find("HeroBanner") as RectTransform;
                    if (heroBanner != null)
                    {
                        heroBanner.anchorMin = new Vector2(0f, 1f);
                        heroBanner.anchorMax = new Vector2(1f, 1f);
                        heroBanner.pivot = new Vector2(0.5f, 1f);
                        heroBanner.offsetMin = new Vector2(12, -200);
                        heroBanner.offsetMax = new Vector2(-12, -12);
                        SetColor(heroBanner, "#27362F");

                        SetChildActive(heroBanner, "HeroSticker", false);
                        SetStretchFullText(heroBanner.Find("Txt_HeroHeadline"), 28, 28, 20, 20, null, 32, Hex("#F7F3EA"), TextAnchor.MiddleLeft);
                    }

                    SetStretchBottomText(heroCard.Find("Txt_HeroSummary"), 28, 96, 16, 72, null, 18, Hex("#57605B"), TextAnchor.MiddleLeft);

                    var heroArrow = heroCard.Find("Btn_HeroArrow") as RectTransform;
                    if (heroArrow != null)
                    {
                        heroArrow.anchorMin = new Vector2(1f, 0f);
                        heroArrow.anchorMax = new Vector2(1f, 0f);
                        heroArrow.pivot = new Vector2(1f, 0f);
                        heroArrow.anchoredPosition = new Vector2(-24, 24);
                        heroArrow.sizeDelta = new Vector2(48, 48);
                        SetColor(heroArrow, "#EFEAE0");
                        SetStretchFullText(heroArrow.Find("Txt"), 0, 0, 0, 0, "›", 28, Hex("#1F2622"), TextAnchor.MiddleCenter);
                    }
                }

                // Asymmetric 56/44 bottom cards
                var finance = utama.Find("Bento_Finance") as RectTransform;
                if (finance != null)
                {
                    finance.anchorMin = new Vector2(0f, 0f);
                    finance.anchorMax = new Vector2(0.56f, 1f);
                    finance.pivot = new Vector2(0.5f, 0.5f);
                    finance.offsetMin = new Vector2(0, 0);
                    finance.offsetMax = new Vector2(-12, -328);
                    SetColor(finance, "#FDFBF7");

                    SetStretchTopText(finance.Find("Sub"), 24, 148, 20, 22, "Keuangan", 15, Hex("#78807B"), TextAnchor.MiddleLeft);
                    SetStretchTopText(finance.Find("Title"), 24, 148, 44, 32, "Neraca Posko Harian", 24, Hex("#1F2622"), TextAnchor.MiddleLeft);

                    var badge = finance.Find("FinanceBadge") as RectTransform;
                    if (badge != null)
                    {
                        badge.anchorMin = new Vector2(1f, 1f);
                        badge.anchorMax = new Vector2(1f, 1f);
                        badge.pivot = new Vector2(1f, 1f);
                        badge.anchoredPosition = new Vector2(-24, -24);
                        badge.sizeDelta = new Vector2(108, 36);
                        var bt = badge.Find("Txt")?.GetComponent<UnityEngine.UI.Text>();
                        if (bt != null) bt.fontSize = 16;
                    }

                    var kpiM = finance.Find("KPI_Missions") as RectTransform;
                    if (kpiM != null)
                    {
                        kpiM.anchorMin = new Vector2(0f, 1f);
                        kpiM.anchorMax = new Vector2(0.5f, 1f);
                        kpiM.pivot = new Vector2(0.5f, 1f);
                        kpiM.offsetMin = new Vector2(24, -176);
                        kpiM.offsetMax = new Vector2(-8, -96);
                        SetColor(kpiM, "#F5F1E8");
                        SetStretchTopText(kpiM.Find("Lbl"), 16, 16, 12, 20, "Misi selesai", 15, Hex("#78807B"), TextAnchor.MiddleLeft);
                        SetStretchBottomText(kpiM.Find("Val"), 16, 16, 12, 32, null, 22, Hex("#1F2622"), TextAnchor.MiddleLeft);
                    }

                    var kpiB = finance.Find("KPI_Balance") as RectTransform;
                    if (kpiB != null)
                    {
                        kpiB.anchorMin = new Vector2(0.5f, 1f);
                        kpiB.anchorMax = new Vector2(1f, 1f);
                        kpiB.pivot = new Vector2(0.5f, 1f);
                        kpiB.offsetMin = new Vector2(8, -176);
                        kpiB.offsetMax = new Vector2(-24, -96);
                        SetColor(kpiB, "#F5F1E8");
                        SetStretchTopText(kpiB.Find("Lbl"), 16, 16, 12, 20, "Saldo kas", 15, Hex("#78807B"), TextAnchor.MiddleLeft);
                        SetStretchBottomText(kpiB.Find("Val"), 16, 16, 12, 32, null, 24, Hex("#2E6F49"), TextAnchor.MiddleLeft);
                    }

                    var ledger = finance.Find("LedgerBox") as RectTransform;
                    if (ledger != null)
                    {
                        ledger.anchorMin = Vector2.zero;
                        ledger.anchorMax = Vector2.one;
                        ledger.pivot = new Vector2(0.5f, 0.5f);
                        ledger.offsetMin = new Vector2(24, 24);
                        ledger.offsetMax = new Vector2(-24, -192);
                        SetColor(ledger, "#F5F1E8");

                        SetStretchTopText(ledger.Find("Txt_MissionTitle"), 20, 20, 16, 28, null, 15, Hex("#57605B"), TextAnchor.MiddleLeft);
                        SetStretchTopText(ledger.Find("Txt_Cost"), 20, 20, 52, 30, null, 19, Hex("#A83E32"), TextAnchor.MiddleLeft);
                        SetStretchTopText(ledger.Find("Txt_Revenue"), 20, 20, 88, 30, null, 19, Hex("#1F2622"), TextAnchor.MiddleLeft);
                        SetStretchBottomText(ledger.Find("Txt_Profit"), 20, 20, 16, 36, null, 24, Hex("#1F2622"), TextAnchor.MiddleLeft);
                    }
                }

                var trust = utama.Find("Bento_Trust") as RectTransform;
                if (trust != null)
                {
                    trust.anchorMin = new Vector2(0.56f, 0f);
                    trust.anchorMax = new Vector2(1f, 1f);
                    trust.pivot = new Vector2(0.5f, 0.5f);
                    trust.offsetMin = new Vector2(12, 0);
                    trust.offsetMax = new Vector2(0, -328);
                    SetColor(trust, "#FDFBF7");

                    SetStretchTopText(trust.Find("Sub"), 24, 152, 20, 22, "Kepercayaan warga", 15, Hex("#78807B"), TextAnchor.MiddleLeft);
                    SetStretchTopText(trust.Find("Title"), 24, 152, 44, 32, "Skor Desa", 24, Hex("#1F2622"), TextAnchor.MiddleLeft);

                    var deltaBig = trust.Find("Txt_TrustDeltaBig") as RectTransform;
                    if (deltaBig != null)
                    {
                        deltaBig.anchorMin = new Vector2(1f, 1f);
                        deltaBig.anchorMax = new Vector2(1f, 1f);
                        deltaBig.pivot = new Vector2(1f, 1f);
                        deltaBig.anchoredPosition = new Vector2(-24, -24);
                        deltaBig.sizeDelta = new Vector2(132, 48);
                        ApplyTextStyle(deltaBig, null, 34, Hex("#A83E32"), TextAnchor.MiddleRight);
                    }

                    var meter = trust.Find("TrustMeterBox") as RectTransform;
                    if (meter != null)
                    {
                        meter.anchorMin = new Vector2(0f, 1f);
                        meter.anchorMax = new Vector2(1f, 1f);
                        meter.pivot = new Vector2(0.5f, 1f);
                        meter.offsetMin = new Vector2(24, -224);
                        meter.offsetMax = new Vector2(-24, -96);
                        SetColor(meter, "#F5F1E8");

                        SetStretchTopFractionText(meter.Find("Lbl"), 0f, 0.52f, 20, 4, 16, 22, "Skor saat ini", 15, Hex("#78807B"), TextAnchor.MiddleLeft);
                        SetStretchTopFractionText(meter.Find("Txt_TrustScore"), 0.48f, 1f, 4, 20, 16, 24, null, 18, Hex("#2E6F49"), TextAnchor.MiddleRight);

                        var track = meter.Find("BarTrack") as RectTransform;
                        if (track != null)
                        {
                            track.anchorMin = new Vector2(0f, 1f);
                            track.anchorMax = new Vector2(1f, 1f);
                            track.pivot = new Vector2(0.5f, 1f);
                            track.offsetMin = new Vector2(20, -68);
                            track.offsetMax = new Vector2(-20, -56);
                            SetColor(track, "#E3DDD0");

                            var fill = track.Find("BarFill") as RectTransform;
                            if (fill != null)
                            {
                                fill.anchorMin = Vector2.zero;
                                fill.anchorMax = Vector2.one;
                                fill.offsetMin = Vector2.zero;
                                fill.offsetMax = Vector2.zero;
                                SetColor(fill, "#3B7A54");
                            }
                        }

                        SetStretchBottomText(meter.Find("Txt_Trust"), 20, 20, 16, 28, null, 16, Hex("#57605B"), TextAnchor.MiddleLeft);
                    }

                    var quote = trust.Find("TrustQuoteBox") as RectTransform;
                    if (quote != null)
                    {
                        quote.anchorMin = new Vector2(0f, 0f);
                        quote.anchorMax = new Vector2(1f, 0f);
                        quote.pivot = new Vector2(0.5f, 0f);
                        quote.offsetMin = new Vector2(24, 24);
                        quote.offsetMax = new Vector2(-24, 176);
                        SetColor(quote, "#F3EFE6");

                        SetStretchTopText(quote.Find("Txt_Quote"), 20, 20, 16, 72, null, 18, Hex("#2E3A33"), TextAnchor.UpperLeft);

                        var openFeed = quote.Find("Btn_OpenFeed") as RectTransform;
                        if (openFeed != null)
                        {
                            openFeed.anchorMin = new Vector2(1f, 0f);
                            openFeed.anchorMax = new Vector2(1f, 0f);
                            openFeed.pivot = new Vector2(1f, 0f);
                            openFeed.anchoredPosition = new Vector2(-20, 16);
                            openFeed.sizeDelta = new Vector2(168, 40);
                            SetColor(openFeed, "#E6E0D3");
                            SetStretchFullText(openFeed.Find("Txt"), 8, 8, 4, 4, "Lihat komentar", 15, Hex("#1F2622"), TextAnchor.MiddleCenter);
                        }
                    }
                }
            }

            // --- 2B. PANEL KOMENTAR (Clean editorial cards, no empty pastel ThumbBoxes, no Baru ribbons) ---
            var komentar = main.Find("Panel_Komentar") as RectTransform;
            if (komentar != null)
            {
                komentar.anchorMin = Vector2.zero;
                komentar.anchorMax = Vector2.one;
                komentar.pivot = new Vector2(0.5f, 0.5f);
                komentar.offsetMin = new Vector2(0, 84);
                komentar.offsetMax = new Vector2(0, -52);

                string[] cardNames = { "FeedCard_1", "FeedCard_2", "FeedCard_3" };
                for (int i = 0; i < cardNames.Length; i++)
                {
                    var card = komentar.Find(cardNames[i]) as RectTransform;
                    if (card == null) continue;

                    float top = i * 228f;
                    card.anchorMin = new Vector2(0f, 1f);
                    card.anchorMax = new Vector2(1f, 1f);
                    card.pivot = new Vector2(0.5f, 1f);
                    card.offsetMin = new Vector2(0, -(top + 212f));
                    card.offsetMax = new Vector2(0, -top);
                    SetColor(card, "#FDFBF7");

                    SetChildActive(card, "ThumbBox", false);

                    SetStretchTopText(card.Find("Txt_Title"), 28, 28, 24, 34, null, 24, Hex("#1F2622"), TextAnchor.MiddleLeft);
                    SetStretchTopText(card.Find("Txt_Excerpt"), 28, 28, 66, 84, null, 18, Hex("#57605B"), TextAnchor.UpperLeft);
                    SetStretchBottomFractionText(card.Find("Txt_Author"), 0f, 0.55f, 28, 8, 24, 28, null, 15, Hex("#1F2622"), TextAnchor.MiddleLeft);
                    SetStretchBottomFractionText(card.Find("Txt_Stats"), 0.55f, 1f, 8, 28, 24, 28, null, 15, Hex("#78807B"), TextAnchor.MiddleRight);
                }
            }

            // Primary action button
            var btnLanjut = main.Find("Btn_Lanjut") as RectTransform;
            if (btnLanjut != null)
            {
                btnLanjut.anchorMin = new Vector2(1f, 0f);
                btnLanjut.anchorMax = new Vector2(1f, 0f);
                btnLanjut.pivot = new Vector2(1f, 0f);
                btnLanjut.anchoredPosition = Vector2.zero;
                btnLanjut.sizeDelta = new Vector2(304, 60);
                SetColor(btnLanjut, "#3B7A54");
                var t = btnLanjut.GetComponentInChildren<UnityEngine.UI.Text>(true);
                if (t != null)
                {
                    t.text = "Lanjut ke Hari Berikutnya";
                    t.fontSize = 20;
                    t.color = Hex("#FDFBF7");
                }
            }
        }

        private static void PolishTamatPanel(GameObject tamatPanel)
        {
            var rt = tamatPanel.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(880, 680);
            }

            SetColor(tamatPanel.transform, "#FDFBF7");

            var popup = tamatPanel.GetComponent<UIPopupJuice>();
            if (popup != null)
            {
                popup.useCalmEase = true;
                popup.startScaleMultiplier = 0.97f;
                popup.duration = 0.24f;
                popup.fadeAlpha = true;
                EditorUtility.SetDirty(popup);
            }

            TuneButtonJuice(tamatPanel);

            var headerBand = tamatPanel.transform.Find("Cozy_TamatHeader") as RectTransform;
            if (headerBand != null)
            {
                headerBand.anchorMin = new Vector2(0f, 1f);
                headerBand.anchorMax = new Vector2(1f, 1f);
                headerBand.pivot = new Vector2(0.5f, 1f);
                headerBand.offsetMin = new Vector2(16, -184);
                headerBand.offsetMax = new Vector2(-16, -16);
                SetColor(headerBand, "#EAF1EC");
            }

            // Header & Subtitle cleanly inside the header band (fixes clipping at y=390!)
            SetCenteredText(tamatPanel.transform.Find("Txt_TamatHeader"), new Vector2(0, 260), new Vector2(760, 56), "Tugas Posko Selesai", 40, Hex("#1F2622"));
            SetCenteredText(tamatPanel.transform.Find("Txt_TamatSubtitle"), new Vector2(0, 200), new Vector2(760, 44), "Seluruh hari distribusi bantuan telah dituntaskan", 20, Hex("#57605B"));

            var statsBox = tamatPanel.transform.Find("Cozy_TamatStats") as RectTransform;
            if (statsBox != null)
            {
                statsBox.anchorMin = new Vector2(0.5f, 0.5f);
                statsBox.anchorMax = new Vector2(0.5f, 0.5f);
                statsBox.pivot = new Vector2(0.5f, 0.5f);
                statsBox.anchoredPosition = new Vector2(0, -16);
                statsBox.sizeDelta = new Vector2(784, 272);
                SetColor(statsBox, "#F5F1E8");
            }

            SetCenteredText(tamatPanel.transform.Find("Txt_TamatSuccess"), new Vector2(0, 64), new Vector2(700, 56), "Misi terselesaikan: 0", 24, Hex("#2E6F49"));
            SetCenteredText(tamatPanel.transform.Find("Txt_TamatWrong"), new Vector2(0, -16), new Vector2(700, 56), "Barang tidak tepat: 0", 24, Hex("#A83E32"));
            SetCenteredText(tamatPanel.transform.Find("Txt_TamatAbandoned"), new Vector2(0, -96), new Vector2(700, 56), "Misi terlewat: 0", 24, Hex("#57605B"));

            var btnMenu = tamatPanel.transform.Find("Btn_MainMenu") as RectTransform;
            if (btnMenu != null)
            {
                btnMenu.anchorMin = new Vector2(0.5f, 0.5f);
                btnMenu.anchorMax = new Vector2(0.5f, 0.5f);
                btnMenu.pivot = new Vector2(0.5f, 0.5f);
                btnMenu.anchoredPosition = new Vector2(0, -256);
                btnMenu.sizeDelta = new Vector2(304, 60);
                SetColor(btnMenu, "#3B7A54");
                var t = btnMenu.GetComponentInChildren<UnityEngine.UI.Text>(true);
                if (t != null)
                {
                    t.text = "Kembali ke Menu Utama";
                    t.fontSize = 20;
                    t.color = Hex("#FDFBF7");
                }
            }
        }

        private static void VerifyLayoutSizes(GameObject summaryPanel, GameObject tamatPanel)
        {
            bool prevSum = summaryPanel.activeSelf;
            bool prevTam = tamatPanel != null && tamatPanel.activeSelf;

            summaryPanel.SetActive(true);
            if (tamatPanel != null) tamatPanel.SetActive(true);
            Canvas.ForceUpdateCanvases();

            int zeroCount = 0;
            foreach (var rt in summaryPanel.GetComponentsInChildren<RectTransform>(false))
            {
                if (rt.rect.width <= 0 || rt.rect.height <= 0)
                {
                    zeroCount++;
                    Debug.LogWarning($"[UnslopVerify] Zero-size rect in SummaryPanel: {rt.name} ({rt.rect.size})");
                }
            }

            if (tamatPanel != null)
            {
                foreach (var rt in tamatPanel.GetComponentsInChildren<RectTransform>(false))
                {
                    if (rt.rect.width <= 0 || rt.rect.height <= 0)
                    {
                        zeroCount++;
                        Debug.LogWarning($"[UnslopVerify] Zero-size rect in TamatPanel: {rt.name} ({rt.rect.size})");
                    }
                }
            }

            summaryPanel.SetActive(prevSum);
            if (tamatPanel != null) tamatPanel.SetActive(prevTam);
            Debug.Log($"[UnslopVerify] Layout verification finished. Zero-size active rects: {zeroCount}.");
        }

        private static void TuneButtonJuice(GameObject root)
        {
            foreach (var bj in root.GetComponentsInChildren<UIButtonJuice>(true))
            {
                bj.hoverScale = 1.015f;
                bj.pressedScale = 0.975f;
                bj.animSpeed = 18f;
                EditorUtility.SetDirty(bj);
            }
        }

        private static void SetColor(Transform tr, string hex)
        {
            if (tr == null) return;
            var img = tr.GetComponent<UnityEngine.UI.Image>();
            if (img != null) img.color = Hex(hex);
        }

        private static void SetChildActive(Transform parent, string name, bool active)
        {
            var c = parent.Find(name);
            if (c != null) c.gameObject.SetActive(active);
        }

        private static void ApplyTextStyle(Transform tr, string newText, int fontSize, Color color, TextAnchor align)
        {
            var txt = tr.GetComponent<UnityEngine.UI.Text>();
            if (txt == null) return;
            if (newText != null) txt.text = newText;
            txt.fontSize = fontSize;
            txt.color = color;
            txt.alignment = align;
        }

        private static void SetStretchFullText(Transform tr, float left, float right, float top, float bottom, string newText, int fontSize, Color color, TextAnchor align)
        {
            var rt = tr as RectTransform;
            if (rt == null) return;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            ApplyTextStyle(tr, newText, fontSize, color, align);
        }

        private static void SetStretchTopText(Transform tr, float left, float right, float top, float height, string newText, int fontSize, Color color, TextAnchor align)
        {
            var rt = tr as RectTransform;
            if (rt == null) return;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(left, -(top + height));
            rt.offsetMax = new Vector2(-right, -top);
            ApplyTextStyle(tr, newText, fontSize, color, align);
        }

        private static void SetStretchBottomText(Transform tr, float left, float right, float bottom, float height, string newText, int fontSize, Color color, TextAnchor align)
        {
            var rt = tr as RectTransform;
            if (rt == null) return;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, bottom + height);
            ApplyTextStyle(tr, newText, fontSize, color, align);
        }

        private static void SetStretchTopFractionText(Transform tr, float minX, float maxX, float left, float right, float top, float height, string newText, int fontSize, Color color, TextAnchor align)
        {
            var rt = tr as RectTransform;
            if (rt == null) return;
            rt.anchorMin = new Vector2(minX, 1f);
            rt.anchorMax = new Vector2(maxX, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(left, -(top + height));
            rt.offsetMax = new Vector2(-right, -top);
            ApplyTextStyle(tr, newText, fontSize, color, align);
        }

        private static void SetStretchBottomFractionText(Transform tr, float minX, float maxX, float left, float right, float bottom, float height, string newText, int fontSize, Color color, TextAnchor align)
        {
            var rt = tr as RectTransform;
            if (rt == null) return;
            rt.anchorMin = new Vector2(minX, 0f);
            rt.anchorMax = new Vector2(maxX, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, bottom + height);
            ApplyTextStyle(tr, newText, fontSize, color, align);
        }

        private static void SetCenteredText(Transform tr, Vector2 pos, Vector2 size, string newText, int fontSize, Color color)
        {
            var rt = tr as RectTransform;
            if (rt == null) return;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            ApplyTextStyle(tr, newText, fontSize, color, TextAnchor.MiddleCenter);
        }

        private static GameObject FindInScene(UnityEngine.SceneManagement.Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                {
                    if (tr.name == name) return tr.gameObject;
                }
            }
            return null;
        }
    }
}

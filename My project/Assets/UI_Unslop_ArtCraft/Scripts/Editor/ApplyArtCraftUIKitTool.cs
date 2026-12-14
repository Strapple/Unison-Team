using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Nourish.ArtCraft.Editor
{
    public static class ApplyArtCraftUIKitTool
    {
        private const string GameplayScenePath = "Assets/Scenes/Gameplay.unity";
        private const string MainMenuScenePath = "Assets/Scenes/Main Menu.unity";
        private const string SpritesDir = "Assets/UI_Unslop_ArtCraft/Sprites";
        private const string DisplayFontPath = "Assets/UI_CozyRedesign/Fonts/Fredoka-700.ttf";
        private const string BodyFontPath = "Assets/UI_CozyRedesign/Fonts/Nunito-700.ttf";

        private static Font fDisplay, fBody;
        private static Sprite sPanel, sButton, sPill;
        private static Sprite sPangan, sKesehatan, sBangunan, sDarurat;
        private static Sprite sMoney, sTrust, sClock, sCalendar;
        private static Sprite sReport, sGuidebook, sShop, sSetting;
        private static Sprite sTruck, sCheck, sClose, sStar;
        private static Sprite sDispTrack, sDispRing, sDispCore, sDispExcl, sDispPulse;
        private static Sprite sExpand, sCollapse;
        private static Sprite sMoneyBill, sTrustHappy, sTrustSmile, sTrustNeutral, sTrustSad;
        private static Sprite sSliderCapsule, sDayBadgePill;
        private static Sprite sClockFace, sClockHour, sClockMin, sClockPin;

        private static Color Hex(string h, float a = 1f)
        {
            ColorUtility.TryParseHtmlString(h, out Color c);
            c.a = a;
            return c;
        }

        [MenuItem("Nourish/Apply ArtCraft Icon-First UI Kit")]
        public static void ApplyAll()
        {
            ConfigureExportedSprites();
            LoadKitAssets();

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != GameplayScenePath)
                scene = EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            // 1. Wire Dispatch Radial Map Pins on CozyQuestMarkerOverlay + MissionTimer
            WireDispatchMapPins(scene);

            // 2. Restore clean modern fonts (Fredoka-700 + Nunito-700) & ArtCraft icons across all gameplay canvases
            ApplyFontsAndIconsAcrossCanvases(scene);

            // 2b. Apply Cozy Rounded Pill TopBar (Money Bill + Dynamic Trust Faces + Smooth Capsule Bar + Animated Analog Clock)
            GameObject topBar = FindInScene(scene, "TopBar");
            if (topBar != null) ApplyCozyTopBar(topBar);

            // 2c. Add Expand/Collapse toggle & scroll feed wiring to CommentBox
            GameObject commentBox = FindInScene(scene, "CommentBox");
            if (commentBox != null) PolishCommentBox(commentBox);

            // 2d. Upgrade opening MissionListPanel & MissionDetailPanel (Canvas_Menu) to ArtCraft Posko Briefing look
            GameObject canvasMenu = FindInScene(scene, "Canvas_Menu");
            if (canvasMenu != null) PolishOpeningMenuPanels(canvasMenu);

            // 2e. Upgrade QuestPopupPanel Selected Item Boxes (fix squashed icons with crisp 1:1 ArtCraft category icons)
            PolishSelectedItemBoxes();

            // 3. Compact Single-Page Warta Posko (SummaryPanel) + Matching TamatPanel (Page 4 of FigCraft kit)
            GameObject summaryPanel = FindInScene(scene, "SummaryPanel");
            GameObject tamatPanel = FindInScene(scene, "TamatPanel");
            if (summaryPanel != null) ApplyCompactWartaPosko(summaryPanel);
            if (tamatPanel != null) ApplyCompactTamat(tamatPanel);

            // 4. Trim verbose TutorialUI text box into clean compact bubble
            GameObject tutorialUI = FindInScene(scene, "TutorialUI");
            if (tutorialUI != null) PolishTutorialOverlay(tutorialUI);

            // 5. Calm & fix DisasterAlertBanner layout (zero button overlap, clean margins below Frostpunk clock)
            foreach (var banner in Object.FindObjectsByType<DisasterAlertBanner>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                PolishDisasterAlertBanner(banner);
            }

            // 6. Calm button juice across scene
            foreach (var bj in Object.FindObjectsByType<UIButtonJuice>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                bj.hoverScale = 1.02f;
                bj.pressedScale = 0.97f;
                bj.animSpeed = 18f;
                EditorUtility.SetDirty(bj);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            // 7. Upgrade Main Menu.unity buttons & device-confirm panel to ArtCraft UI Kit, then return to Gameplay.unity
            ApplyMainMenuButtonsInternal();
            if (EditorSceneManager.GetActiveScene().path != GameplayScenePath)
                EditorSceneManager.OpenScene(GameplayScenePath, OpenSceneMode.Single);

            AssetDatabase.SaveAssets();

            Debug.Log("[ApplyArtCraftUIKitTool] Applied ArtCraft UI Kit, Heartbeat Dispatch pins, Opening Briefing UI, and Main Menu buttons cleanly.");
        }

        [MenuItem("Nourish/Apply ArtCraft Main Menu Buttons")]
        public static void ApplyMainMenuOnly()
        {
            ConfigureExportedSprites();
            LoadKitAssets();
            string prevScene = EditorSceneManager.GetActiveScene().path;
            ApplyMainMenuButtonsInternal();
            if (!string.IsNullOrEmpty(prevScene) && prevScene != MainMenuScenePath)
                EditorSceneManager.OpenScene(prevScene, OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureExportedSprites()
        {
            if (!Directory.Exists(SpritesDir)) return;

            string[] files = Directory.GetFiles(SpritesDir, "*.png");
            foreach (string rawPath in files)
            {
                string assetPath = rawPath.Replace("\\", "/");
                var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;

                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }
                if (!importer.alphaIsTransparency)
                {
                    importer.alphaIsTransparency = true;
                    changed = true;
                }
                if (importer.mipmapEnabled)
                {
                    importer.mipmapEnabled = false;
                    changed = true;
                }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    changed = true;
                }

                // 9-slice borders for scalable 2x retina frames (spritePixelsToUnits = 200 renders 2x borders at exact 1x logical UI size)
                Vector4 targetBorder = Vector4.zero;
                float targetPpu = 100f;
                if (assetPath.EndsWith("UI_PanelFrame.png"))
                {
                    targetBorder = new Vector4(48, 48, 48, 48);
                    targetPpu = 200f;
                }
                else if (assetPath.EndsWith("UI_ButtonFrame.png"))
                {
                    targetBorder = new Vector4(44, 52, 44, 44);
                    targetPpu = 200f;
                }
                else if (assetPath.EndsWith("UI_PillFrame.png"))
                {
                    // Clean 12px-radius pill exported at 2x (256x80): border 30px @ PPU 200 = 15px logical -> never pinches pointy!
                    targetBorder = new Vector4(30, 30, 30, 30);
                    targetPpu = 200f;
                }
                else if (assetPath.EndsWith("UI_SliderCapsule.png"))
                {
                    // Zero vertical border so capsule stretches cleanly to any height (10px-20px) without ever pinching pointy!
                    targetBorder = new Vector4(24, 0, 24, 0);
                    targetPpu = 200f;
                }

                if (Mathf.Abs(importer.spritePixelsToUnits - targetPpu) > 0.01f)
                {
                    importer.spritePixelsToUnits = targetPpu;
                    changed = true;
                }

                if (targetBorder != Vector4.zero && importer.spriteBorder != targetBorder)
                {
                    importer.spriteBorder = targetBorder;
                    changed = true;
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static void LoadKitAssets()
        {
            fDisplay = AssetDatabase.LoadAssetAtPath<Font>(DisplayFontPath);
            fBody = AssetDatabase.LoadAssetAtPath<Font>(BodyFontPath);

            sPanel = LoadSp("UI_PanelFrame.png");
            sButton = LoadSp("UI_ButtonFrame.png");
            sPill = LoadSp("UI_PillFrame.png");

            sPangan = LoadSp("Icon_Pangan.png");
            sKesehatan = LoadSp("Icon_Kesehatan.png");
            sBangunan = LoadSp("Icon_Bangunan.png");
            sDarurat = LoadSp("Icon_Darurat.png");

            sMoney = LoadSp("Icon_Money.png");
            sTrust = LoadSp("Icon_Trust.png");
            sClock = LoadSp("Icon_Clock.png");
            sCalendar = LoadSp("Icon_Calendar.png");

            sReport = LoadSp("Icon_Report.png");
            sGuidebook = LoadSp("Icon_Guidebook.png");
            sShop = LoadSp("Icon_Shop.png");
            sSetting = LoadSp("Icon_Setting.png");

            sTruck = LoadSp("Icon_Truck.png");
            sCheck = LoadSp("Icon_Check.png");
            sClose = LoadSp("Icon_Close.png");
            sStar = LoadSp("Icon_Star.png");

            sDispTrack = LoadSp("Dispatch_Track.png");
            sDispRing = LoadSp("Dispatch_RingFill.png");
            sDispCore = LoadSp("Dispatch_Core.png");
            sDispExcl = LoadSp("Dispatch_Excl.png");
            sDispPulse = LoadSp("Dispatch_PulseRing.png");
            sExpand = LoadSp("Icon_Expand.png");
            sCollapse = LoadSp("Icon_Collapse.png");
            sMoneyBill = LoadSp("Icon_MoneyBill.png");
            sTrustHappy = LoadSp("Icon_Trust_Happy.png");
            sTrustSmile = LoadSp("Icon_Trust_Smile.png");
            sTrustNeutral = LoadSp("Icon_Trust_Neutral.png");
            sTrustSad = LoadSp("Icon_Trust_Sad.png");
            sSliderCapsule = LoadSp("UI_SliderCapsule.png");
            sDayBadgePill = LoadSp("UI_DayBadgePill.png");
            sClockFace = LoadSp("Clock_FaceCozy.png");
            sClockHour = LoadSp("Clock_HourHand.png");
            sClockMin = LoadSp("Clock_MinuteHand.png");
            sClockPin = LoadSp("Clock_CenterPin.png");

            Sprite[] all = {
                sPanel, sButton, sPill,
                sPangan, sKesehatan, sBangunan, sDarurat,
                sMoney, sTrust, sClock, sCalendar,
                sReport, sGuidebook, sShop, sSetting,
                sTruck, sCheck, sClose, sStar,
                sDispTrack, sDispRing, sDispCore, sDispExcl, sDispPulse,
                sExpand, sCollapse,
                sMoneyBill, sTrustHappy, sTrustSmile, sTrustNeutral, sTrustSad,
                sSliderCapsule, sDayBadgePill,
                sClockFace, sClockHour, sClockMin, sClockPin
            };
            int loadedCount = 0;
            foreach (var sp in all) if (sp != null) loadedCount++;
            Debug.Log($"[ApplyArtCraftUIKitTool] Loaded {loadedCount}/{all.Length} ArtCraft sprites (DisplayFont={(fDisplay != null ? fDisplay.name : "NULL")}, BodyFont={(fBody != null ? fBody.name : "NULL")}).");
        }

        private static Sprite LoadSp(string filename) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{SpritesDir}/{filename}");

        private static void WireDispatchMapPins(UnityEngine.SceneManagement.Scene scene)
        {
            foreach (var timer in Object.FindObjectsByType<MissionTimer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                timer.useRadialMapCountdown = true;
                if (timer.timerContainer != null) timer.timerContainer.SetActive(false);
                EditorUtility.SetDirty(timer);
            }

            foreach (var overlay in Object.FindObjectsByType<CozyQuestMarkerOverlay>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                overlay.displayFont = fDisplay;
                overlay.bodyFont = fBody;
                overlay.dispatchTrackSprite = sDispTrack;
                overlay.dispatchRingFillSprite = sDispRing;
                overlay.dispatchCoreSprite = sDispCore;
                overlay.dispatchExclSprite = sDispExcl;
                overlay.dispatchPulseRingSprite = sDispPulse;
                overlay.iconCheckSprite = sCheck;
                overlay.panelFrameSprite = sPanel;
                overlay.iconPanganSprite = sPangan;
                overlay.iconKesehatanSprite = sKesehatan;
                overlay.iconBangunanSprite = sBangunan;
                overlay.iconDaruratSprite = sDarurat;
                EditorUtility.SetDirty(overlay);
            }
        }

        private static void ApplyFontsAndIconsAcrossCanvases(UnityEngine.SceneManagement.Scene scene)
        {
            string[] targetCanvases = { "Canvas_Menu", "Canvas_Gameplay", "Canvas_MiniGame", "Canvas_Tutorial" };
            int fontSwaps = 0;
            int iconSwaps = 0;

            foreach (string cName in targetCanvases)
            {
                GameObject canvasGo = FindInScene(scene, cName);
                if (canvasGo == null) continue;

                // 1. Typography: restore akaPosse (headings/numbers/buttons) + Evereast (short sublabels/descriptions)
                foreach (var txt in canvasGo.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                {
                    if (txt == null) continue;
                    string n = txt.gameObject.name.ToLower();
                    bool isButtonChild = txt.GetComponentInParent<UnityEngine.UI.Button>() != null;
                    bool isHeadingOrNumber = isButtonChild ||
                                             txt.fontSize >= 22 ||
                                             n.Contains("title") || n.Contains("header") || n.Contains("money") ||
                                             n.Contains("trust") || n.Contains("day") || n.Contains("val") ||
                                             n.Contains("num") || n.Contains("count") || n.Contains("time") ||
                                             n.Contains("brand") || n.Contains("headline") || n.Contains("profit");

                    Font chosen = isHeadingOrNumber ? (fDisplay != null ? fDisplay : fBody) : (fBody != null ? fBody : fDisplay);
                    if (chosen != null && txt.font != chosen)
                    {
                        txt.font = chosen;
                        fontSwaps++;
                    }
                }

                // 2. Replace old CozyRedesign icons & frames with unified ArtCraft FigCraft exports
                foreach (var img in canvasGo.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                {
                    if (img == null || img.sprite == null) continue;
                    string spName = img.sprite.name;

                    if (spName == "Icon_Money" && sMoneyBill != null) { img.sprite = sMoneyBill; img.color = Color.white; iconSwaps++; }
                    else if (spName == "Icon_Trust" && sTrustSmile != null) { img.sprite = sTrustSmile; img.color = Color.white; iconSwaps++; }
                    else if (spName == "Icon_Book" && sGuidebook != null) { img.sprite = sGuidebook; img.color = Color.white; iconSwaps++; }
                    else if (spName == "Icon_Report" && sReport != null) { img.sprite = sReport; img.color = Color.white; iconSwaps++; }
                    else if (spName == "Icon_Cart" && sShop != null) { img.sprite = sShop; img.color = Color.white; iconSwaps++; }
                    else if (spName == "Icon_Gear" && sSetting != null) { img.sprite = sSetting; img.color = Color.white; iconSwaps++; }
                    else if (spName == "CozyPanel_Cream" && sPanel != null) { img.sprite = sPanel; img.type = UnityEngine.UI.Image.Type.Sliced; iconSwaps++; }
                    else if (spName == "CozyCard_White" && sPanel != null) { img.sprite = sPanel; img.type = UnityEngine.UI.Image.Type.Sliced; iconSwaps++; }
                    else if (spName == "CozyButton_Tintable" && sButton != null) { img.sprite = sButton; img.type = UnityEngine.UI.Image.Type.Sliced; iconSwaps++; }
                    else if (spName == "CozyPill_Tintable" && sPill != null) { img.sprite = sPill; img.type = UnityEngine.UI.Image.Type.Sliced; iconSwaps++; }
                }

                // 3. Icon-first secondary HUD buttons in GameplayUI (hide redundant verbose text labels when an icon is already present)
                if (cName == "Canvas_Gameplay")
                {
                    var hudGo = canvasGo.transform.Find("GameplayUI");
                    if (hudGo != null)
                    {
                        foreach (var btn in hudGo.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                        {
                            string bn = btn.gameObject.name.ToLower();
                            if (bn.Contains("endday") || bn.Contains("akhiri") || bn.Contains("checkreport") || bn.Contains("dismiss")) continue;

                            Sprite matchedIcon = null;
                            if (bn.Contains("reportcard") || bn == "btn_report") matchedIcon = sReport;
                            else if (bn.Contains("guide") || bn.Contains("panduan") || bn.Contains("book")) matchedIcon = sGuidebook;
                            else if (bn.Contains("shop") || bn.Contains("toko") || bn.Contains("gudang")) matchedIcon = sShop;
                            else if (bn.Contains("setting") || bn.Contains("gear")) matchedIcon = sSetting;

                            if (matchedIcon != null)
                            {
                                ConvertToPureIconButton(btn, matchedIcon);
                                // Normalize HUD icon buttons to crisp uniform 76x76 squares with 1:1 scale
                                var brt = btn.GetComponent<RectTransform>();
                                if (brt != null)
                                {
                                    brt.localScale = Vector3.one;
                                    brt.sizeDelta = new Vector2(76f, 76f);
                                    if (bn.Contains("report"))
                                    {
                                        brt.anchoredPosition3D = new Vector3(28f, -24f, 0f);
                                        var notif = btn.transform.Find("Notif_Red") as RectTransform;
                                        if (notif != null)
                                        {
                                            notif.anchorMin = new Vector2(1f, 1f);
                                            notif.anchorMax = new Vector2(1f, 1f);
                                            notif.pivot = new Vector2(0.5f, 0.5f);
                                            notif.anchoredPosition = new Vector2(-6f, -6f);
                                            notif.sizeDelta = new Vector2(18f, 18f);
                                        }
                                    }
                                    else if (bn.Contains("setting"))
                                    {
                                        brt.anchoredPosition3D = new Vector3(-28f, -24f, 0f);
                                    }
                                    else if (bn.Contains("guide"))
                                    {
                                        brt.anchoredPosition3D = new Vector3(-28f, -112f, 0f);
                                    }
                                    else if (bn.Contains("shop"))
                                    {
                                        brt.anchoredPosition3D = new Vector3(-28f, -200f, 0f);
                                    }
                                }
                            }
                        }
                    }

                    // Also upgrade popup close buttons (Btn_Close, Btn_CloseEvent, Btn_CloseComment) to ArtCraft Icon_Close
                    foreach (var btn in canvasGo.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                    {
                        string bn = btn.gameObject.name.ToLower();
                        if (bn == "btn_close" || bn == "btn_closeevent" || bn == "btn_closecomment")
                        {
                            ConvertToPureIconButton(btn, sClose);
                            var brt = btn.GetComponent<RectTransform>();
                            if (brt != null) brt.localScale = Vector3.one;
                        }
                    }
                }
            }

            // 4. Upgrade Shop Needs pills icons (CozyShopNeedsPanel)
            foreach (var shopNeeds in Object.FindObjectsByType<CozyShopNeedsPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                AssignPillIcon(shopNeeds.pillPangan, sPangan, "Pangan");
                AssignPillIcon(shopNeeds.pillKesehatan, sKesehatan, "Obat");
                AssignPillIcon(shopNeeds.pillBangunan, sBangunan, "Bangunan");
                AssignPillIcon(shopNeeds.pillDarurat, sDarurat, "Darurat");
            }

            Debug.Log($"[ApplyArtCraftUIKitTool] Restored original fonts on {fontSwaps} Text nodes and upgraded {iconSwaps} sprites across Gameplay canvases.");
        }

        private static void ConvertToPureIconButton(UnityEngine.UI.Button btn, Sprite iconSprite)
        {
            if (btn == null || iconSprite == null) return;

            var bg = btn.GetComponent<UnityEngine.UI.Image>();
            if (bg != null && sButton != null)
            {
                bg.sprite = sButton;
                bg.type = UnityEngine.UI.Image.Type.Sliced;
                bg.color = Hex("#FAF4E6");
            }

            // Hide redundant text labels on pure icon buttons (keep object intact so nothing breaks)
            foreach (var t in btn.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                t.gameObject.SetActive(false);
            }

            // Find or create centered ArtCraft icon child
            Transform existingIcon = null;
            foreach (var img in btn.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            {
                if (img.gameObject == btn.gameObject) continue;
                string n = img.gameObject.name.ToLower();
                if (n.Contains("dot") || n.Contains("notif") || n.Contains("badge")) continue; // Keep notification red dot!
                existingIcon = img.transform;
                break;
            }

            UnityEngine.UI.Image iconImg;
            RectTransform iconRt;
            if (existingIcon != null)
            {
                iconImg = existingIcon.GetComponent<UnityEngine.UI.Image>();
                iconRt = existingIcon as RectTransform;
            }
            else
            {
                var icGo = new GameObject("ArtCraftIcon", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                icGo.transform.SetParent(btn.transform, false);
                iconRt = icGo.GetComponent<RectTransform>();
                iconImg = icGo.GetComponent<UnityEngine.UI.Image>();
            }

            iconImg.sprite = iconSprite;
            iconImg.color = Color.white;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.anchoredPosition = Vector2.zero;
            iconRt.sizeDelta = new Vector2(44f, 44f);
        }

        private static void AssignPillIcon(GameObject pillGo, Sprite iconSprite, string shortLabel)
        {
            if (pillGo == null || iconSprite == null) return;
            var bg = pillGo.GetComponent<UnityEngine.UI.Image>();
            if (bg != null && sPill != null)
            {
                bg.sprite = sPill;
                bg.type = UnityEngine.UI.Image.Type.Sliced;
                bg.color = Hex("#FAF4E6");
            }

            foreach (var img in pillGo.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            {
                if (img.gameObject == pillGo) continue;
                img.sprite = iconSprite;
                img.color = Color.white;
                img.preserveAspect = true;
                break;
            }

            foreach (var t in pillGo.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                t.text = shortLabel;
                if (fDisplay != null) t.font = fDisplay;
                t.color = Hex("#3B2F23");
            }
        }

        private static void ApplyCompactWartaPosko(GameObject summaryPanel)
        {
            // Dark warm backdrop veil behind centered compact single-page newspaper card
            var rootImg = summaryPanel.GetComponent<UnityEngine.UI.Image>();
            if (rootImg != null)
            {
                rootImg.sprite = null;
                rootImg.color = new Color(0.15f, 0.14f, 0.12f, 0.72f);
            }

            var shell = summaryPanel.transform.Find("WartaPosko_Shell") as RectTransform;
            if (shell == null) return;

            // Center WartaPosko_Shell as one crisp 1180x760 newspaper card (Page 4 design)
            shell.anchorMin = new Vector2(0.5f, 0.5f);
            shell.anchorMax = new Vector2(0.5f, 0.5f);
            shell.pivot = new Vector2(0.5f, 0.5f);
            shell.anchoredPosition = Vector2.zero;
            shell.sizeDelta = new Vector2(1180f, 760f);

            var shellBg = shell.GetComponent<UnityEngine.UI.Image>();
            if (shellBg == null) shellBg = shell.gameObject.AddComponent<UnityEngine.UI.Image>();
            ApplyFrameSprite(shellBg, sPanel, "#FAF4E6");

            // Transform Portal_Sidebar into sleek top Masthead Bar (#26302A)
            var sidebar = shell.Find("Portal_Sidebar") as RectTransform;
            if (sidebar != null)
            {
                sidebar.anchorMin = new Vector2(0f, 1f);
                sidebar.anchorMax = new Vector2(1f, 1f);
                sidebar.pivot = new Vector2(0.5f, 1f);
                sidebar.offsetMin = new Vector2(4f, -92f);
                sidebar.offsetMax = new Vector2(-4f, -4f);
                var sbImg = sidebar.GetComponent<UnityEngine.UI.Image>();
                if (sbImg != null)
                {
                    sbImg.sprite = null;
                    sbImg.color = Hex("#26302A");
                }

                // Masthead title on left
                SetStretchTopText(sidebar.Find("Txt_Brand"), 32, 420, 22, 44, "WARTA POSKO", 32, Hex("#FAF4E6"), fDisplay, TextAnchor.MiddleLeft);
                SetChildActive(sidebar, "Txt_BrandSub", false);
                SetChildActive(sidebar, "Portal_Emblem", false);
                SetChildActive(sidebar, "Btn_TabUtama", false);
                SetChildActive(sidebar, "Btn_TabKomentar", false);

                // Edition pill on right of masthead
                var footer = sidebar.Find("SidebarFooterPill") as RectTransform;
                if (footer != null)
                {
                    footer.gameObject.SetActive(true);
                    footer.anchorMin = new Vector2(1f, 0.5f);
                    footer.anchorMax = new Vector2(1f, 0.5f);
                    footer.pivot = new Vector2(1f, 0.5f);
                    footer.anchoredPosition = new Vector2(-32, 0);
                    footer.sizeDelta = new Vector2(228, 44);
                    ApplyFrameSprite(footer.GetComponent<UnityEngine.UI.Image>(), sPill, "#FAF4E6");
                    SetStretchFullText(footer.Find("Txt_SidebarDay"), 12, 12, 2, 2, "Edisi 01 · Hari 1", 18, Hex("#3B2F23"), fDisplay, TextAnchor.MiddleCenter);
                }
            }

            // Portal_Main fills below the 92px Masthead
            var main = shell.Find("Portal_Main") as RectTransform;
            if (main == null) return;
            main.anchorMin = Vector2.zero;
            main.anchorMax = Vector2.one;
            main.pivot = new Vector2(0.5f, 0.5f);
            main.offsetMin = new Vector2(36, 28);
            main.offsetMax = new Vector2(-36, -112);

            SetChildActive(main, "ActiveDayPill", false);
            SetChildActive(main, "Txt_TopTag", false);
            SetChildActive(main, "Panel_Komentar", false);

            var utama = main.Find("Panel_Utama") as RectTransform;
            if (utama != null)
            {
                utama.gameObject.SetActive(true);
                utama.anchorMin = Vector2.zero;
                utama.anchorMax = Vector2.one;
                utama.pivot = new Vector2(0.5f, 0.5f);
                utama.offsetMin = new Vector2(0, 88);
                utama.offsetMax = Vector2.zero;

                SetChildActive(utama, "Txt_BigIssueNum", false);
                SetChildActive(utama, "AmberBar", false);
                SetChildActive(utama, "Txt_IssueSub", false);

                // 1. Top Headline Band (full width, clean parchment inset + 1 headline + 1 status pill)
                var heroCard = utama.Find("HeroHeadlineCard") as RectTransform;
                if (heroCard != null)
                {
                    heroCard.anchorMin = new Vector2(0f, 1f);
                    heroCard.anchorMax = new Vector2(1f, 1f);
                    heroCard.pivot = new Vector2(0.5f, 1f);
                    heroCard.offsetMin = new Vector2(0, -104);
                    heroCard.offsetMax = Vector2.zero;
                    ApplyFrameSprite(heroCard.GetComponent<UnityEngine.UI.Image>(), sPanel, "#EFE6D2");

                    var heroBanner = heroCard.Find("HeroBanner") as RectTransform;
                    if (heroBanner != null)
                    {
                        heroBanner.anchorMin = Vector2.zero;
                        heroBanner.anchorMax = Vector2.one;
                        heroBanner.offsetMin = new Vector2(24, 12);
                        heroBanner.offsetMax = new Vector2(-200, -12);
                        var hbImg = heroBanner.GetComponent<UnityEngine.UI.Image>();
                        if (hbImg != null) { hbImg.sprite = null; hbImg.color = new Color(0, 0, 0, 0); }
                        SetChildActive(heroBanner, "HeroSticker", false);
                        SetStretchFullText(heroBanner.Find("Txt_HeroHeadline"), 0, 0, 0, 0, "Bantuan tiba tepat waktu, warga mulai tenang", 28, Hex("#3B2F23"), fDisplay, TextAnchor.MiddleLeft);
                    }

                    SetChildActive(heroCard, "Txt_HeroSummary", false);
                    SetChildActive(heroCard, "Btn_HeroArrow", false);
                }

                    // Reposition StampCard cleanly as the single status pill inside right side of Headline Band!
                var stamp = utama.Find("StampCard") as RectTransform;
                if (stamp != null)
                {
                    stamp.gameObject.SetActive(true);
                    stamp.anchorMin = new Vector2(1f, 1f);
                    stamp.anchorMax = new Vector2(1f, 1f);
                    stamp.pivot = new Vector2(1f, 1f);
                    stamp.anchoredPosition = new Vector2(-24, -28);
                    stamp.sizeDelta = new Vector2(156, 48);
                    stamp.SetAsLastSibling();
                    ApplyFrameSprite(stamp.GetComponent<UnityEngine.UI.Image>(), sPill, "#E5F0E6");
                    SetChildActive(stamp, "Lbl", false);
                    SetChildActive(stamp, "Txt_StampNote", false);
                    SetStretchFullText(stamp.Find("Txt_StampStatus"), 8, 8, 2, 2, "Terkendali", 19, Hex("#4B7F52"), fDisplay, TextAnchor.MiddleCenter);
                }

                // 2. Middle 3-Card Visual Stat Row: [Misi Selesai] [Kas Posko] [Trust Warga]
                var finance = utama.Find("Bento_Finance") as RectTransform;
                if (finance != null)
                {
                    finance.anchorMin = new Vector2(0f, 1f);
                    finance.anchorMax = new Vector2(0.66f, 1f);
                    finance.pivot = new Vector2(0.5f, 1f);
                    finance.offsetMin = new Vector2(0, -332);
                    finance.offsetMax = new Vector2(-12, -128);
                    var fImg = finance.GetComponent<UnityEngine.UI.Image>();
                    if (fImg != null) { fImg.sprite = null; fImg.color = new Color(0, 0, 0, 0); }

                    SetChildActive(finance, "Sub", false);
                    SetChildActive(finance, "Title", false);
                    SetChildActive(finance, "LedgerBox", false);

                    // Left card: Misi Selesai
                    var kpiM = finance.Find("KPI_Missions") as RectTransform;
                    if (kpiM != null)
                    {
                        kpiM.anchorMin = new Vector2(0f, 0f);
                        kpiM.anchorMax = new Vector2(0.485f, 1f);
                        kpiM.offsetMin = Vector2.zero;
                        kpiM.offsetMax = Vector2.zero;
                        ApplyFrameSprite(kpiM.GetComponent<UnityEngine.UI.Image>(), sPanel, "#EFE6D2");
                        EnsureStatIcon(kpiM, "Icon_StatMissions", sCheck);
                        SetStretchTopText(kpiM.Find("Lbl"), 72, 16, 26, 28, "Misi Selesai", 17, Hex("#6E5C4A"), fBody, TextAnchor.MiddleLeft);
                        SetStretchBottomText(kpiM.Find("Val"), 24, 16, 48, 56, "4 / 5", 40, Hex("#3B2F23"), fDisplay, TextAnchor.MiddleLeft);
                    }

                    // Middle card: Kas Posko (0 -> currentMoney (+delta) count-up)
                    var kpiB = finance.Find("KPI_Balance") as RectTransform;
                    if (kpiB != null)
                    {
                        kpiB.anchorMin = new Vector2(0.515f, 0f);
                        kpiB.anchorMax = new Vector2(1f, 1f);
                        kpiB.offsetMin = Vector2.zero;
                        kpiB.offsetMax = Vector2.zero;
                        ApplyFrameSprite(kpiB.GetComponent<UnityEngine.UI.Image>(), sPanel, "#EFE6D2");
                        EnsureStatIcon(kpiB, "Icon_StatMoney", sMoneyBill != null ? sMoneyBill : sMoney);
                        SetStretchTopText(kpiB.Find("Lbl"), 72, 16, 26, 28, "Kas Posko", 17, Hex("#6E5C4A"), fBody, TextAnchor.MiddleLeft);
                        SetStretchBottomText(kpiB.Find("Val"), 24, 16, 48, 56, "$420  (+$120)", 34, Hex("#3B2F23"), fDisplay, TextAnchor.MiddleLeft);
                    }

                    // Keep FinanceBadge inactive by default since (+delta) renders inline right beside the animated total
                    var badge = finance.Find("FinanceBadge") as RectTransform;
                    if (badge != null)
                    {
                        badge.gameObject.SetActive(false);
                        ApplyFrameSprite(badge.GetComponent<UnityEngine.UI.Image>(), sPill, "#E5F0E6");
                    }
                }

                // Right card (3rd stat card): Trust Warga + Quote Strip below all 3!
                var trust = utama.Find("Bento_Trust") as RectTransform;
                if (trust != null)
                {
                    trust.anchorMin = new Vector2(0f, 0f);
                    trust.anchorMax = new Vector2(1f, 1f);
                    trust.pivot = new Vector2(0.5f, 0.5f);
                    trust.offsetMin = Vector2.zero;
                    trust.offsetMax = new Vector2(0, -128);
                    var tImg = trust.GetComponent<UnityEngine.UI.Image>();
                    if (tImg != null) { tImg.sprite = null; tImg.color = new Color(0, 0, 0, 0); }

                    SetChildActive(trust, "Sub", false);
                    SetChildActive(trust, "Title", false);

                    // TrustMeterBox becomes the 3rd stat card on the right (0.675 .. 1.0)
                    var meter = trust.Find("TrustMeterBox") as RectTransform;
                    if (meter != null)
                    {
                        meter.anchorMin = new Vector2(0.675f, 1f);
                        meter.anchorMax = new Vector2(1f, 1f);
                        meter.pivot = new Vector2(0.5f, 1f);
                        meter.offsetMin = new Vector2(0, -204);
                        meter.offsetMax = Vector2.zero;
                        ApplyFrameSprite(meter.GetComponent<UnityEngine.UI.Image>(), sPanel, "#EFE6D2");
                        EnsureStatIcon(meter, "Icon_StatTrust", sTrustSmile != null ? sTrustSmile : sTrust);
                        var wartaFaceTr = meter.Find("Icon_StatTrust");
                        var wartaFaceImg = wartaFaceTr != null ? wartaFaceTr.GetComponent<UnityEngine.UI.Image>() : null;

                        SetStretchTopText(meter.Find("Lbl"), 72, 24, 26, 28, "Trust Warga", 17, Hex("#6E5C4A"), fBody, TextAnchor.MiddleLeft);
                        SetChildActive(meter, "Txt_TrustScore", false);

                        var track = meter.Find("BarTrack") as RectTransform;
                        if (track != null)
                        {
                            track.anchorMin = new Vector2(0f, 0f);
                            track.anchorMax = new Vector2(1f, 0f);
                            track.pivot = new Vector2(0.5f, 0f);
                            track.offsetMin = new Vector2(24, 24);
                            track.offsetMax = new Vector2(-24, 36);
                            var trImg = track.GetComponent<UnityEngine.UI.Image>();
                            if (trImg != null)
                            {
                                if (sSliderCapsule != null) { trImg.sprite = sSliderCapsule; trImg.type = UnityEngine.UI.Image.Type.Sliced; }
                                trImg.color = Hex("#DDD3C0");
                            }
                            // Mask clips BarFill cleanly to the rounded capsule track at any percentage (even 1%-5%!)
                            var mask = track.GetComponent<UnityEngine.UI.Mask>();
                            if (mask == null) mask = track.gameObject.AddComponent<UnityEngine.UI.Mask>();
                            mask.showMaskGraphic = true;

                            foreach (var fillImg in track.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                            {
                                if (fillImg.gameObject == track.gameObject) continue;
                                var frt = fillImg.rectTransform;
                                frt.anchorMin = Vector2.zero;
                                frt.anchorMax = Vector2.one;
                                frt.offsetMin = Vector2.zero;
                                frt.offsetMax = Vector2.zero;
                                if (sSliderCapsule != null) fillImg.sprite = sSliderCapsule; // Non-null white sprite required for Image.Type.Filled; clipped cleanly by BarTrack Mask!
                                fillImg.type = UnityEngine.UI.Image.Type.Filled;
                                fillImg.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal;
                                fillImg.fillOrigin = 0;
                            }
                        }
                        SetChildActive(meter, "Txt_Trust", false);

                        // Wire dynamic Trust face icon on WartaPoskoController
                        var wartaCtrl = summaryPanel.GetComponent<WartaPoskoController>();
                        if (wartaCtrl != null)
                        {
                            wartaCtrl.imgTrustFaceIcon = wartaFaceImg;
                            wartaCtrl.trustHappySprite = sTrustHappy;
                            wartaCtrl.trustSmileSprite = sTrustSmile;
                            wartaCtrl.trustNeutralSprite = sTrustNeutral;
                            wartaCtrl.trustSadSprite = sTrustSad;
                            EditorUtility.SetDirty(wartaCtrl);
                        }
                    }

                    // Position Txt_TrustDeltaBig ON TOP inside the Trust card (0% -> 70% (+20%))
                    var deltaBig = trust.Find("Txt_TrustDeltaBig") as RectTransform;
                    if (deltaBig != null)
                    {
                        deltaBig.gameObject.SetActive(true);
                        deltaBig.anchorMin = new Vector2(0.675f, 1f);
                        deltaBig.anchorMax = new Vector2(1f, 1f);
                        deltaBig.pivot = new Vector2(0.5f, 1f);
                        deltaBig.offsetMin = new Vector2(24, -142);
                        deltaBig.offsetMax = new Vector2(-16, -80);
                        deltaBig.SetAsLastSibling();
                        ApplyTextStyle(deltaBig, "70%  (+20%)", 34, Hex("#3B2F23"), fDisplay, TextAnchor.MiddleLeft);
                    }

                    // 3. Full-width 1-line Resident Quote Strip below the 3 stat cards
                    var quote = trust.Find("TrustQuoteBox") as RectTransform;
                    if (quote != null)
                    {
                        quote.anchorMin = new Vector2(0f, 1f);
                        quote.anchorMax = new Vector2(1f, 1f);
                        quote.pivot = new Vector2(0.5f, 1f);
                        quote.offsetMin = new Vector2(0, -312);
                        quote.offsetMax = new Vector2(0, -228);
                        ApplyFrameSprite(quote.GetComponent<UnityEngine.UI.Image>(), sPanel, "#F2ECE0");

                        SetStretchFullText(quote.Find("Txt_Quote"), 28, 28, 12, 12, "\"Truk datang tepat waktu dengan barang yang dibutuhkan warga.\"  —  Bu Sari", 18, Hex("#3B2F23"), fBody, TextAnchor.MiddleLeft);
                        SetChildActive(quote, "Btn_OpenFeed", false);
                    }
                }
            }

            // Primary Lanjut button (bottom-right, ArtCraft moss button frame)
            var btnLanjut = main.Find("Btn_Lanjut") as RectTransform;
            if (btnLanjut != null)
            {
                btnLanjut.anchorMin = new Vector2(1f, 0f);
                btnLanjut.anchorMax = new Vector2(1f, 0f);
                btnLanjut.pivot = new Vector2(1f, 0f);
                btnLanjut.anchoredPosition = Vector2.zero;
                btnLanjut.sizeDelta = new Vector2(280, 64);
                ApplyFrameSprite(btnLanjut.GetComponent<UnityEngine.UI.Image>(), sButton, "#4B7F52");
                var t = btnLanjut.GetComponentInChildren<UnityEngine.UI.Text>(true);
                if (t != null)
                {
                    t.text = "Lanjut";
                    t.fontSize = 24;
                    if (fDisplay != null) t.font = fDisplay;
                    t.color = Hex("#FAF4E6");
                }
            }
        }

        private static void ApplyCompactTamat(GameObject tamatPanel)
        {
            var rt = tamatPanel.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(680, 620);
            }
            ApplyFrameSprite(tamatPanel.GetComponent<UnityEngine.UI.Image>(), sPanel, "#FAF4E6");

            var headerBand = tamatPanel.transform.Find("Cozy_TamatHeader") as RectTransform;
            if (headerBand != null)
            {
                headerBand.anchorMin = new Vector2(0f, 1f);
                headerBand.anchorMax = new Vector2(1f, 1f);
                headerBand.pivot = new Vector2(0.5f, 1f);
                headerBand.offsetMin = new Vector2(8, -148);
                headerBand.offsetMax = new Vector2(-8, -8);
                var hImg = headerBand.GetComponent<UnityEngine.UI.Image>();
                if (hImg != null) { hImg.sprite = null; hImg.color = Hex("#E5F0E6"); }
            }

            SetCenteredText(tamatPanel.transform.Find("Txt_TamatHeader"), new Vector2(0, 248), new Vector2(600, 52), "Tugas Posko Selesai", 36, Hex("#3B2F23"), fDisplay);
            SetCenteredText(tamatPanel.transform.Find("Txt_TamatSubtitle"), new Vector2(0, 198), new Vector2(600, 36), "Desa Tirta Jaya", 18, Hex("#6E5C4A"), fBody);

            var statsBox = tamatPanel.transform.Find("Cozy_TamatStats") as RectTransform;
            if (statsBox != null)
            {
                statsBox.anchoredPosition = new Vector2(0, -8);
                statsBox.sizeDelta = new Vector2(600, 256);
                ApplyFrameSprite(statsBox.GetComponent<UnityEngine.UI.Image>(), sPanel, "#EFE6D2");
            }

            SetCenteredText(tamatPanel.transform.Find("Txt_TamatSuccess"), new Vector2(0, 64), new Vector2(540, 52), "Misi terselesaikan: 0", 24, Hex("#4B7F52"), fDisplay);
            SetCenteredText(tamatPanel.transform.Find("Txt_TamatWrong"), new Vector2(0, -8), new Vector2(540, 52), "Barang tidak tepat: 0", 24, Hex("#C95644"), fDisplay);
            SetCenteredText(tamatPanel.transform.Find("Txt_TamatAbandoned"), new Vector2(0, -80), new Vector2(540, 52), "Misi terlewat: 0", 24, Hex("#6E5C4A"), fDisplay);

            var btnMenu = tamatPanel.transform.Find("Btn_MainMenu") as RectTransform;
            if (btnMenu != null)
            {
                btnMenu.anchoredPosition = new Vector2(0, -236);
                btnMenu.sizeDelta = new Vector2(280, 64);
                ApplyFrameSprite(btnMenu.GetComponent<UnityEngine.UI.Image>(), sButton, "#4B7F52");
                var t = btnMenu.GetComponentInChildren<UnityEngine.UI.Text>(true);
                if (t != null)
                {
                    t.text = "Menu Utama";
                    t.fontSize = 24;
                    if (fDisplay != null) t.font = fDisplay;
                    t.color = Hex("#FAF4E6");
                }
            }
        }

        private static void ApplyCozyTopBar(GameObject topBar)
        {
            var rt = topBar.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -14f);
                rt.sizeDelta = new Vector2(820f, 134f);
            }

            // Remove/hide Frostpunk wing bar so TopBar matches Nourish's warm cozy rounded pill style
            var frostWing = topBar.transform.Find("Frost_WingBar");
            if (frostWing != null) Object.DestroyImmediate(frostWing.gameObject);

            // 1. Left Cozy Money Pill (matches cozy rounded pill design)
            var moneyPill = topBar.transform.Find("Cozy_MoneyPill") as RectTransform;
            if (moneyPill != null)
            {
                moneyPill.gameObject.SetActive(true);
                moneyPill.anchorMin = new Vector2(0.5f, 1f);
                moneyPill.anchorMax = new Vector2(0.5f, 1f);
                moneyPill.pivot = new Vector2(1f, 0.5f);
                moneyPill.anchoredPosition = new Vector2(-72f, -52f);
                moneyPill.sizeDelta = new Vector2(246f, 74f);
                ApplyFrameSprite(moneyPill.GetComponent<UnityEngine.UI.Image>(), sPanel, "#FAF4E6");
                // Hide old decorative circle behind icon since Icon_MoneyBill already includes the clean mint badge
                foreach (var childImg in moneyPill.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                {
                    if (childImg.gameObject != moneyPill.gameObject)
                        childImg.gameObject.SetActive(false);
                }
                foreach (var childTxt in moneyPill.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                {
                    childTxt.gameObject.SetActive(true);
                    if (fBody != null) childTxt.font = fBody;
                    childTxt.fontSize = 13;
                    childTxt.color = Hex("#6E5C4A");
                }
            }

            var imgMoney = topBar.transform.Find("Img_Money") as RectTransform;
            if (imgMoney != null)
            {
                imgMoney.SetAsLastSibling();
                imgMoney.anchorMin = new Vector2(0.5f, 1f);
                imgMoney.anchorMax = new Vector2(0.5f, 1f);
                imgMoney.pivot = new Vector2(0.5f, 0.5f);
                imgMoney.anchoredPosition = new Vector2(-280f, -52f);
                imgMoney.sizeDelta = new Vector2(50f, 50f);
                var im = imgMoney.GetComponent<UnityEngine.UI.Image>();
                if (im != null && sMoneyBill != null) { im.sprite = sMoneyBill; im.color = Color.white; im.preserveAspect = true; }
            }

            var txtMoney = topBar.transform.Find("Txt_Money") as RectTransform;
            if (txtMoney != null)
            {
                txtMoney.SetAsLastSibling();
                txtMoney.anchorMin = new Vector2(0.5f, 1f);
                txtMoney.anchorMax = new Vector2(0.5f, 1f);
                txtMoney.pivot = new Vector2(0.5f, 0.5f);
                txtMoney.anchoredPosition = new Vector2(-176f, -60f);
                txtMoney.sizeDelta = new Vector2(142f, 38f);
                ApplyTextStyle(txtMoney, null, 28, Hex("#3B2F23"), fDisplay, TextAnchor.MiddleLeft);
            }

            // 2. Right Cozy Trust Pill (with expressive dynamic smiley face + smooth volume-slider capsule bar)
            var trustPill = topBar.transform.Find("Cozy_TrustPill") as RectTransform;
            if (trustPill != null)
            {
                trustPill.gameObject.SetActive(true);
                trustPill.anchorMin = new Vector2(0.5f, 1f);
                trustPill.anchorMax = new Vector2(0.5f, 1f);
                trustPill.pivot = new Vector2(0f, 0.5f);
                trustPill.anchoredPosition = new Vector2(72f, -52f);
                trustPill.sizeDelta = new Vector2(316f, 74f);
                ApplyFrameSprite(trustPill.GetComponent<UnityEngine.UI.Image>(), sPanel, "#FAF4E6");
                foreach (var childImg in trustPill.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                {
                    if (childImg.gameObject != trustPill.gameObject)
                        childImg.gameObject.SetActive(false);
                }
                foreach (var childTxt in trustPill.GetComponentsInChildren<UnityEngine.UI.Text>(true))
                {
                    childTxt.gameObject.SetActive(true);
                    if (fBody != null) childTxt.font = fBody;
                    childTxt.fontSize = 13;
                    childTxt.color = Hex("#6E5C4A");
                }
            }

            var imgTrust = topBar.transform.Find("Img_Money (1)") as RectTransform;
            UnityEngine.UI.Image trustFaceImgComp = null;
            if (imgTrust != null)
            {
                imgTrust.SetAsLastSibling();
                imgTrust.anchorMin = new Vector2(0.5f, 1f);
                imgTrust.anchorMax = new Vector2(0.5f, 1f);
                imgTrust.pivot = new Vector2(0.5f, 0.5f);
                imgTrust.anchoredPosition = new Vector2(110f, -52f);
                imgTrust.sizeDelta = new Vector2(50f, 50f);
                trustFaceImgComp = imgTrust.GetComponent<UnityEngine.UI.Image>();
                if (trustFaceImgComp != null && sTrustSmile != null)
                {
                    trustFaceImgComp.sprite = sTrustSmile;
                    trustFaceImgComp.color = Color.white;
                    trustFaceImgComp.preserveAspect = true;
                }
            }

            var txtTrust = topBar.transform.Find("Txt_Trust") as RectTransform;
            if (txtTrust != null)
            {
                txtTrust.SetAsLastSibling();
                txtTrust.anchorMin = new Vector2(0.5f, 1f);
                txtTrust.anchorMax = new Vector2(0.5f, 1f);
                txtTrust.pivot = new Vector2(1f, 0.5f);
                txtTrust.anchoredPosition = new Vector2(368f, -37f);
                txtTrust.sizeDelta = new Vector2(90f, 28f);
                ApplyTextStyle(txtTrust, null, 22, Hex("#4B7F52"), fDisplay, TextAnchor.MiddleRight);
            }

            // Smooth rounded volume-slider style Trust progress bar (NO pointy ends!)
            var sliderTrust = topBar.transform.Find("Slider_Trust") as RectTransform;
            UnityEngine.UI.Image trustFillImgComp = null;
            if (sliderTrust != null)
            {
                sliderTrust.SetAsLastSibling();
                sliderTrust.anchorMin = new Vector2(0.5f, 1f);
                sliderTrust.anchorMax = new Vector2(0.5f, 1f);
                sliderTrust.pivot = new Vector2(0f, 0.5f);
                sliderTrust.anchoredPosition = new Vector2(146f, -64f);
                sliderTrust.sizeDelta = new Vector2(220f, 12f);

                var bgTr = sliderTrust.Find("Background") as RectTransform;
                if (bgTr != null)
                {
                    bgTr.anchorMin = Vector2.zero;
                    bgTr.anchorMax = Vector2.one;
                    bgTr.offsetMin = Vector2.zero;
                    bgTr.offsetMax = Vector2.zero;
                    var bgImg = bgTr.GetComponent<UnityEngine.UI.Image>();
                    if (bgImg != null)
                    {
                        if (sSliderCapsule != null) { bgImg.sprite = sSliderCapsule; bgImg.type = UnityEngine.UI.Image.Type.Sliced; }
                        bgImg.color = Hex("#E5DCCB");
                    }
                }

                var fillArea = sliderTrust.Find("Fill Area") as RectTransform;
                if (fillArea != null)
                {
                    fillArea.anchorMin = Vector2.zero;
                    fillArea.anchorMax = Vector2.one;
                    fillArea.offsetMin = Vector2.zero;
                    fillArea.offsetMax = Vector2.zero;

                    var fillTr = fillArea.Find("Fill") as RectTransform;
                    if (fillTr != null)
                    {
                        fillTr.offsetMin = Vector2.zero;
                        fillTr.offsetMax = Vector2.zero;
                        trustFillImgComp = fillTr.GetComponent<UnityEngine.UI.Image>();
                        if (trustFillImgComp != null)
                        {
                            if (sSliderCapsule != null) { trustFillImgComp.sprite = sSliderCapsule; trustFillImgComp.type = UnityEngine.UI.Image.Type.Sliced; }
                            trustFillImgComp.color = Hex("#4B7F52");
                        }
                    }
                }
            }

            // Wire dynamic Trust expressions + fill image on HUDManager
            foreach (var hud in Object.FindObjectsByType<HUDManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                hud.imgTrustFace = trustFaceImgComp;
                hud.imgTrustFill = trustFillImgComp;
                hud.trustHappySprite = sTrustHappy;
                hud.trustSmileSprite = sTrustSmile;
                hud.trustNeutralSprite = sTrustNeutral;
                hud.trustSadSprite = sTrustSad;
                EditorUtility.SetDirty(hud);
            }

            // 3. Center Cozy Animated Analog Clock (Clock_FaceCozy + animated HourHand + MinuteHand + CenterPin)
            var clockCircle = topBar.transform.Find("Cozy_ClockCircle") as RectTransform;
            if (clockCircle != null)
            {
                clockCircle.SetAsLastSibling();
                clockCircle.anchorMin = new Vector2(0.5f, 1f);
                clockCircle.anchorMax = new Vector2(0.5f, 1f);
                clockCircle.pivot = new Vector2(0.5f, 0.5f);
                clockCircle.anchoredPosition = new Vector2(0f, -54f);
                clockCircle.sizeDelta = new Vector2(114f, 114f);
                var ccImg = clockCircle.GetComponent<UnityEngine.UI.Image>();
                if (ccImg != null && sClockFace != null)
                {
                    ccImg.sprite = sClockFace;
                    ccImg.type = UnityEngine.UI.Image.Type.Simple;
                    ccImg.preserveAspect = true;
                    ccImg.color = Color.white;
                }

                // Subtle digital time label tucked cleanly in lower clock face behind hands
                var txtTime = topBar.transform.Find("Txt_Time") as RectTransform;
                if (txtTime != null)
                {
                    txtTime.SetAsLastSibling();
                    txtTime.anchorMin = new Vector2(0.5f, 1f);
                    txtTime.anchorMax = new Vector2(0.5f, 1f);
                    txtTime.pivot = new Vector2(0.5f, 0.5f);
                    txtTime.anchoredPosition = new Vector2(0f, -77f);
                    txtTime.sizeDelta = new Vector2(68f, 20f);
                    var tt = txtTime.GetComponent<UnityEngine.UI.Text>();
                    if (tt != null)
                    {
                        if (fDisplay != null) tt.font = fDisplay;
                        tt.fontSize = 13;
                        tt.color = Hex("#8A7762", 0.9f);
                        tt.alignment = TextAnchor.MiddleCenter;
                        tt.resizeTextForBestFit = false;
                    }
                }

                // Create/update concentric Hour Hand, Minute Hand, Center Pin inside Cozy_ClockCircle
                var hourRt = EnsureClockLayer(clockCircle, "Clock_HourHand", sClockHour);
                hourRt.localRotation = Quaternion.Euler(0f, 0f, -30f); // Default 1:00 PM

                var minRt = EnsureClockLayer(clockCircle, "Clock_MinuteHand", sClockMin);
                minRt.localRotation = Quaternion.identity;             // Default :00

                EnsureClockLayer(clockCircle, "Clock_CenterPin", sClockPin);

                var analog = clockCircle.GetComponent<CozyAnalogClock>();
                if (analog == null) analog = clockCircle.gameObject.AddComponent<CozyAnalogClock>();
                analog.hourHand = hourRt;
                analog.minuteHand = minRt;
                analog.smoothSpeed = 10f;
                EditorUtility.SetDirty(analog);
            }

            // 4. Clean Rounded Gold Day Badge Pill perched neatly at bottom rim of Clock (ZERO pointy tips!)
            var dayBadge = topBar.transform.Find("Cozy_DayBadge") as RectTransform;
            if (dayBadge != null)
            {
                dayBadge.SetAsLastSibling();
                dayBadge.anchorMin = new Vector2(0.5f, 1f);
                dayBadge.anchorMax = new Vector2(0.5f, 1f);
                dayBadge.pivot = new Vector2(0.5f, 0.5f);
                dayBadge.anchoredPosition = new Vector2(0f, -110f);
                dayBadge.sizeDelta = new Vector2(96f, 28f);
                var dbImg = dayBadge.GetComponent<UnityEngine.UI.Image>();
                if (dbImg != null && sDayBadgePill != null)
                {
                    dbImg.sprite = sDayBadgePill;
                    dbImg.type = UnityEngine.UI.Image.Type.Simple;
                    dbImg.preserveAspect = false;
                    dbImg.color = Color.white;
                }
            }

            var txtDay = topBar.transform.Find("Txt_Day") as RectTransform;
            if (txtDay != null)
            {
                txtDay.SetAsLastSibling();
                txtDay.anchorMin = new Vector2(0.5f, 1f);
                txtDay.anchorMax = new Vector2(0.5f, 1f);
                txtDay.pivot = new Vector2(0.5f, 0.5f);
                txtDay.anchoredPosition = new Vector2(0f, -110f);
                txtDay.sizeDelta = new Vector2(88f, 24f);
                ApplyTextStyle(txtDay, null, 15, Hex("#3B2F23"), fDisplay, TextAnchor.MiddleCenter);
            }
        }

        private static RectTransform EnsureClockLayer(Transform clockRoot, string layerName, Sprite sprite)
        {
            Transform tr = clockRoot.Find(layerName);
            RectTransform rt;
            UnityEngine.UI.Image img;
            if (tr == null)
            {
                var go = new GameObject(layerName, typeof(RectTransform), typeof(UnityEngine.UI.Image));
                go.transform.SetParent(clockRoot, false);
                rt = go.GetComponent<RectTransform>();
                img = go.GetComponent<UnityEngine.UI.Image>();
            }
            else
            {
                rt = tr as RectTransform;
                img = tr.GetComponent<UnityEngine.UI.Image>();
            }
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
            if (sprite != null) img.sprite = sprite;
            img.type = UnityEngine.UI.Image.Type.Simple;
            img.preserveAspect = true;
            img.color = Color.white;
            img.raycastTarget = false;
            return rt;
        }

        private static void PolishDisasterAlertBanner(DisasterAlertBanner banner)
        {
            if (banner == null) return;
            banner.displayDuration = 3.5f;
            banner.edgeGlowDuration = 0f;
            if (banner.imgEdgeGlow != null) banner.imgEdgeGlow.gameObject.SetActive(false);

            var root = banner.bannerRoot;
            if (root == null) return;

            root.anchorMin = new Vector2(0.5f, 1f);
            root.anchorMax = new Vector2(0.5f, 1f);
            root.pivot = new Vector2(0.5f, 1f);
            root.anchoredPosition = new Vector2(0f, -158f);
            root.sizeDelta = new Vector2(720f, 102f);
            ApplyFrameSprite(root.GetComponent<UnityEngine.UI.Image>(), sPanel, "#FAF4E6");

            // Left accent stripe cleanly inset inside rounded outline
            var stripe = root.Find("CoralStripe") as RectTransform;
            if (stripe != null)
            {
                stripe.anchorMin = new Vector2(0f, 0f);
                stripe.anchorMax = new Vector2(0f, 1f);
                stripe.pivot = new Vector2(0f, 0.5f);
                stripe.offsetMin = new Vector2(14f, 16f);
                stripe.offsetMax = new Vector2(20f, -16f);
                var stImg = stripe.GetComponent<UnityEngine.UI.Image>();
                if (stImg != null) { stImg.sprite = null; stImg.color = Hex("#C95644"); }
            }

            // Thumbnail frame cleanly positioned on left
            var thumb = root.Find("ThumbFrame") as RectTransform;
            if (thumb != null)
            {
                thumb.anchorMin = new Vector2(0f, 0.5f);
                thumb.anchorMax = new Vector2(0f, 0.5f);
                thumb.pivot = new Vector2(0f, 0.5f);
                thumb.anchoredPosition = new Vector2(28f, 2f);
                thumb.sizeDelta = new Vector2(64f, 64f);
            }

            // Text stack in center with generous clearance from right-side buttons (152px right margin)
            SetStretchTopText(root.Find("Txt_Kicker"), 108f, 152f, 12f, 20f, null, 14, Hex("#C95644"), fDisplay, TextAnchor.MiddleLeft);
            SetStretchTopText(root.Find("Txt_Title"), 108f, 152f, 32f, 34f, null, 24, Hex("#3B2F23"), fDisplay, TextAnchor.MiddleLeft);
            SetStretchTopText(root.Find("Txt_Subtitle"), 108f, 152f, 66f, 20f, null, 15, Hex("#6E5C4A"), fBody, TextAnchor.MiddleLeft);

            // Report button: right side, cleanly spaced LEFT of Dismiss (zero overlap!)
            var btnRep = root.Find("Btn_CheckReport") as RectTransform;
            if (btnRep != null)
            {
                btnRep.localScale = Vector3.one;
                btnRep.anchorMin = new Vector2(1f, 0.5f);
                btnRep.anchorMax = new Vector2(1f, 0.5f);
                btnRep.pivot = new Vector2(1f, 0.5f);
                btnRep.anchoredPosition = new Vector2(-70f, 2f);
                btnRep.sizeDelta = new Vector2(48f, 48f);
                var repBtnComp = btnRep.GetComponent<UnityEngine.UI.Button>();
                if (repBtnComp != null && sReport != null)
                {
                    ConvertToPureIconButton(repBtnComp, sReport);
                    var bg = btnRep.GetComponent<UnityEngine.UI.Image>();
                    if (bg != null) bg.color = Hex("#EFE6D2");
                    foreach (var img in btnRep.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                    {
                        if (img.gameObject != btnRep.gameObject)
                            img.rectTransform.sizeDelta = new Vector2(26f, 26f);
                    }
                }
            }

            // Dismiss (X) button: far right, cleanly inside panel border
            var btnDis = root.Find("Btn_Dismiss") as RectTransform;
            if (btnDis != null)
            {
                btnDis.localScale = Vector3.one;
                btnDis.anchorMin = new Vector2(1f, 0.5f);
                btnDis.anchorMax = new Vector2(1f, 0.5f);
                btnDis.pivot = new Vector2(1f, 0.5f);
                btnDis.anchoredPosition = new Vector2(-16f, 2f);
                btnDis.sizeDelta = new Vector2(42f, 42f);
                var disBtnComp = btnDis.GetComponent<UnityEngine.UI.Button>();
                if (disBtnComp != null && sClose != null)
                {
                    ConvertToPureIconButton(disBtnComp, sClose);
                    foreach (var img in btnDis.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                    {
                        if (img.gameObject != btnDis.gameObject)
                            img.rectTransform.sizeDelta = new Vector2(20f, 20f);
                    }
                }
            }

            // Timer bar cleanly inset at bottom
            var timerBg = root.Find("TimerBarBg") as RectTransform;
            if (timerBg != null)
            {
                timerBg.anchorMin = new Vector2(0f, 0f);
                timerBg.anchorMax = new Vector2(1f, 0f);
                timerBg.pivot = new Vector2(0.5f, 0f);
                timerBg.offsetMin = new Vector2(20f, 8f);
                timerBg.offsetMax = new Vector2(-20f, 13f);
            }

            EditorUtility.SetDirty(banner);
        }

        private static void PolishCommentBox(GameObject commentBox)
        {
            if (commentBox == null) return;
            var rt = commentBox.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.zero;
                rt.pivot = Vector2.zero;
                rt.anchoredPosition = new Vector2(28f, 28f);
                rt.sizeDelta = new Vector2(436f, 240f);
            }

            // Position Close button neatly at top-right
            var btnClose = commentBox.transform.Find("Btn_CloseComment") as RectTransform;
            if (btnClose != null)
            {
                btnClose.anchorMin = new Vector2(1f, 1f);
                btnClose.anchorMax = new Vector2(1f, 1f);
                btnClose.pivot = new Vector2(1f, 1f);
                btnClose.anchoredPosition = new Vector2(-14f, -12f);
                btnClose.sizeDelta = new Vector2(36f, 36f);
                btnClose.SetAsLastSibling();
                var bc = btnClose.GetComponent<UnityEngine.UI.Button>();
                if (bc != null && sClose != null)
                {
                    ConvertToPureIconButton(bc, sClose);
                    foreach (var img in btnClose.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                    {
                        if (img.gameObject != btnClose.gameObject)
                            img.rectTransform.sizeDelta = new Vector2(18f, 18f);
                    }
                }
            }

            // Add or update Expand/Collapse button right next to Close button
            Transform expTr = commentBox.transform.Find("Btn_ExpandComment");
            GameObject expGo;
            if (expTr == null)
            {
                expGo = new GameObject("Btn_ExpandComment", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
                expGo.transform.SetParent(commentBox.transform, false);
            }
            else
            {
                expGo = expTr.gameObject;
            }

            var expRt = expGo.GetComponent<RectTransform>();
            expRt.anchorMin = new Vector2(1f, 1f);
            expRt.anchorMax = new Vector2(1f, 1f);
            expRt.pivot = new Vector2(1f, 1f);
            expRt.anchoredPosition = new Vector2(-56f, -12f);
            expRt.sizeDelta = new Vector2(36f, 36f);
            expRt.localScale = Vector3.one;
            expRt.SetAsLastSibling();

            var expBtn = expGo.GetComponent<UnityEngine.UI.Button>();
            UnityEngine.UI.Image expIconImg = null;
            if (expBtn != null && sExpand != null)
            {
                ConvertToPureIconButton(expBtn, sExpand);
                var expBg = expGo.GetComponent<UnityEngine.UI.Image>();
                if (expBg != null) expBg.color = Hex("#EFE6D2");
                foreach (var img in expGo.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                {
                    if (img.gameObject != expGo)
                    {
                        img.rectTransform.sizeDelta = new Vector2(18f, 18f);
                        expIconImg = img;
                    }
                }
            }

            // Wire CommentPopupManager
            foreach (var mgr in Object.FindObjectsByType<CommentPopupManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                mgr.btnExpandComment = expBtn;
                mgr.imgExpandIcon = expIconImg;
                mgr.expandSprite = sExpand;
                mgr.collapseSprite = sCollapse;
                mgr.bubbleFrameSprite = sPanel;
                mgr.commentFont = fBody;
                EditorUtility.SetDirty(mgr);
            }
        }

        private static void PolishSelectedItemBoxes()
        {
            foreach (var qp in Object.FindObjectsByType<QuestPopupManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                StyleSelectedItemChip(qp.boxPangan, qp.txtBoxPangan, sPangan);
                StyleSelectedItemChip(qp.boxBangunan, qp.txtBoxBangunan, sBangunan);
                StyleSelectedItemChip(qp.boxKesehatan, qp.txtBoxKesehatan, sKesehatan);
                StyleSelectedItemChip(qp.boxDarurat, qp.txtBoxDarurat, sDarurat);

                // Ensure Panel_SelectedItem layout gives chips crisp padding so they stay inside the rounded container
                if (qp.boxPangan != null && qp.boxPangan.transform.parent != null)
                {
                    var parent = qp.boxPangan.transform.parent;
                    var hlg = parent.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                    if (hlg != null)
                    {
                        hlg.padding = new RectOffset(14, 14, 12, 12);
                        hlg.spacing = 10f;
                        hlg.childAlignment = TextAnchor.MiddleLeft;
                        hlg.childControlWidth = false;
                        hlg.childControlHeight = false;
                        hlg.childForceExpandWidth = false;
                        hlg.childForceExpandHeight = false;
                    }
                    var pImg = parent.GetComponent<UnityEngine.UI.Image>();
                    if (pImg != null && sPanel != null) ApplyFrameSprite(pImg, sPanel, "#EFE6D2");
                }

                EditorUtility.SetDirty(qp);
            }
        }

        private static void StyleSelectedItemChip(GameObject boxGo, UnityEngine.UI.Text countTxt, Sprite catIcon)
        {
            if (boxGo == null) return;

            var rt = boxGo.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.localScale = Vector3.one;
                rt.sizeDelta = new Vector2(104f, 68f);
            }

            var bgImg = boxGo.GetComponent<UnityEngine.UI.Image>();
            if (bgImg != null && sPanel != null)
                ApplyFrameSprite(bgImg, sPanel, "#FAF4E6");

            // Upgrade child icon Image -> crisp 1:1 square ArtCraft icon with preserveAspect (never squashed!)
            UnityEngine.UI.Image iconImg = null;
            foreach (var img in boxGo.GetComponentsInChildren<UnityEngine.UI.Image>(true))
            {
                if (img.gameObject == boxGo) continue;
                iconImg = img;
                break;
            }

            if (iconImg != null)
            {
                var irt = iconImg.rectTransform;
                irt.localScale = Vector3.one;
                irt.anchorMin = new Vector2(0f, 0.5f);
                irt.anchorMax = new Vector2(0f, 0.5f);
                irt.pivot = new Vector2(0f, 0.5f);
                irt.anchoredPosition = new Vector2(12f, 0f);
                irt.sizeDelta = new Vector2(40f, 40f);
                if (catIcon != null) iconImg.sprite = catIcon;
                iconImg.type = UnityEngine.UI.Image.Type.Simple;
                iconImg.preserveAspect = true;
                iconImg.color = Color.white;
            }

            if (countTxt != null)
            {
                var trt = countTxt.rectTransform;
                trt.localScale = Vector3.one;
                trt.anchorMin = new Vector2(1f, 0.5f);
                trt.anchorMax = new Vector2(1f, 0.5f);
                trt.pivot = new Vector2(1f, 0.5f);
                trt.anchoredPosition = new Vector2(-10f, 0f);
                trt.sizeDelta = new Vector2(40f, 44f);
                if (fDisplay != null) countTxt.font = fDisplay;
                countTxt.fontSize = 26;
                countTxt.color = Hex("#3B2F23");
                countTxt.alignment = TextAnchor.MiddleCenter;
            }
        }

        private static void PolishOpeningMenuPanels(GameObject canvasMenu)
        {
            if (canvasMenu == null) return;

            // 1. MissionListPanel (opening mission briefing screen before starting the day)
            var listPanel = canvasMenu.transform.Find("MissionListPanel") as RectTransform;
            if (listPanel != null)
            {
                var lpImg = listPanel.GetComponent<UnityEngine.UI.Image>();
                if (lpImg != null)
                {
                    lpImg.sprite = null;
                    lpImg.color = Hex("#1F2822", 0.96f); // Deep warm pine backdrop with clean breathing margin
                }

                // Centered ArtCraft Posko Briefing card (980 x 640 -> generous margin inside 1920x1080)
                Transform shellTr = listPanel.Find("ArtCraft_OpeningShell");
                RectTransform shellRt;
                if (shellTr == null)
                {
                    var shellGo = new GameObject("ArtCraft_OpeningShell", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                    shellGo.transform.SetParent(listPanel, false);
                    shellRt = shellGo.GetComponent<RectTransform>();
                }
                else
                {
                    shellRt = shellTr as RectTransform;
                }
                shellRt.SetAsFirstSibling();
                shellRt.anchorMin = new Vector2(0.5f, 0.5f);
                shellRt.anchorMax = new Vector2(0.5f, 0.5f);
                shellRt.pivot = new Vector2(0.5f, 0.5f);
                shellRt.anchoredPosition = Vector2.zero;
                shellRt.sizeDelta = new Vector2(960f, 640f);
                ApplyFrameSprite(shellRt.GetComponent<UnityEngine.UI.Image>(), sPanel, "#FAF4E6");
                shellRt.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

                // Top dark pine masthead inside shell
                Transform hdrTr = shellRt.Find("HeaderBar");
                RectTransform hdrRt;
                if (hdrTr == null)
                {
                    var hGo = new GameObject("HeaderBar", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                    hGo.transform.SetParent(shellRt, false);
                    hdrRt = hGo.GetComponent<RectTransform>();
                }
                else hdrRt = hdrTr as RectTransform;
                hdrRt.anchorMin = new Vector2(0f, 1f);
                hdrRt.anchorMax = new Vector2(1f, 1f);
                hdrRt.pivot = new Vector2(0.5f, 1f);
                hdrRt.offsetMin = new Vector2(6f, -78f);
                hdrRt.offsetMax = new Vector2(-6f, -6f);
                var hdrImg = hdrRt.GetComponent<UnityEngine.UI.Image>();
                hdrImg.sprite = null;
                hdrImg.color = Hex("#26302A");
                hdrImg.raycastTarget = false;

                EnsureSimpleText(hdrRt, "Txt_Masthead", "POSKO BANTUAN", 24, Hex("#FAF4E6"), fDisplay, TextAnchor.MiddleLeft, 28f, 220f, 4f, 4f);

                // Gold "SIAP TUGAS" status badge pill on right of header
                Transform pillTr = hdrRt.Find("Pill_Ready");
                RectTransform pillRt;
                if (pillTr == null)
                {
                    var pGo = new GameObject("Pill_Ready", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                    pGo.transform.SetParent(hdrRt, false);
                    pillRt = pGo.GetComponent<RectTransform>();
                }
                else pillRt = pillTr as RectTransform;
                pillRt.anchorMin = new Vector2(1f, 0.5f);
                pillRt.anchorMax = new Vector2(1f, 0.5f);
                pillRt.pivot = new Vector2(1f, 0.5f);
                pillRt.anchoredPosition = new Vector2(-24f, 0f);
                pillRt.sizeDelta = new Vector2(150f, 36f);
                ApplyFrameSprite(pillRt.GetComponent<UnityEngine.UI.Image>(), sPill, "#E6AF42");
                pillRt.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                EnsureSimpleText(pillRt, "Txt", "SIAP TUGAS", 15, Hex("#3B2F23"), fDisplay, TextAnchor.MiddleCenter, 8f, 8f, 2f, 2f);

                // Remove separate Pill_ClickHint from shell (we put the clean CTA button directly inside Card Misi!)
                var oldHint = shellRt.Find("Pill_ClickHint");
                if (oldHint != null) Object.DestroyImmediate(oldHint.gameObject);

                // Restyle Card Misi cleanly inside shell: ZERO double overlapping images!
                var cardMisi = listPanel.Find("Card Misi") as RectTransform;
                if (cardMisi != null)
                {
                    cardMisi.SetAsLastSibling();
                    cardMisi.anchorMin = new Vector2(0.5f, 0.5f);
                    cardMisi.anchorMax = new Vector2(0.5f, 0.5f);
                    cardMisi.pivot = new Vector2(0.5f, 0.5f);
                    cardMisi.anchoredPosition = new Vector2(0f, -34f);
                    cardMisi.sizeDelta = new Vector2(880f, 496f);
                    cardMisi.localScale = Vector3.one;
                    ApplyFrameSprite(cardMisi.GetComponent<UnityEngine.UI.Image>(), sPanel, "#EFE6D2");

                    // CRITICAL FIX: Prevent MissionCardUI.Start() from overwriting Card Misi's panel frame with missionImage!
                    var mc = cardMisi.GetComponent<MissionCardUI>();
                    if (mc != null)
                    {
                        mc.cardImage = null; // Keep TIMPA GAMBAR BY AZS as the single crisp panoramic cover illustration
                        EditorUtility.SetDirty(mc);
                    }

                    // Calm hover lift
                    var bj = cardMisi.GetComponent<UIButtonJuice>();
                    if (bj == null) bj = cardMisi.gameObject.AddComponent<UIButtonJuice>();
                    bj.hoverScale = 1.015f;
                    bj.pressedScale = 0.985f;
                    bj.animSpeed = 16f;

                    // Crisp dark outline mat behind the panoramic illustration
                    Transform matTr = cardMisi.Find("ArtCraft_IllustBorder");
                    RectTransform matRt;
                    if (matTr == null)
                    {
                        var mGo = new GameObject("ArtCraft_IllustBorder", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                        mGo.transform.SetParent(cardMisi, false);
                        matRt = mGo.GetComponent<RectTransform>();
                    }
                    else matRt = matTr as RectTransform;
                    matRt.SetAsFirstSibling();
                    matRt.anchorMin = new Vector2(0.5f, 1f);
                    matRt.anchorMax = new Vector2(0.5f, 1f);
                    matRt.pivot = new Vector2(0.5f, 1f);
                    matRt.anchoredPosition = new Vector2(0f, -24f);
                    matRt.sizeDelta = new Vector2(828f, 344f);
                    ApplyFrameSprite(matRt.GetComponent<UnityEngine.UI.Image>(), sPanel, "#3B2F23");
                    matRt.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;

                    var illust = cardMisi.Find("TIMPA GAMBAR BY AZS") as RectTransform;
                    if (illust != null)
                    {
                        illust.SetSiblingIndex(1);
                        illust.anchorMin = new Vector2(0.5f, 1f);
                        illust.anchorMax = new Vector2(0.5f, 1f);
                        illust.pivot = new Vector2(0.5f, 1f);
                        illust.anchoredPosition = new Vector2(0f, -30f);
                        illust.sizeDelta = new Vector2(816f, 332f);
                        illust.localScale = Vector3.one;
                        var ilImg = illust.GetComponent<UnityEngine.UI.Image>();
                        if (ilImg != null)
                        {
                            ilImg.color = Color.white;
                            ilImg.preserveAspect = false;
                            ilImg.raycastTarget = false;
                        }
                    }

                    // Bottom bar inside Card Misi: Mission Title on left + Moss Green "Buka Laporan →" pill on right
                    var cardTitle = cardMisi.Find("Text (Legacy)") as RectTransform;
                    if (cardTitle != null)
                    {
                        cardTitle.anchorMin = new Vector2(0f, 0f);
                        cardTitle.anchorMax = new Vector2(1f, 0f);
                        cardTitle.pivot = new Vector2(0.5f, 0f);
                        cardTitle.offsetMin = new Vector2(36f, 28f);
                        cardTitle.offsetMax = new Vector2(-310f, 92f);
                        ApplyTextStyle(cardTitle, null, 30, Hex("#3B2F23"), fDisplay, TextAnchor.MiddleLeft);
                    }

                    Transform ctaTr = cardMisi.Find("ArtCraft_OpenCTA");
                    RectTransform ctaRt;
                    if (ctaTr == null)
                    {
                        var cGo = new GameObject("ArtCraft_OpenCTA", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                        cGo.transform.SetParent(cardMisi, false);
                        ctaRt = cGo.GetComponent<RectTransform>();
                    }
                    else ctaRt = ctaTr as RectTransform;
                    ctaRt.anchorMin = new Vector2(1f, 0f);
                    ctaRt.anchorMax = new Vector2(1f, 0f);
                    ctaRt.pivot = new Vector2(1f, 0f);
                    ctaRt.anchoredPosition = new Vector2(-30f, 32f);
                    ctaRt.sizeDelta = new Vector2(248f, 52f);
                    ApplyFrameSprite(ctaRt.GetComponent<UnityEngine.UI.Image>(), sButton, "#4B7F52");
                    ctaRt.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
                    EnsureSimpleText(ctaRt, "Txt", "Buka Laporan →", 19, Hex("#FAF4E6"), fDisplay, TextAnchor.MiddleCenter, 12f, 12f, 2f, 4f);
                }
            }

            // 2. MissionDetailPanel (briefing detail & Start button)
            var detailPanel = canvasMenu.transform.Find("MissionDetailPanel") as RectTransform;
            if (detailPanel != null)
            {
                var dpImg = detailPanel.GetComponent<UnityEngine.UI.Image>();
                if (dpImg != null)
                {
                    dpImg.sprite = null;
                    dpImg.color = Hex("#26302A", 0.94f);
                }

                var briefCard = detailPanel.Find("Cozy_BriefingCard") as RectTransform;
                if (briefCard != null) ApplyFrameSprite(briefCard.GetComponent<UnityEngine.UI.Image>(), sPanel, "#FAF4E6");

                var illustFrame = detailPanel.Find("Cozy_IllustFrame") as RectTransform;
                if (illustFrame != null) ApplyFrameSprite(illustFrame.GetComponent<UnityEngine.UI.Image>(), sPanel, "#EFE6D2");

                var rewardPill = detailPanel.Find("Cozy_RewardPill") as RectTransform;
                if (rewardPill != null) ApplyFrameSprite(rewardPill.GetComponent<UnityEngine.UI.Image>(), sPanel, "#EFE6D2");

                StyleMainButton(detailPanel.Find("Btn_Start"), "#4B7F52", "#FAF4E6", 24);
                StyleMainButton(detailPanel.Find("Btn_Back"), "#EFE6D2", "#3B2F23", 20);
                StyleMainButton(detailPanel.Find("Btn_Next"), "#FAF4E6", "#3B2F23", 22);
                StyleMainButton(detailPanel.Find("Btn_Before"), "#FAF4E6", "#3B2F23", 22);
            }
        }

        private static void ApplyMainMenuButtonsInternal()
        {
            if (!File.Exists(MainMenuScenePath)) return;

            var menuScene = EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            int styledBtns = 0;

            foreach (var txt in Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                bool isBtnOrTitle = txt.GetComponentInParent<UnityEngine.UI.Button>() != null || txt.fontSize >= 22 || txt.gameObject.name.ToLower().Contains("title");
                Font chosen = isBtnOrTitle ? fDisplay : fBody;
                if (chosen != null) txt.font = chosen;
            }

            // Style Panel_DeviceConfirm with ArtCraft panel frame
            GameObject confirmPanel = FindInScene(menuScene, "Panel_DeviceConfirm");
            if (confirmPanel != null)
            {
                var cpImg = confirmPanel.GetComponent<UnityEngine.UI.Image>();
                if (cpImg != null) ApplyFrameSprite(cpImg, sPanel, "#FAF4E6");
                var titleTr = confirmPanel.transform.Find("Txt_Title");
                if (titleTr != null) ApplyTextStyle(titleTr, null, 28, Hex("#3B2F23"), fDisplay, TextAnchor.MiddleCenter);
            }

            // Style all buttons in Main Menu.unity with ArtCraft UI_ButtonFrame + cohesive warm palette
            foreach (var btn in Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string bn = btn.gameObject.name.ToLower();
                if (bn.Contains("play") || bn.Contains("mulai"))
                {
                    StyleMainButton(btn.transform, "#4B7F52", "#FAF4E6", 28);
                    styledBtns++;
                }
                else if (bn.Contains("keluar") || bn.Contains("exit") || bn.Contains("quit"))
                {
                    StyleMainButton(btn.transform, "#FAF4E6", "#3B2F23", 24);
                    styledBtns++;
                }
                else if (bn.Contains("selectpc"))
                {
                    StyleMainButton(btn.transform, "#4B7F52", "#FAF4E6", 22);
                    styledBtns++;
                }
                else if (bn.Contains("selectmobile"))
                {
                    StyleMainButton(btn.transform, "#EFE6D2", "#3B2F23", 22);
                    styledBtns++;
                }
                else if (bn.Contains("close"))
                {
                    ConvertToPureIconButton(btn, sClose);
                    var brt = btn.GetComponent<RectTransform>();
                    if (brt != null)
                    {
                        brt.localScale = Vector3.one;
                        foreach (var img in btn.GetComponentsInChildren<UnityEngine.UI.Image>(true))
                            if (img.gameObject != btn.gameObject) img.rectTransform.sizeDelta = new Vector2(22f, 22f);
                    }
                    styledBtns++;
                }
                else
                {
                    StyleMainButton(btn.transform, "#FAF4E6", "#3B2F23", 22);
                    styledBtns++;
                }

                var bj = btn.GetComponent<UIButtonJuice>();
                if (bj != null)
                {
                    bj.hoverScale = 1.03f;
                    bj.pressedScale = 0.96f;
                    bj.animSpeed = 16f;
                }
            }

            EditorSceneManager.MarkSceneDirty(menuScene);
            EditorSceneManager.SaveScene(menuScene);
            Debug.Log($"[ApplyArtCraftUIKitTool] Styled {styledBtns} Main Menu buttons & Panel_DeviceConfirm cleanly in Main Menu.unity.");
        }

        private static void StyleMainButton(Transform btnTr, string bgHex, string textHex, int fontSize)
        {
            if (btnTr == null) return;
            var img = btnTr.GetComponent<UnityEngine.UI.Image>();
            if (img != null) ApplyFrameSprite(img, sButton, bgHex);
            var txt = btnTr.GetComponentInChildren<UnityEngine.UI.Text>(true);
            if (txt != null)
            {
                if (fDisplay != null) txt.font = fDisplay;
                txt.fontSize = fontSize;
                txt.color = Hex(textHex);
                txt.alignment = TextAnchor.MiddleCenter;
            }
        }

        private static void EnsureSimpleText(Transform parent, string name, string text, int size, Color color, Font font, TextAnchor align, float l, float r, float t, float b)
        {
            Transform tr = parent.Find(name);
            GameObject go;
            if (tr == null)
            {
                go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Text));
                go.transform.SetParent(parent, false);
            }
            else go = tr.gameObject;

            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);

            var txt = go.GetComponent<UnityEngine.UI.Text>();
            txt.text = text;
            txt.fontSize = size;
            txt.color = color;
            if (font != null) txt.font = font;
            txt.alignment = align;
            txt.raycastTarget = false;
        }

        private static void PolishTutorialOverlay(GameObject tutorialUI)
        {
            var img = tutorialUI.GetComponent<UnityEngine.UI.Image>();
            if (img != null && sPanel != null)
                ApplyFrameSprite(img, sPanel, "#FAF4E6");

            foreach (var tm in Object.FindObjectsByType<TutorialManager>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (tm.steps == null) continue;
                for (int i = 0; i < tm.steps.Count; i++)
                {
                    string s = tm.steps[i].instructionText;
                    if (string.IsNullOrEmpty(s)) continue;
                    // Trim verbose multi-sentence tutorial copy down to first short sentence (max ~85 chars)
                    string clean = s.Replace("\n", " ").Trim();
                    int dot = clean.IndexOf('.');
                    if (dot > 12 && dot < clean.Length - 1)
                        clean = clean.Substring(0, dot + 1).Trim();
                    clean = clean.Replace("!", "");
                    tm.steps[i].instructionText = clean;
                }
                EditorUtility.SetDirty(tm);
            }
        }

        private static void EnsureStatIcon(Transform card, string childName, Sprite sp)
        {
            if (card == null || sp == null) return;
            var tr = card.Find(childName) as RectTransform;
            UnityEngine.UI.Image img;
            if (tr == null)
            {
                var go = new GameObject(childName, typeof(RectTransform), typeof(UnityEngine.UI.Image));
                go.transform.SetParent(card, false);
                tr = go.GetComponent<RectTransform>();
                img = go.GetComponent<UnityEngine.UI.Image>();
            }
            else
            {
                img = tr.GetComponent<UnityEngine.UI.Image>();
            }
            tr.anchorMin = new Vector2(0f, 1f);
            tr.anchorMax = new Vector2(0f, 1f);
            tr.pivot = new Vector2(0f, 1f);
            tr.anchoredPosition = new Vector2(20, -20);
            tr.sizeDelta = new Vector2(40, 40);
            img.sprite = sp;
            img.color = Color.white;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }

        private static void ApplyFrameSprite(UnityEngine.UI.Image img, Sprite sp, string hex)
        {
            if (img == null) return;
            if (sp != null)
            {
                img.sprite = sp;
                if (sp.border != Vector4.zero) img.type = UnityEngine.UI.Image.Type.Sliced;
            }
            img.color = Hex(hex);
        }

        private static void SetChildActive(Transform parent, string name, bool active)
        {
            var c = parent.Find(name);
            if (c != null) c.gameObject.SetActive(active);
        }

        private static void ApplyTextStyle(Transform tr, string newText, int fontSize, Color color, Font font, TextAnchor align)
        {
            if (tr == null) return;
            var txt = tr.GetComponent<UnityEngine.UI.Text>();
            if (txt == null) return;
            if (newText != null) txt.text = newText;
            txt.fontSize = fontSize;
            txt.color = color;
            if (font != null) txt.font = font;
            txt.alignment = align;
        }

        private static void SetStretchFullText(Transform tr, float l, float r, float t, float b, string txt, int sz, Color col, Font f, TextAnchor al)
        {
            var rt = tr as RectTransform;
            if (rt == null) return;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(l, b);
            rt.offsetMax = new Vector2(-r, -t);
            ApplyTextStyle(tr, txt, sz, col, f, al);
        }

        private static void SetStretchTopText(Transform tr, float l, float r, float top, float h, string txt, int sz, Color col, Font f, TextAnchor al)
        {
            var rt = tr as RectTransform;
            if (rt == null) return;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(l, -(top + h));
            rt.offsetMax = new Vector2(-r, -top);
            ApplyTextStyle(tr, txt, sz, col, f, al);
        }

        private static void SetStretchBottomText(Transform tr, float l, float r, float bot, float h, string txt, int sz, Color col, Font f, TextAnchor al)
        {
            var rt = tr as RectTransform;
            if (rt == null) return;
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(l, bot);
            rt.offsetMax = new Vector2(-r, bot + h);
            ApplyTextStyle(tr, txt, sz, col, f, al);
        }

        private static void SetCenteredText(Transform tr, Vector2 pos, Vector2 size, string txt, int sz, Color col, Font f)
        {
            var rt = tr as RectTransform;
            if (rt == null) return;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            ApplyTextStyle(tr, txt, sz, col, f, TextAnchor.MiddleCenter);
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

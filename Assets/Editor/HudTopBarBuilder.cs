using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Alchemia.Meta;
using Alchemia.Systems;

namespace Alchemia.Data.Editor
{
    /// <summary>
    /// Builds the HUD top bar under HUD Canvas/SafeArea/TopPanel:
    ///   [level badge + XP bar]   [energy + regen timer]   [coins]
    /// Re-runnable: deletes the previous TopBar (and the legacy EnergyDisplay) first.
    /// All references are wired to the Economy components found in the open scene.
    /// </summary>
    public static class HudTopBarBuilder
    {
        private const string TopPanelPath = "HUD Canvas/SafeArea/TopPanel";
        private const string CoinIconPath = "Assets/Sprites/UI/CoinIcon.png";
        private const string EnergyIconPath = "Assets/Sprites/UI/EnergyIcon.png";
        private const int UILayer = 5;

        private static readonly Color PillColor = new Color(0f, 0f, 0f, 0.35f);
        private static readonly Color BadgeColor = new Color(0.55f, 0.32f, 0.85f, 1f);
        private static readonly Color XpFillColor = new Color(0.45f, 0.85f, 0.35f, 1f);

        [MenuItem("Alchemia/HUD/Build Top Bar")]
        public static void BuildTopBar()
        {
            GameObject topPanel = GameObject.Find(TopPanelPath);
            if (topPanel == null) { Debug.LogError($"HudTopBarBuilder: '{TopPanelPath}' not found in the open scene."); return; }

            var energy = Object.FindFirstObjectByType<EnergySystem>();
            var wallet = Object.FindFirstObjectByType<CurrencyWallet>();
            var level = Object.FindFirstObjectByType<PlayerLevel>();
            if (energy == null || wallet == null || level == null)
            {
                Debug.LogError("HudTopBarBuilder: EnergySystem, CurrencyWallet and PlayerLevel must exist in the scene (Economy object).");
                return;
            }

            Sprite coinIcon = AssetDatabase.LoadAssetAtPath<Sprite>(CoinIconPath);
            if (coinIcon == null) coinIcon = PlaceholderSpriteGenerator.CreateCoinIcon(CoinIconPath);
            Sprite energyIcon = AssetDatabase.LoadAssetAtPath<Sprite>(EnergyIconPath);
            Sprite pill = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            Sprite knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            Undo.SetCurrentGroupName("Build HUD Top Bar");
            int undoGroup = Undo.GetCurrentGroup();

            foreach (string oldName in new[] { "TopBar", "EnergyDisplay" })
            {
                Transform old = topPanel.transform.Find(oldName);
                if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
            }

            // Bar: full width of the top panel, 110 px tall, 20 px below the safe-area top.
            RectTransform bar = CreateRect("TopBar", topPanel.transform);
            bar.anchorMin = new Vector2(0f, 1f);
            bar.anchorMax = new Vector2(1f, 1f);
            bar.pivot = new Vector2(0.5f, 1f);
            bar.offsetMin = new Vector2(30f, -130f);
            bar.offsetMax = new Vector2(-30f, -20f);

            // Every group uses the same pattern: a self-sizing horizontal row (CreateRow) whose
            // children declare their size via LayoutElement or their own preferred size.

            // ----- Level + XP (left): row pinned to the bar's left edge -----
            RectTransform levelGroup = CreateRow("LevelGroup", bar, new Vector2(0f, 0.5f), TextAnchor.MiddleLeft, 90f, 10f);

            Image badge = CreateImage("LevelBadge", levelGroup, knob, BadgeColor);
            SetPreferredSize(badge, 90f, 90f);
            Text levelText = CreateText("LevelText", badge.rectTransform, font, 40, FontStyle.Bold, TextAnchor.MiddleCenter);
            Stretch(levelText.rectTransform, 0f);

            Image xpBg = CreateImage("XpBarBg", levelGroup, pill, new Color(0f, 0f, 0f, 0.45f));
            xpBg.type = Image.Type.Sliced;
            SetPreferredSize(xpBg, 220f, 34f);

            Image xpFill = CreateImage("XpBarFill", xpBg.rectTransform, pill, XpFillColor);
            xpFill.type = Image.Type.Filled;
            xpFill.fillMethod = Image.FillMethod.Horizontal;
            xpFill.fillOrigin = (int)Image.OriginHorizontal.Left;
            xpFill.fillAmount = 0f;
            Stretch(xpFill.rectTransform, 3f);

            Text xpText = CreateText("XpText", xpBg.rectTransform, font, 22, FontStyle.Normal, TextAnchor.MiddleCenter);
            Stretch(xpText.rectTransform, 0f);

            var xpView = Undo.AddComponent<XpBarView>(levelGroup.gameObject);
            SetRefs(xpView, ("playerLevel", level), ("levelText", levelText), ("fillImage", xpFill), ("xpText", xpText));

            // ----- Energy (center) -----
            // Same pill height as coins. Icon + value sit in a self-sizing row centered in the pill,
            // so the content stays centered for any number of digits.
            RectTransform energyGroup = CreateRect("EnergyGroup", bar);
            Place(energyGroup, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 70f));
            AddPill(energyGroup, pill);

            RectTransform energyRow = CreateRow("Content", energyGroup, new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, 52f, 8f);

            Image eIcon = CreateImage("Icon", energyRow, energyIcon, Color.white);
            eIcon.preserveAspect = true;
            SetPreferredSize(eIcon, 52f, 52f);

            Text energyText = CreateText("EnergyText", energyRow, font, 38, FontStyle.Normal, TextAnchor.MiddleLeft);

            // Regen countdown sits just below the pill, so the value never shifts when it hides at the cap.
            Text timerText = CreateText("RegenTimerText", energyGroup, font, 22, FontStyle.Normal, TextAnchor.MiddleCenter);
            timerText.color = new Color(1f, 1f, 1f, 0.85f);
            Place(timerText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -2f), new Vector2(150f, 26f));

            var energyView = Undo.AddComponent<EnergyDisplayView>(energyGroup.gameObject);
            SetRefs(energyView, ("energySystem", energy), ("energyText", energyText), ("regenTimerText", timerText));

            // ----- Coins (right) -----
            // Same pill size as energy; content centered the same way.
            RectTransform coinGroup = CreateRect("CoinGroup", bar);
            Place(coinGroup, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(200f, 70f));
            AddPill(coinGroup, pill);

            RectTransform coinRow = CreateRow("Content", coinGroup, new Vector2(0.5f, 0.5f), TextAnchor.MiddleCenter, 52f, 8f);

            Image cIcon = CreateImage("Icon", coinRow, coinIcon, Color.white);
            cIcon.preserveAspect = true;
            SetPreferredSize(cIcon, 52f, 52f);

            Text coinText = CreateText("CoinText", coinRow, font, 38, FontStyle.Normal, TextAnchor.MiddleLeft);

            var coinView = Undo.AddComponent<CoinDisplayView>(coinGroup.gameObject);
            SetRefs(coinView, ("wallet", wallet), ("coinText", coinText));

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(topPanel.scene);
            Selection.activeGameObject = bar.gameObject;
            Debug.Log("HudTopBarBuilder: top bar built.");
        }

        // ---------- helpers ----------

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.layer = UILayer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
        }

        /// <summary>
        /// A horizontal row that sizes itself to its children. Anchor and pivot are the same point,
        /// so when the content width changes the row grows/shrinks around that point
        /// (center point = stays centered, left point = stays pinned left).
        /// </summary>
        private static RectTransform CreateRow(string name, Transform parent, Vector2 anchorAndPivot,
            TextAnchor alignment, float height, float spacing)
        {
            RectTransform row = CreateRect(name, parent);
            Place(row, anchorAndPivot, anchorAndPivot, Vector2.zero, new Vector2(0f, height));

            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = alignment;
            layout.childControlWidth = true;   // size children from their preferred sizes
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var fitter = row.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize; // shrink-wrap to content
            return row;
        }

        /// <summary>Fixed-size child of a CreateRow row.</summary>
        private static void SetPreferredSize(Component child, float width, float height)
        {
            var element = child.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = width;
            element.preferredHeight = height;
        }

        private static void Stretch(RectTransform rt, float inset)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        private static Image CreateImage(string name, Transform parent, Sprite sprite, Color color)
        {
            RectTransform rt = CreateRect(name, parent);
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false; // display only; never block board input
            return image;
        }

        private static void AddPill(RectTransform rt, Sprite pill)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = pill;
            image.type = Image.Type.Sliced;
            image.color = PillColor;
            image.raycastTarget = false;
        }

        private static Text CreateText(string name, Transform parent, Font font, int size, FontStyle style, TextAnchor alignment)
        {
            RectTransform rt = CreateRect(name, parent);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        // Private [SerializeField] fields must be set through SerializedObject.
        private static void SetRefs(Object target, params (string field, Object value)[] refs)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in refs)
            {
                SerializedProperty prop = so.FindProperty(field);
                if (prop == null) { Debug.LogError($"HudTopBarBuilder: {target.GetType().Name}.{field} not found."); continue; }
                prop.objectReferenceValue = value;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

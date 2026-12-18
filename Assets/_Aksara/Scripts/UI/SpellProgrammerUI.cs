using System;
using UnityEngine;
using UnityEngine.UI;
using Aksara.Combat;
using Aksara.Core;

namespace Aksara.UI
{
    public class SpellProgrammerUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SpellProgram spellProgram;
        [SerializeField] private BulletTimeController bulletTimeController;

        private static readonly Color ColPanelBg     = new Color(0.086f, 0.098f, 0.133f, 0.96f); // #161922
        private static readonly Color ColSlotBg      = new Color(0.141f, 0.161f, 0.212f, 1.00f); // #242936
        private static readonly Color ColEmptyBorder = new Color(0.24f, 0.28f, 0.36f, 1.00f);
        private static readonly Color ColTextMain    = new Color(0.94f, 0.96f, 0.99f, 1.00f);
        private static readonly Color ColTextMuted   = new Color(0.58f, 0.64f, 0.74f, 1.00f);
        private static readonly Color ColClearAccent = new Color(0.85f, 0.28f, 0.32f, 1.00f);

        private RectTransform _sequenceBarRect;
        private RectTransform _paletteDrawerRect;
        private CanvasGroup _paletteCanvasGroup;
        private Image[] _slotBorders = new Image[SpellProgram.MaxSlots];
        private Image[] _slotFills = new Image[SpellProgram.MaxSlots];
        private Text[] _slotLabels = new Text[SpellProgram.MaxSlots];
        private Text _statsText;
        private Text _hintText;
        private Font _uiFont;

        private float _drawerAnim;
        private float _shakeTimer;
        private Vector2 _seqBaseAnchoredPos;
        private bool _built;

        public bool IsPaletteVisible => _paletteCanvasGroup != null && _paletteCanvasGroup.alpha > 0.05f;

        private void Awake()
        {
            if (spellProgram == null) spellProgram = FindAnyObjectByType<SpellProgram>();
            if (bulletTimeController == null) bulletTimeController = FindAnyObjectByType<BulletTimeController>();

            _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildMinimalistUI();
        }

        private void OnEnable()
        {
            if (spellProgram != null)
            {
                spellProgram.OnProgramChanged += HandleProgramChanged;
                RefreshSequenceUI(spellProgram.CurrentConfig);
            }
            if (bulletTimeController != null)
            {
                bulletTimeController.OnBulletTimeChanged += HandleBulletTimeChanged;
            }
        }

        private void OnDisable()
        {
            if (spellProgram != null) spellProgram.OnProgramChanged -= HandleProgramChanged;
            if (bulletTimeController != null) bulletTimeController.OnBulletTimeChanged -= HandleBulletTimeChanged;
        }

        private void Start()
        {
            if (spellProgram != null)
            {
                RefreshSequenceUI(spellProgram.CurrentConfig);
            }
            bool btActive = bulletTimeController != null && bulletTimeController.IsActive;
            _drawerAnim = btActive ? 1f : 0f;
            ApplyDrawerVisual(_drawerAnim);
        }

        private void Update()
        {
            bool btActive = bulletTimeController != null && bulletTimeController.IsActive;
            float target = btActive ? 1f : 0f;

            if (!Mathf.Approximately(_drawerAnim, target))
            {
                _drawerAnim = Mathf.MoveTowards(_drawerAnim, target, Time.unscaledDeltaTime / 0.12f);
                ApplyDrawerVisual(_drawerAnim);
            }

            if (_shakeTimer > 0f && _sequenceBarRect != null)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                float offset = _shakeTimer > 0f ? Mathf.Sin(_shakeTimer * 70f) * 6f : 0f;
                _sequenceBarRect.anchoredPosition = _seqBaseAnchoredPos + new Vector2(offset, 0f);
            }
        }

        private void HandleBulletTimeChanged(bool active)
        {
            if (_hintText != null)
            {
                _hintText.text = active ? "[TAB / RMB] RESUME COMBAT" : "[TAB / RMB] EDIT SPELL";
                _hintText.color = active ? new Color(0.235f, 0.91f, 1.0f, 1f) : ColTextMuted;
            }
        }

        private void HandleProgramChanged(CompiledSpellConfig cfg)
        {
            RefreshSequenceUI(cfg);
        }

        private void ApplyDrawerVisual(float t)
        {
            if (_paletteCanvasGroup == null || _paletteDrawerRect == null) return;
            _paletteCanvasGroup.alpha = t;
            _paletteCanvasGroup.interactable = t > 0.5f;
            _paletteCanvasGroup.blocksRaycasts = t > 0.5f;
            _paletteDrawerRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(96f, 118f, t));
        }

        private void BuildMinimalistUI()
        {
            if (_built) return;
            _built = true;

            // --- 1. Bottom Sequence Bar (Always Visible HUD, Compact) ---
            GameObject seqObj = CreatePanel("SequenceBar", transform, new Vector2(760f, 84f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 22f), ColPanelBg);
            _sequenceBarRect = seqObj.GetComponent<RectTransform>();
            _seqBaseAnchoredPos = _sequenceBarRect.anchoredPosition;

            // Top crisp 2px accent line
            CreateSolidRect("TopBorder", seqObj.transform, new Vector2(760f, 2f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, ColEmptyBorder);

            // Header row inside Sequence Bar: Hint on left, Stats on right
            _hintText = CreateText("HintText", seqObj.transform, "[TAB / RMB] EDIT SPELL", 12, FontStyle.Bold, ColTextMuted, TextAnchor.MiddleLeft,
                new Vector2(280f, 20f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(14f, -14f));

            _statsText = CreateText("StatsText", seqObj.transform, "SHARDS: 1  |  BOUNCES: 5  |  CD: 0.40s", 12, FontStyle.Bold, ColTextMain, TextAnchor.MiddleRight,
                new Vector2(440f, 20f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-14f, -14f));

            // 5 Syntax Slots
            float slotWidth = 136f;
            float slotHeight = 44f;
            float spacing = 12f;
            float totalW = SpellProgram.MaxSlots * slotWidth + (SpellProgram.MaxSlots - 1) * spacing;
            float startX = -totalW * 0.5f + slotWidth * 0.5f;

            for (int i = 0; i < SpellProgram.MaxSlots; i++)
            {
                int slotIndex = i;
                float x = startX + i * (slotWidth + spacing);

                // Outer 2px border container
                GameObject borderObj = CreatePanel($"Slot_{i}", seqObj.transform, new Vector2(slotWidth, slotHeight), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(x, 12f), ColEmptyBorder);
                _slotBorders[i] = borderObj.GetComponent<Image>();

                Button btn = borderObj.AddComponent<Button>();
                btn.targetGraphic = _slotBorders[i];
                btn.onClick.AddListener(() => OnSlotClicked(slotIndex));

                // Inner fill (inset by 2px on each side)
                GameObject fillObj = CreateSolidRect("Fill", borderObj.transform, new Vector2(slotWidth - 4f, slotHeight - 4f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, ColSlotBg);
                _slotFills[i] = fillObj.GetComponent<Image>();
                _slotFills[i].raycastTarget = false;

                _slotLabels[i] = CreateText("Label", fillObj.transform, $"0{i + 1}", 13, FontStyle.Bold, ColTextMuted, TextAnchor.MiddleCenter,
                    new Vector2(slotWidth - 10f, slotHeight - 6f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero);
                _slotLabels[i].raycastTarget = false;
            }

            // --- 2. Block Palette Drawer (Visible ONLY during Bullet Time) ---
            GameObject palObj = CreatePanel("PaletteDrawer", transform, new Vector2(760f, 76f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 118f), ColPanelBg);
            _paletteDrawerRect = palObj.GetComponent<RectTransform>();
            _paletteCanvasGroup = palObj.AddComponent<CanvasGroup>();

            CreateSolidRect("PaletteAccent", palObj.transform, new Vector2(760f, 2f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Color(0.235f, 0.91f, 1.0f, 0.9f));

            SpellBlockType[] allBlocks = (SpellBlockType[])Enum.GetValues(typeof(SpellBlockType));
            int totalButtons = allBlocks.Length + 1; // 6 blocks + CLEAR
            float btnW = 96f;
            float btnH = 44f;
            float btnGap = 10f;
            float palTotalW = totalButtons * btnW + (totalButtons - 1) * btnGap;
            float palStartX = -palTotalW * 0.5f + btnW * 0.5f;

            for (int i = 0; i < allBlocks.Length; i++)
            {
                SpellBlockType blockType = allBlocks[i];
                float bx = palStartX + i * (btnW + btnGap);
                Color accent = SpellBlockMetadata.GetAccentColor(blockType);
                string label = SpellBlockMetadata.GetShortLabel(blockType);

                CreatePaletteButton($"Btn_{blockType}", palObj.transform, new Vector2(bx, 0f), new Vector2(btnW, btnH), accent, label, () => OnPaletteBlockClicked(blockType));
            }

            // CLEAR button
            float clearX = palStartX + allBlocks.Length * (btnW + btnGap);
            CreatePaletteButton("Btn_CLEAR", palObj.transform, new Vector2(clearX, 0f), new Vector2(btnW, btnH), ColClearAccent, "CLEAR", OnClearClicked);
        }

        private void CreatePaletteButton(string name, Transform parent, Vector2 anchoredPos, Vector2 size, Color accentColor, string label, Action onClick)
        {
            GameObject borderObj = CreatePanel(name, parent, size, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, accentColor);
            Button btn = borderObj.AddComponent<Button>();
            btn.targetGraphic = borderObj.GetComponent<Image>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            GameObject fillObj = CreateSolidRect("Fill", borderObj.transform, new Vector2(size.x - 4f, size.y - 4f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, ColSlotBg);
            fillObj.GetComponent<Image>().raycastTarget = false;

            Text txt = CreateText("Label", fillObj.transform, label, 12, FontStyle.Bold, ColTextMain, TextAnchor.MiddleCenter,
                new Vector2(size.x - 8f, size.y - 6f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero);
            txt.raycastTarget = false;
        }

        private void OnPaletteBlockClicked(SpellBlockType blockType)
        {
            if (spellProgram == null) return;
            if (!spellProgram.TryAddBlock(blockType))
            {
                _shakeTimer = 0.22f;
            }
        }

        private void OnSlotClicked(int index)
        {
            if (spellProgram == null) return;
            spellProgram.RemoveBlockAt(index);
        }

        private void OnClearClicked()
        {
            if (spellProgram == null) return;
            spellProgram.ClearBlocks();
        }

        public void RefreshSequenceUI(CompiledSpellConfig cfg)
        {
            if (!_built || spellProgram == null) return;

            var blocks = spellProgram.ActiveBlocks;
            for (int i = 0; i < SpellProgram.MaxSlots; i++)
            {
                if (i < blocks.Count)
                {
                    SpellBlockType b = blocks[i];
                    _slotBorders[i].color = SpellBlockMetadata.GetAccentColor(b);
                    _slotFills[i].color = ColSlotBg;
                    _slotLabels[i].text = SpellBlockMetadata.GetShortLabel(b);
                    _slotLabels[i].color = ColTextMain;
                }
                else
                {
                    _slotBorders[i].color = ColEmptyBorder;
                    _slotFills[i].color = new Color(0.11f, 0.125f, 0.165f, 1f);
                    _slotLabels[i].text = $"0{i + 1}";
                    _slotLabels[i].color = ColTextMuted;
                }
            }

            if (_statsText != null)
            {
                int totalShards = cfg.projectileCount * cfg.repeatCount;
                _statsText.text = $"SHARDS: {totalShards}  |  BOUNCES: {cfg.maxBounces}  |  CD: {cfg.cooldown:F2}s";
            }
        }

        private GameObject CreatePanel(string name, Transform parent, Vector2 size, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, anchorMin.y == 0f && anchorMax.y == 0f ? 0f : (anchorMin.y == 1f && anchorMax.y == 1f ? 1f : 0.5f));
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private GameObject CreateSolidRect(string name, Transform parent, Vector2 size, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private Text CreateText(string name, Transform parent, string content, int fontSize, FontStyle style, Color color, TextAnchor alignment, Vector2 size, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(anchorMin.x, anchorMin.y);
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;

            Text txt = go.GetComponent<Text>();
            txt.font = _uiFont;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = alignment;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }
    }
}

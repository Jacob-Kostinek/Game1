#if UNITY_EDITOR || DEBUG
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace InfinityForge.StyleLab.UIBoards
{
    /// <summary>
    /// Style Lab UI boards (V1.3). Isolated scene: builds a UI Toolkit tree at runtime for comparing UI palettes,
    /// font pairings, icon styles and page mockups. Does not touch production pages, saves or data.
    /// Keys: 1-6 page, P palette (P1 / P2 / side by side), F font pairing, I icon style, S frame size, Alt+End capture.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class UIBoardsStage : MonoBehaviour
    {
        private enum PaletteMode { P1, P2, Both }
        private enum FrameMode { Fit, W1280, W800 }

        private UIDocument doc;
        private VisualElement root, topBar, content, tooltipLayer;
        private BoardPage page = BoardPage.Components;
        private PaletteMode palMode = PaletteMode.Both;
        private int fontIndex;
        private IconStyle iconStyle = IconStyle.Outline;
        private FrameMode frameMode = FrameMode.Fit;
        private BoardFontSet[] fontSets;
        private bool lastNarrow;
        private string status = "";
        private float statusUntil;

        private static readonly string[] PageNames = { "Components", "Icons", "Fonts", "Cards", "Inventory", "Shooting Range" };

        private void Awake()
        {
            doc = GetComponent<UIDocument>();
#if UNITY_EDITOR
            // dev fallback: the scene may have been saved without the panel settings reference
            if (doc.panelSettings == null)
                doc.panelSettings = UnityEditor.AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Game/UI/GamePanelSettings.asset");
#endif
        }

        private void Start()
        {
            fontSets = new[]
            {
                BoardFontSet.Load("A: Rajdhani + Barlow", "Rajdhani-SemiBold", "Rajdhani-Bold", "Barlow-Regular", "Barlow-SemiBold"),
                BoardFontSet.Load("B: Chakra Petch + Titillium Web", "ChakraPetch-SemiBold", "ChakraPetch-Bold", "TitilliumWeb-Regular", "TitilliumWeb-SemiBold"),
                BoardFontSet.Load("C: Barlow Condensed + Barlow", "BarlowCondensed-SemiBold", "BarlowCondensed-Bold", "Barlow-Regular", "Barlow-SemiBold"),
                BoardFontSet.Builtin()
            };
            if (doc.panelSettings == null) Debug.LogError("[UIBoards] UIDocument has no PanelSettings. Assign Assets/Game/UI/GamePanelSettings.asset to the UIBoards object.");
            root = doc.rootVisualElement;
            root.style.flexGrow = 1;
            root.style.backgroundColor = new Color(0.04f, 0.05f, 0.07f);
            root.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                bool narrow = IsNarrow(root.resolvedStyle.width);
                if (frameMode == FrameMode.Fit && narrow != lastNarrow) Rebuild();
            });
            Rebuild();
            Debug.Log("[UIBoards] Built page " + page + " (root " + root.resolvedStyle.width + "x" + root.resolvedStyle.height + "). Keys: 1-6 page, P palette, F font, I icons, S frame.");
        }

        private float FrameWidth(float rootWidth)
        {
            switch (frameMode)
            {
                case FrameMode.W1280: return Mathf.Min(1280f, rootWidth);
                case FrameMode.W800: return Mathf.Min(800f, rootWidth);
                default: return rootWidth;
            }
        }

        private bool IsNarrow(float width)
        {
            float w = FrameWidth(width);
            if (palMode == PaletteMode.Both) w *= 0.5f;
            return w < 760f;
        }

        private BoardTheme MakeTheme(BoardPalette p)
        {
            return new BoardTheme { pal = p, fonts = fontSets[fontIndex], icons = iconStyle };
        }

        private void Rebuild()
        {
            root.Clear();
            float rw = root.resolvedStyle.width;
            if (float.IsNaN(rw) || rw < 10) rw = 1920f;
            bool narrow = IsNarrow(rw);
            lastNarrow = narrow;

            tooltipLayer = new VisualElement();
            tooltipLayer.style.position = Position.Absolute;
            tooltipLayer.style.left = 0; tooltipLayer.style.top = 0; tooltipLayer.style.right = 0; tooltipLayer.style.bottom = 0;
            tooltipLayer.pickingMode = PickingMode.Ignore;

            BuildTopBar();
            root.Add(topBar);

            VisualElement frameHost = new VisualElement();
            frameHost.style.flexGrow = 1; frameHost.style.minHeight = 0;
            frameHost.style.flexDirection = FlexDirection.Row;
            frameHost.style.alignItems = Align.Stretch;
            frameHost.style.justifyContent = Justify.Center;
            if (frameMode != FrameMode.Fit) { /* centred fixed-width frame */ }

            VisualElement frame = new VisualElement();
            frame.style.flexDirection = FlexDirection.Row;
            frame.style.flexGrow = frameMode == FrameMode.Fit ? 1 : 0;
            if (frameMode != FrameMode.Fit) frame.style.width = FrameWidth(rw);
            frame.style.minHeight = 0;

            if (palMode == PaletteMode.Both)
            {
                frame.Add(Pane(BoardPalette.P1(), narrow, true));
                frame.Add(Pane(BoardPalette.P2(), narrow, false));
            }
            else frame.Add(Pane(palMode == PaletteMode.P1 ? BoardPalette.P1() : BoardPalette.P2(), narrow, false));
            frameHost.Add(frame);
            root.Add(frameHost);
            root.Add(tooltipLayer);
        }

        private VisualElement Pane(BoardPalette p, bool narrow, bool leftOfPair)
        {
            BoardTheme theme = MakeTheme(p);
            VisualElement pane = BoardPages.Build(page, theme, tooltipLayer, narrow);
            pane.style.flexGrow = 1; pane.style.flexBasis = 0; pane.style.minWidth = 0;
            if (leftOfPair) { pane.style.borderRightWidth = 3; pane.style.borderRightColor = new Color(0.9f, 0.9f, 0.9f, 0.5f); }
            return pane;
        }

        private void BuildTopBar()
        {
            topBar = new VisualElement();
            topBar.style.flexDirection = FlexDirection.Row;
            topBar.style.flexWrap = Wrap.Wrap;
            topBar.style.alignItems = Align.Center;
            topBar.style.backgroundColor = new Color(0.02f, 0.03f, 0.04f);
            topBar.style.paddingLeft = topBar.style.paddingRight = 8;
            topBar.style.paddingTop = topBar.style.paddingBottom = 4;
            topBar.style.flexShrink = 0;
            for (int i = 0; i < PageNames.Length; i++)
            {
                int idx = i;
                topBar.Add(Tab((i + 1) + " " + PageNames[i], page == (BoardPage)i, () => { page = (BoardPage)idx; Rebuild(); }));
            }
            topBar.Add(Spacer());
            topBar.Add(Tab("[P] " + palMode, true, () => { palMode = (PaletteMode)(((int)palMode + 1) % 3); Rebuild(); }));
            topBar.Add(Tab("[F] " + fontSets[fontIndex].name, true, () => { fontIndex = (fontIndex + 1) % fontSets.Length; Rebuild(); }));
            topBar.Add(Tab("[I] icons " + iconStyle, true, () => { iconStyle = (IconStyle)(((int)iconStyle + 1) % 3); Rebuild(); }));
            topBar.Add(Tab("[S] frame " + frameMode, true, () => { frameMode = (FrameMode)(((int)frameMode + 1) % 3); Rebuild(); }));
            topBar.Add(Tab("[Alt+End] capture", false, () => StartCoroutine(CaptureUi())));
            if (Time.unscaledTime < statusUntil)
            {
                Label l = new Label(status);
                l.style.color = new Color(1f, 0.85f, 0.3f); l.style.marginLeft = 8; l.style.fontSize = 13;
                topBar.Add(l);
            }
        }

        private VisualElement Spacer() { VisualElement s = new VisualElement(); s.style.width = 16; return s; }

        private VisualElement Tab(string text, bool active, System.Action onClick)
        {
            Label l = new Label(text);
            l.style.fontSize = 13;
            l.style.color = active ? Color.white : new Color(0.7f, 0.75f, 0.82f);
            l.style.backgroundColor = active ? new Color(0.15f, 0.25f, 0.42f) : new Color(0.1f, 0.12f, 0.16f);
            l.style.paddingLeft = l.style.paddingRight = 8;
            l.style.paddingTop = l.style.paddingBottom = 4;
            l.style.marginRight = 4; l.style.marginTop = 2; l.style.marginBottom = 2;
            l.RegisterCallback<PointerDownEvent>(_ => onClick());
            return l;
        }

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.digit1Key.wasPressedThisFrame) { page = BoardPage.Components; Rebuild(); }
            if (k.digit2Key.wasPressedThisFrame) { page = BoardPage.Icons; Rebuild(); }
            if (k.digit3Key.wasPressedThisFrame) { page = BoardPage.Fonts; Rebuild(); }
            if (k.digit4Key.wasPressedThisFrame) { page = BoardPage.Cards; Rebuild(); }
            if (k.digit5Key.wasPressedThisFrame) { page = BoardPage.Inventory; Rebuild(); }
            if (k.digit6Key.wasPressedThisFrame) { page = BoardPage.Range; Rebuild(); }
            if (k.pKey.wasPressedThisFrame) { palMode = (PaletteMode)(((int)palMode + 1) % 3); Rebuild(); }
            if (k.fKey.wasPressedThisFrame) { fontIndex = (fontIndex + 1) % fontSets.Length; Rebuild(); }
            if (k.iKey.wasPressedThisFrame) { iconStyle = (IconStyle)(((int)iconStyle + 1) % 3); Rebuild(); }
            if (k.sKey.wasPressedThisFrame) { frameMode = (FrameMode)(((int)frameMode + 1) % 3); Rebuild(); }
            if (k.endKey.wasPressedThisFrame && k.altKey.isPressed) StartCoroutine(CaptureUi());
        }

        private IEnumerator CaptureUi()
        {
            yield return new WaitForEndOfFrame();
            Texture2D tex = ScreenCapture.CaptureScreenshotAsTexture();
            string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), "StyleLab", "Captures");
            Directory.CreateDirectory(folder);
            string name = "ui_" + page + "_" + palMode + "_font" + (char)('A' + fontIndex) + "_" + iconStyle + "_" + tex.width + "x" + tex.height + "_" + System.DateTime.Now.ToString("HHmmss") + ".png";
            File.WriteAllBytes(Path.Combine(folder, name), tex.EncodeToPNG());
            Destroy(tex);
            status = "Saved " + name;
            statusUntil = Time.unscaledTime + 4f;
            Rebuild();
        }
    }
}
#endif

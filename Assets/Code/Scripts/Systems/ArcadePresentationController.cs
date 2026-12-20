using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ArcadePresentationController : MonoBehaviour
{
    private static readonly Color Night = new Color32(7, 12, 35, 255);
    private static readonly Color Panel = new Color32(13, 22, 54, 238);
    private static readonly Color PanelRaised = new Color32(22, 34, 76, 246);
    private static readonly Color NeonCyan = new Color32(68, 245, 224, 255);
    private static readonly Color NeonMagenta = new Color32(237, 73, 203, 255);
    private static readonly Color NeonAmber = new Color32(255, 193, 83, 255);
    private static readonly Color SoftWhite = new Color32(231, 244, 255, 255);
    private static readonly Color Muted = new Color32(117, 149, 193, 255);
    private static readonly Color DarkPixel = new Color32(32, 23, 39, 255);

    private sealed class MovingPart
    {
        public Transform Transform;
        public float SpeedFactor;
        public float WrapWidth;
    }

    private readonly List<MovingPart> _movingParts = new List<MovingPart>();
    private Camera _camera;
    private Canvas _canvas;
    private TMP_FontAsset _font;
    private Sprite _whiteSprite;
    private CanvasGroup _crtGroup;
    private float _scrollSpeed;
    private float _flickerTimer;
    private bool _portraitLayout;

    public static ArcadePresentationController BuildMainMenu()
    {
        var controller = CreateController("Arcade Presentation - Main Menu");
        controller.BuildProgrammaticCanvas();
        controller.BuildBackdrop(true);
        controller.BuildMainMenuScreens();
        controller.BuildCrtOverlay();
        controller.BuildCabinetFrame();
        controller.EnsureEventSystem();
        controller.DisableLegacyCanvases();
        controller._scrollSpeed = 0.28f;
        return controller;
    }

    public static ArcadePresentationController BuildInGame(PlayerController player)
    {
        var controller = CreateController("Arcade Presentation - In Game");
        controller.BuildProgrammaticCanvas();
        controller.BuildBackdrop(false);
        controller.BuildHud(player);
        controller.BuildMobileControls(player);
        controller.BuildCrtOverlay();
        controller.BuildCabinetFrame();
        controller.EnsureEventSystem();
        controller.DisableLegacyCanvases();

        var mapGeneration = FindObjectOfType<MapGenerationController>();
        if (mapGeneration != null)
        {
            mapGeneration.PlatformSpeedLabel = controller._speedLabel;
        }

        return controller;
    }

    private static ArcadePresentationController CreateController(string objectName)
    {
        var root = new GameObject(objectName);
        return root.AddComponent<ArcadePresentationController>();
    }

    private TextMeshProUGUI _speedLabel;

    private void BuildProgrammaticCanvas()
    {
        var existingText = FindObjectsOfType<TextMeshProUGUI>(true);
        if (existingText.Length > 0)
        {
            _font = existingText[0].font;
        }

        if (_font == null)
        {
            _font = TMP_Settings.defaultFontAsset;
        }

        _whiteSprite = CreateWhiteSprite();
        var canvasObject = new GameObject("Arcade UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        _canvas = canvasObject.GetComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 100;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        _portraitLayout = Screen.height > Screen.width;
        scaler.referenceResolution = _portraitLayout ? new Vector2(720f, 1280f) : new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = _portraitLayout ? 0f : 0.5f;
    }

    private void BuildMainMenuScreens()
    {
        var mainScreen = CreateScreen("Main Screen", true);
        var sceneryScreen = CreateScreen("Scenery Select Screen", false);
        var controlsScreen = CreateScreen("Controls Screen", false);
        var creditsScreen = CreateScreen("Credits Screen", false);
        var quitScreen = CreateScreen("Quit Confirm Screen", false);

        CreateText(mainScreen.transform, "Game Title", "BOREALIS", _portraitLayout ? 68f : 90f, NeonCyan, TextAlignmentOptions.Center, new Vector2(0f, _portraitLayout ? 510f : 238f), new Vector2(_portraitLayout ? 700f : 840f, _portraitLayout ? 90f : 110f));
        CreateText(mainScreen.transform, "Game Subtitle", "AURORA PROTOCOL  /  ARCADE SYSTEM 198X", _portraitLayout ? 14f : 18f, NeonAmber, TextAlignmentOptions.Center, new Vector2(0f, _portraitLayout ? 430f : 175f), new Vector2(_portraitLayout ? 660f : 800f, 34f));
        CreateText(mainScreen.transform, "Title Rule", "==============================================", _portraitLayout ? 14f : 18f, NeonMagenta, TextAlignmentOptions.Center, new Vector2(0f, _portraitLayout ? 390f : 135f), new Vector2(_portraitLayout ? 620f : 720f, 28f));

        var mainCard = CreatePanel(mainScreen.transform, "Main Menu Frame", new Vector2(0f, _portraitLayout ? 50f : -30f), new Vector2(_portraitLayout ? 500f : 460f, 360f), Panel);
        AddOutline(mainCard.gameObject, NeonCyan, new Vector2(3f, -3f));
        CreateButton(mainCard.transform, "Start Button", "START GAME", new Vector2(0f, 84f), OpenScenerySelect, NeonCyan, true);
        CreateButton(mainCard.transform, "Controls Button", "CONTROLS", new Vector2(0f, 16f), () => ShowScreen(mainScreen, controlsScreen), NeonMagenta, false);
        CreateButton(mainCard.transform, "Credits Button", "CREDITS", new Vector2(0f, -52f), () => ShowScreen(mainScreen, creditsScreen), NeonCyan, false);
        CreateButton(mainCard.transform, "Quit Button", "QUIT", new Vector2(0f, -120f), () => ShowScreen(mainScreen, quitScreen), NeonAmber, false);
        CreateText(mainScreen.transform, "Main Menu Footer", "INSERT COIN  /  PRESS START", 15f, Muted, TextAlignmentOptions.Center, new Vector2(0f, _portraitLayout ? -520f : -300f), new Vector2(620f, 28f));

        CreateText(sceneryScreen.transform, "Scenery Header", "SELECT YOUR SECTOR", _portraitLayout ? 30f : 38f, NeonCyan, TextAlignmentOptions.Center, new Vector2(0f, _portraitLayout ? 520f : 250f), new Vector2(_portraitLayout ? 680f : 900f, 60f));
        CreateText(sceneryScreen.transform, "Scenery Subheader", "CHOOSE A DESTINATION", _portraitLayout ? 14f : 16f, Muted, TextAlignmentOptions.Center, new Vector2(0f, _portraitLayout ? 460f : 204f), new Vector2(650f, 28f));
        var sceneryCard = CreatePanel(sceneryScreen.transform, "Scenery Select Frame", new Vector2(0f, _portraitLayout ? 30f : -10f), new Vector2(_portraitLayout ? 520f : 540f, 390f), Panel);
        AddOutline(sceneryCard.gameObject, NeonMagenta, new Vector2(3f, -3f));
        var sceneryIndex = 0;
        foreach (var scenery in GameSettings.AvailableSceneries)
        {
            var capturedScenery = scenery;
            var unlocked = scenery.IsUnlocked;
            var sceneryName = scenery.Description.Replace("ConstructionSite", "Construction Site").ToUpperInvariant();
            var title = unlocked ? sceneryName : sceneryName + "  /  LOCKED";
            var color = unlocked ? (sceneryIndex % 2 == 0 ? NeonCyan : NeonAmber) : Muted;
            var button = CreateButton(sceneryCard.transform, "Sector " + sceneryIndex, title, new Vector2(0f, 112f - sceneryIndex * 84f), () => StartScenery(capturedScenery.Type), color, unlocked);
            button.interactable = unlocked;
            sceneryIndex++;
        }

        CreateButton(sceneryScreen.transform, "Scenery Back Button", "BACK", new Vector2(0f, _portraitLayout ? -500f : -276f), () => ShowScreen(sceneryScreen, mainScreen), NeonAmber, false);
        CreateText(controlsScreen.transform, "Controls Header", "PLAYER 1  /  CONTROLS", _portraitLayout ? 30f : 38f, NeonCyan, TextAlignmentOptions.Center, new Vector2(0f, _portraitLayout ? 520f : 235f), new Vector2(_portraitLayout ? 680f : 900f, 60f));
        var controlsCard = CreatePanel(controlsScreen.transform, "Controls Frame", new Vector2(0f, _portraitLayout ? 20f : -10f), new Vector2(_portraitLayout ? 660f : 700f, 340f), Panel);
        AddOutline(controlsCard.gameObject, NeonCyan, new Vector2(3f, -3f));
        CreateText(controlsCard.transform, "Controls Copy", "SPACE   /   JUMP WHEN GROUNDED\n\nD   /   AIR DASH\n\nCOLLECT COINS   /   EARN POINTS", 23f, SoftWhite, TextAlignmentOptions.Center, Vector2.zero, new Vector2(630f, 250f));
        CreateButton(controlsScreen.transform, "Controls Back Button", "BACK", new Vector2(0f, -250f), () => ShowScreen(controlsScreen, mainScreen), NeonAmber, false);

        CreateText(creditsScreen.transform, "Credits Header", "CREDITS", 42f, NeonMagenta, TextAlignmentOptions.Center, new Vector2(0f, 220f), new Vector2(800f, 70f));
        var creditsCard = CreatePanel(creditsScreen.transform, "Credits Frame", new Vector2(0f, 0f), new Vector2(700f, 300f), Panel);
        AddOutline(creditsCard.gameObject, NeonMagenta, new Vector2(3f, -3f));
        CreateText(creditsCard.transform, "Credits Copy", "BOREALIS\n\nA SMALL ARCADE TRIBUTE\n\nBUILT FOR PLAYER ONE", 22f, SoftWhite, TextAlignmentOptions.Center, Vector2.zero, new Vector2(600f, 230f));
        CreateButton(creditsScreen.transform, "Credits Back Button", "BACK", new Vector2(0f, -230f), () => ShowScreen(creditsScreen, mainScreen), NeonAmber, false);

        CreateText(quitScreen.transform, "Quit Header", "END THIS RUN?", 40f, NeonAmber, TextAlignmentOptions.Center, new Vector2(0f, 120f), new Vector2(800f, 70f));
        var quitCard = CreatePanel(quitScreen.transform, "Quit Frame", new Vector2(0f, -15f), new Vector2(520f, 260f), Panel);
        AddOutline(quitCard.gameObject, NeonAmber, new Vector2(3f, -3f));
        CreateText(quitCard.transform, "Quit Copy", "THE CABINET WILL REMEMBER YOU.", 17f, SoftWhite, TextAlignmentOptions.Center, new Vector2(0f, 58f), new Vector2(440f, 40f));
        CreateButton(quitCard.transform, "Quit Confirm Button", "POWER OFF", new Vector2(0f, -8f), Application.Quit, NeonAmber, true);
        CreateButton(quitCard.transform, "Quit Cancel Button", "KEEP PLAYING", new Vector2(0f, -88f), () => ShowScreen(quitScreen, mainScreen), NeonCyan, false);
    }

    private void BuildHud(PlayerController player)
    {
        var hud = CreatePanel(_canvas.transform, "Arcade HUD", Vector2.zero, Vector2.one, new Color(0f, 0f, 0f, 0f));
        hud.raycastTarget = false;

        var topBar = CreateAnchoredPanel(hud.transform, "Top HUD Bar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -78f), new Vector2(0f, 0f), Panel);
        AddOutline(topBar.gameObject, NeonCyan, new Vector2(1.5f, -1.5f));
        player.ScoreLabel = CreateText(hud.transform, "Score Readout", "SCORE 0000", _portraitLayout ? 21f : 24f, NeonCyan, TextAlignmentOptions.Left, new Vector2(_portraitLayout ? -235f : -500f, _portraitLayout ? 590f : 250f), new Vector2(_portraitLayout ? 225f : 300f, 42f));
        var recordLabel = CreateText(hud.transform, "High Score Readout", "HI 0000", _portraitLayout ? 17f : 19f, NeonAmber, TextAlignmentOptions.Center, new Vector2(0f, _portraitLayout ? 590f : 250f), new Vector2(_portraitLayout ? 145f : 280f, 36f));
        recordLabel.text = "HI " + GameSettings.GetCurrentSceneryHighestScore().ToString("D4");
        CreateText(hud.transform, "Arcade Title Readout", _portraitLayout ? "BOREALIS // P1" : "BOREALIS  //  PLAYER 1", _portraitLayout ? 13f : 16f, NeonMagenta, TextAlignmentOptions.Right, new Vector2(_portraitLayout ? 235f : 500f, _portraitLayout ? 590f : 250f), new Vector2(_portraitLayout ? 225f : 350f, 36f));
        _speedLabel = CreateText(hud.transform, "Speed Readout", "SPEED 10", _portraitLayout ? 12f : 15f, SoftWhite, TextAlignmentOptions.Right, new Vector2(_portraitLayout ? 235f : 500f, _portraitLayout ? 558f : 220f), new Vector2(_portraitLayout ? 225f : 350f, 28f));

        var dashMeterPosition = _portraitLayout ? new Vector2(-282f, -570f) : new Vector2(-520f, -276f);
        var gravityMeterPosition = _portraitLayout ? new Vector2(24f, -570f) : new Vector2(-215f, -276f);
        CreateMeter(hud.transform, "Dash Meter", dashMeterPosition, new Color32(255, 192, 67, 255), false, out var dashFill);
        CreateMeter(hud.transform, "Gravity Meter", gravityMeterPosition, new Color32(70, 178, 255, 255), true, out var gravityFill);
        player.DashCover = dashFill;
        player.GravityPotionEffectImage = gravityFill;
        player.GameOverPanel = BuildGameOverPanel(player);
    }

    private void BuildMobileControls(PlayerController player)
    {
        if (!Application.isMobilePlatform && !Input.touchSupported && !_portraitLayout)
        {
            return;
        }

        var controlsRoot = new GameObject("Touch Controls", typeof(RectTransform));
        controlsRoot.transform.SetParent(_canvas.transform, false);
        Stretch(controlsRoot.GetComponent<RectTransform>());

        var jumpButton = CreateButton(controlsRoot.transform, "Touch Jump Button", "JUMP", Vector2.zero, player.JumpFromTouch, NeonCyan, true);
        var dashButton = CreateButton(controlsRoot.transform, "Touch Dash Button", "DASH", Vector2.zero, player.DashFromTouch, NeonAmber, true);
        PositionTouchButton(jumpButton, _portraitLayout ? new Vector2(-36f, 285f) : new Vector2(-40f, 145f));
        PositionTouchButton(dashButton, _portraitLayout ? new Vector2(-36f, 160f) : new Vector2(-176f, 145f));
    }

    private void PositionTouchButton(Button button, Vector2 position)
    {
        var rect = button.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(_portraitLayout ? 124f : 116f, _portraitLayout ? 96f : 88f);

        var label = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null)
        {
            label.rectTransform.sizeDelta = new Vector2(rect.sizeDelta.x - 12f, rect.sizeDelta.y - 8f);
            label.fontSize = _portraitLayout ? 22f : 20f;
        }
    }

    private GameObject BuildGameOverPanel(PlayerController player)
    {
        var overlay = CreateScreen("Game Over Overlay", false);
        var dim = CreateAnchoredPanel(overlay.transform, "Screen Dimmer", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(3f / 255f, 7f / 255f, 22f / 255f, 0.84f));
        dim.raycastTarget = true;
        var card = CreatePanel(overlay.transform, "Game Over Cabinet", new Vector2(0f, 10f), new Vector2(570f, 405f), PanelRaised);
        AddOutline(card.gameObject, NeonMagenta, new Vector2(4f, -4f));
        CreateText(card.transform, "Game Over Label", "GAME OVER", 43f, NeonMagenta, TextAlignmentOptions.Center, new Vector2(0f, 135f), new Vector2(510f, 60f));
        player.GameOverScoreLabel = CreateText(card.transform, "Final Score Readout", "SCORE // 0000", 23f, NeonCyan, TextAlignmentOptions.Center, new Vector2(0f, 72f), new Vector2(490f, 42f));
        player.GameOverRecordScoreLabel = CreateText(card.transform, "Final Record Readout", "HI SCORE // 0000", 17f, NeonAmber, TextAlignmentOptions.Center, new Vector2(0f, 34f), new Vector2(490f, 34f));
        CreateButton(card.transform, "Retry Button", "RETRY RUN", new Vector2(0f, -45f), () => RestartGame(), NeonCyan, true);
        CreateButton(card.transform, "Main Menu Button", "RETURN TO CABINET", new Vector2(0f, -122f), () => SceneManager.LoadScene("Main Menu"), NeonAmber, false);
        return overlay;
    }

    private void CreateMeter(Transform parent, string name, Vector2 iconPosition, Color color, bool potionIcon, out Image fill)
    {
        CreatePixelAbilityIcon(parent, name + " Icon", iconPosition, potionIcon);
        var barPosition = iconPosition + new Vector2(137f, 0f);
        var border = CreatePanel(parent, name + " Pixel Border", barPosition, new Vector2(226f, 34f), DarkPixel);
        border.raycastTarget = false;
        CreatePanel(parent, name + " Frame Highlight", barPosition, new Vector2(216f, 24f), color);
        var back = CreatePanel(parent, name + " Empty Track", barPosition, new Vector2(208f, 16f), new Color32(48, 43, 50, 255));
        var fillImage = CreatePanel(parent, name + " Fill", barPosition + new Vector2(-1f, 0f), new Vector2(204f, 12f), color);
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
        fillImage.fillAmount = 0f;
        fill = fillImage;
        back.raycastTarget = false;

        for (var i = 1; i < 10; i++)
        {
            var dividerX = -104f + i * 20.8f;
            var divider = CreatePanel(parent, name + " Pixel Segment", barPosition + new Vector2(dividerX, 0f), new Vector2(2f, 12f), DarkPixel);
            divider.raycastTarget = false;
        }

        var shine = CreatePanel(parent, name + " Top Glint", barPosition + new Vector2(0f, 5f), new Vector2(200f, 2f), new Color32(255, 247, 198, 210));
        shine.raycastTarget = false;
    }

    private void CreatePixelAbilityIcon(Transform parent, string name, Vector2 position, bool potionIcon)
    {
        var iconRoot = new GameObject(name, typeof(RectTransform));
        iconRoot.transform.SetParent(parent, false);
        var rootRect = iconRoot.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.anchoredPosition = position;
        rootRect.sizeDelta = new Vector2(48f, 48f);

        if (potionIcon)
        {
            CreatePanel(iconRoot.transform, "Bottle Cork", Vector2.up * 17f, new Vector2(14f, 6f), DarkPixel);
            CreatePanel(iconRoot.transform, "Bottle Neck", Vector2.up * 9f, new Vector2(14f, 14f), DarkPixel);
            CreatePanel(iconRoot.transform, "Bottle Body", new Vector2(0f, -7f), new Vector2(32f, 28f), DarkPixel);
            CreatePanel(iconRoot.transform, "Bottle Neck Glass", Vector2.up * 9f, new Vector2(8f, 9f), new Color32(91, 203, 255, 255));
            CreatePanel(iconRoot.transform, "Potion Liquid", new Vector2(0f, -9f), new Vector2(24f, 17f), new Color32(52, 142, 241, 255));
            CreatePanel(iconRoot.transform, "Bottle Shine", new Vector2(-8f, -4f), new Vector2(3f, 8f), new Color32(202, 242, 255, 255));
            CreatePanel(iconRoot.transform, "Bottle Cork Pixel", Vector2.up * 18f, new Vector2(8f, 3f), new Color32(246, 214, 145, 255));
            return;
        }

        var boltPixels = new Vector2[]
        {
            new Vector2(-8f, 17f), new Vector2(0f, 17f), new Vector2(8f, 17f),
            new Vector2(-16f, 9f), new Vector2(-8f, 9f), new Vector2(0f, 9f),
            new Vector2(-8f, 1f), new Vector2(0f, 1f), new Vector2(8f, 1f),
            new Vector2(0f, -7f), new Vector2(8f, -7f),
            new Vector2(-8f, -15f), new Vector2(0f, -15f),
        };
        foreach (var pixelPosition in boltPixels)
        {
            CreatePanel(iconRoot.transform, "Lightning Pixel Outline", pixelPosition + new Vector2(1.5f, -1.5f), new Vector2(9f, 9f), DarkPixel);
        }

        foreach (var pixelPosition in boltPixels)
        {
            CreatePanel(iconRoot.transform, "Lightning Pixel", pixelPosition, new Vector2(7f, 7f), new Color32(255, 193, 63, 255));
        }

        CreatePanel(iconRoot.transform, "Lightning Highlight", new Vector2(-5f, 12f), new Vector2(5f, 3f), new Color32(255, 245, 163, 255));
    }

    private void BuildCrtOverlay()
    {
        var overlay = new GameObject("CRT Scanlines", typeof(RectTransform), typeof(CanvasGroup));
        overlay.transform.SetParent(_canvas.transform, false);
        var rect = overlay.GetComponent<RectTransform>();
        Stretch(rect);
        _crtGroup = overlay.GetComponent<CanvasGroup>();
        _crtGroup.blocksRaycasts = false;
        _crtGroup.interactable = false;
        Canvas.ForceUpdateCanvases();
        var logicalHeight = _canvas.pixelRect.height / Mathf.Max(0.01f, _canvas.scaleFactor);
        var lineCount = Mathf.CeilToInt(logicalHeight / 6f);
        for (var i = 0; i < lineCount; i++)
        {
            var line = CreateAnchoredPanel(overlay.transform, "Scanline", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -6f * i - 1f), new Vector2(0f, -6f * i), new Color(1f / 255f, 5f / 255f, 20f / 255f, 0.46f));
            line.raycastTarget = false;
        }

        var topShade = CreateAnchoredPanel(overlay.transform, "CRT Top Shade", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(4f / 255f, 7f / 255f, 20f / 255f, 0f));
        topShade.raycastTarget = false;
        overlay.transform.SetAsLastSibling();
    }

    private void BuildCabinetFrame()
    {
        var trimColor = GetSceneryTrimColor();
        var frameColor = new Color32(5, 7, 18, 255);
        var top = CreateAnchoredPanel(_canvas.transform, "Cabinet Top Bezel", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -22f), Vector2.zero, frameColor);
        var bottom = CreateAnchoredPanel(_canvas.transform, "Cabinet Bottom Bezel", Vector2.zero, new Vector2(1f, 0f), Vector2.zero, new Vector2(0f, 22f), frameColor);
        var left = CreateAnchoredPanel(_canvas.transform, "Cabinet Left Bezel", Vector2.zero, new Vector2(0f, 1f), Vector2.zero, new Vector2(22f, 0f), frameColor);
        var right = CreateAnchoredPanel(_canvas.transform, "Cabinet Right Bezel", new Vector2(1f, 0f), Vector2.one, new Vector2(-22f, 0f), Vector2.zero, frameColor);
        top.raycastTarget = false;
        bottom.raycastTarget = false;
        left.raycastTarget = false;
        right.raycastTarget = false;

        var topTrim = CreateAnchoredPanel(_canvas.transform, "Cabinet Top Pixel Trim", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(22f, -25f), new Vector2(-22f, -22f), trimColor);
        var bottomTrim = CreateAnchoredPanel(_canvas.transform, "Cabinet Bottom Pixel Trim", Vector2.zero, new Vector2(1f, 0f), new Vector2(22f, 22f), new Vector2(-22f, 25f), trimColor);
        var leftTrim = CreateAnchoredPanel(_canvas.transform, "Cabinet Left Pixel Trim", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(22f, 22f), new Vector2(25f, -22f), trimColor);
        var rightTrim = CreateAnchoredPanel(_canvas.transform, "Cabinet Right Pixel Trim", new Vector2(1f, 0f), Vector2.one, new Vector2(-25f, 22f), new Vector2(-22f, -22f), trimColor);
        topTrim.raycastTarget = false;
        bottomTrim.raycastTarget = false;
        leftTrim.raycastTarget = false;
        rightTrim.raycastTarget = false;

        var engravingX = _portraitLayout ? 342f : 626f;
        var leftEngravingWidth = _portraitLayout ? 120f : 150f;
        var rightEngravingWidth = _portraitLayout ? 130f : 180f;
        var engravingSize = _portraitLayout ? 7f : 9f;
        CreateText(_canvas.transform, "Left Cabinet Engraving", "BOREALIS // 198X", engravingSize, trimColor, TextAlignmentOptions.Center, new Vector2(-engravingX, 0f), new Vector2(leftEngravingWidth, 16f)).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        CreateText(_canvas.transform, "Right Cabinet Engraving", "PLAYER 1 // INSERT COIN", engravingSize, trimColor, TextAlignmentOptions.Center, new Vector2(engravingX, 0f), new Vector2(rightEngravingWidth, 16f)).transform.localRotation = Quaternion.Euler(0f, 0f, -90f);

        for (var x = -1; x <= 1; x += 2)
        {
            for (var y = -1; y <= 1; y += 2)
            {
                var boltPosition = new Vector2(x * (_portraitLayout ? 340f : 615f), y * (_portraitLayout ? 610f : 335f));
                var bolt = CreatePanel(_canvas.transform, "Cabinet Corner Bolt", boltPosition, new Vector2(10f, 10f), new Color32(131, 145, 172, 255));
                bolt.raycastTarget = false;
                var boltSlot = CreatePanel(_canvas.transform, "Cabinet Bolt Slot", boltPosition, new Vector2(5f, 2f), frameColor);
                boltSlot.raycastTarget = false;
            }
        }
    }

    private Color GetSceneryTrimColor()
    {
        switch (GameSettings.Scenery)
        {
            case Sceneries.Forest:
                return new Color32(86, 228, 156, 255);
            case Sceneries.City:
                return new Color32(243, 83, 220, 255);
            default:
                return new Color32(255, 183, 72, 255);
        }
    }

    private void BuildBackdrop(bool titleScreen)
    {
        _camera = Camera.main;
        if (_camera == null)
        {
            return;
        }

        var scenery = titleScreen ? Sceneries.ConstructionSite : GameSettings.Scenery;
        var skyColor = Night;
        var bandPrimary = NeonCyan;
        var bandSecondary = NeonMagenta;
        var horizonColor = NeonCyan;
        switch (scenery)
        {
            case Sceneries.Forest:
                skyColor = new Color32(3, 18, 31, 255);
                bandPrimary = new Color32(68, 224, 155, 255);
                bandSecondary = new Color32(61, 161, 233, 255);
                horizonColor = new Color32(97, 242, 161, 255);
                break;
            case Sceneries.City:
                skyColor = new Color32(15, 8, 43, 255);
                bandPrimary = new Color32(69, 214, 255, 255);
                bandSecondary = new Color32(250, 66, 208, 255);
                horizonColor = new Color32(243, 83, 220, 255);
                break;
            case Sceneries.ConstructionSite:
                skyColor = new Color32(17, 16, 39, 255);
                bandPrimary = new Color32(255, 177, 70, 255);
                bandSecondary = new Color32(247, 87, 119, 255);
                horizonColor = new Color32(255, 177, 70, 255);
                break;
        }

        _camera.clearFlags = CameraClearFlags.SolidColor;
        _camera.backgroundColor = skyColor;
        var cameraWidth = _camera.orthographicSize * 2f * _camera.aspect;
        var cameraHeight = _camera.orthographicSize * 2f;
        var centerX = _camera.transform.position.x;
        var centerY = _camera.transform.position.y;
        var backgroundZ = _camera.transform.position.z + 0.5f;
        var bottom = centerY - cameraHeight * 0.5f;
        var top = centerY + cameraHeight * 0.5f;
        var backgroundRoot = new GameObject("Procedural Aurora Backdrop");

        for (var i = 0; i < 96; i++)
        {
            var size = Random.Range(0.035f, 0.105f);
            var x = centerX + Random.Range(-cameraWidth * 1.25f, cameraWidth * 1.25f);
            var y = Random.Range(bottom + 0.45f, top - 0.35f);
            var tint = Random.value < 0.72f ? SoftWhite : (Random.value < 0.5f ? NeonCyan : NeonMagenta);
            tint.a = Random.Range(0.35f, 0.95f);
            var star = CreateWorldRect(backgroundRoot.transform, "Pixel Star", new Vector3(x, y, backgroundZ), Vector2.one * size, tint, -118);
            if (Random.value < 0.18f)
            {
                star.transform.localScale = new Vector3(size * 2.7f, size * 0.55f, 1f);
            }
            RegisterMovingPart(star.transform, 0.035f, cameraWidth * 2.5f + 30f);
        }

        var skylineBase = bottom + 0.75f;
        if (scenery == Sceneries.Forest)
        {
            BuildForestBackdrop(backgroundRoot.transform, centerX, skylineBase, backgroundZ, cameraWidth);
        }
        else if (scenery == Sceneries.City)
        {
            BuildCityBackdrop(backgroundRoot.transform, centerX, skylineBase, backgroundZ, cameraWidth, bandPrimary, bandSecondary);
        }
        else
        {
            BuildConstructionBackdrop(backgroundRoot.transform, centerX, skylineBase, backgroundZ, cameraWidth, bandPrimary, bandSecondary);
        }

        var horizon = CreateWorldRect(backgroundRoot.transform, "Scenery Horizon", new Vector3(centerX, skylineBase + 0.2f, backgroundZ), new Vector2(cameraWidth * 2.7f, 0.035f), new Color(horizonColor.r, horizonColor.g, horizonColor.b, 0.7f), -105);
        RegisterMovingPart(horizon.transform, 0.14f, cameraWidth * 2.8f + 30f);
        _scrollSpeed = titleScreen ? 0.28f : 0f;
    }

    private void BuildConstructionBackdrop(Transform parent, float centerX, float skylineBase, float backgroundZ, float cameraWidth, Color primary, Color secondary)
    {
        for (var i = 0; i < 32; i++)
        {
            var width = Random.Range(0.8f, 1.9f);
            var height = Random.Range(1.8f, 4.1f);
            var x = centerX + Random.Range(-cameraWidth * 1.15f, cameraWidth * 1.15f);
            var tint = i % 4 == 0 ? new Color32(61, 48, 76, 255) : new Color32(37, 39, 66, 255);
            var block = CreateWorldRect(parent, "Construction Site Block", new Vector3(x, skylineBase + height * 0.5f, backgroundZ + 0.01f), new Vector2(width, height), tint, -70);
            RegisterMovingPart(block.transform, 0.1f, cameraWidth * 2.8f + 30f);
        }

        for (var i = 0; i < 9; i++)
        {
            var x = centerX + Random.Range(-cameraWidth * 1.05f, cameraWidth * 1.05f);
            var height = Random.Range(3.1f, 5.3f);
            var jibLength = Random.Range(2.4f, 4.8f);
            var crane = new GameObject("Pixel Tower Crane");
            crane.transform.SetParent(parent, false);
            crane.transform.position = new Vector3(x, skylineBase, backgroundZ);
            var craneColor = i % 2 == 0 ? primary : secondary;
            CreateWorldRect(crane.transform, "Crane Mast", new Vector3(x, skylineBase + height * 0.5f, backgroundZ), new Vector2(0.13f, height), craneColor, -65);
            CreateWorldRect(crane.transform, "Crane Jib", new Vector3(x + jibLength * 0.43f, skylineBase + height, backgroundZ), new Vector2(jibLength, 0.12f), craneColor, -65);
            CreateWorldRect(crane.transform, "Crane Counter Jib", new Vector3(x - 0.68f, skylineBase + height, backgroundZ), new Vector2(1.5f, 0.1f), craneColor, -65);
            CreateWorldRect(crane.transform, "Crane Cable", new Vector3(x + jibLength * 0.63f, skylineBase + height - 0.58f, backgroundZ), new Vector2(0.055f, 1.1f), new Color32(208, 199, 157, 255), -66);
            RegisterMovingPart(crane.transform, 0.11f, cameraWidth * 2.8f + 30f);
        }

        for (var i = 0; i < 5; i++)
        {
            var x = centerX + Random.Range(-cameraWidth, cameraWidth);
            var width = Random.Range(1.7f, 3.1f);
            var height = Random.Range(2.2f, 3.6f);
            var scaffold = new GameObject("Pixel Scaffold");
            scaffold.transform.SetParent(parent, false);
            scaffold.transform.position = new Vector3(x, skylineBase, backgroundZ - 0.02f);
            var railColor = new Color32(160, 134, 140, 255);
            CreateWorldRect(scaffold.transform, "Scaffold Left", new Vector3(x - width * 0.5f, skylineBase + height * 0.5f, backgroundZ - 0.02f), new Vector2(0.07f, height), railColor, -60);
            CreateWorldRect(scaffold.transform, "Scaffold Right", new Vector3(x + width * 0.5f, skylineBase + height * 0.5f, backgroundZ - 0.02f), new Vector2(0.07f, height), railColor, -60);
            for (var level = 1; level < 5; level++)
            {
                CreateWorldRect(scaffold.transform, "Scaffold Crossbar", new Vector3(x, skylineBase + height * level / 5f, backgroundZ - 0.02f), new Vector2(width, 0.06f), railColor, -60);
            }

            RegisterMovingPart(scaffold.transform, 0.13f, cameraWidth * 2.8f + 30f);
        }
    }

    private void BuildForestBackdrop(Transform parent, float centerX, float skylineBase, float backgroundZ, float cameraWidth)
    {
        for (var i = 0; i < 22; i++)
        {
            var treeWidth = Random.Range(1.2f, 2.2f);
            var treeHeight = Random.Range(2.8f, 4.9f);
            var x = centerX + Random.Range(-cameraWidth * 1.25f, cameraWidth * 1.25f);
            var treeRoot = new GameObject("Stepped Pine Silhouette");
            treeRoot.transform.SetParent(parent, false);
            treeRoot.transform.position = new Vector3(x, skylineBase, backgroundZ + 0.01f);
            var depth = i % 3;
            var treeColor = depth == 0 ? new Color32(15, 90, 104, 255) : (depth == 1 ? new Color32(20, 127, 97, 255) : new Color32(31, 155, 95, 255));
            for (var tier = 0; tier < 5; tier++)
            {
                var tierWidth = treeWidth * (1f - tier * 0.17f);
                var tierY = treeHeight * (tier + 0.5f) / 5f;
                var tierHeight = treeHeight * 0.23f;
                var tierColor = tier >= 3 ? Color.Lerp(treeColor, new Color32(116, 240, 147, 255), 0.5f) : (Color)treeColor;
                CreateWorldRect(treeRoot.transform, "Pine Pixel Tier", new Vector3(x, skylineBase + tierY, backgroundZ + 0.01f), new Vector2(tierWidth, tierHeight), tierColor, -60 + depth);
            }

            CreateWorldRect(treeRoot.transform, "Pine Trunk Pixel", new Vector3(x, skylineBase + 0.14f, backgroundZ + 0.01f), new Vector2(0.18f, 0.32f), new Color32(112, 79, 73, 255), -59 + depth);
            RegisterMovingPart(treeRoot.transform, depth == 0 ? 0.06f : 0.12f + depth * 0.035f, cameraWidth * 2.8f + 30f);
        }

        for (var i = 0; i < 18; i++)
        {
            var x = centerX + Random.Range(-cameraWidth * 1.2f, cameraWidth * 1.2f);
            var y = skylineBase + Random.Range(0.9f, 3.4f);
            var firefly = CreateWorldRect(parent, "Forest Firefly", new Vector3(x, y, backgroundZ - 0.04f), Vector2.one * 0.07f, new Color32(137, 255, 179, 230), -20);
            RegisterMovingPart(firefly.transform, 0.09f, cameraWidth * 2.8f + 30f);
        }
    }

    private void BuildCityBackdrop(Transform parent, float centerX, float skylineBase, float backgroundZ, float cameraWidth, Color primary, Color secondary)
    {
        for (var i = 0; i < 48; i++)
        {
            var width = Random.Range(0.7f, 1.8f);
            var height = Random.Range(2.2f, 4.4f);
            var x = centerX + Random.Range(-cameraWidth * 1.15f, cameraWidth * 1.15f);
            var cityBlock = new GameObject("Neon City Tower");
            cityBlock.transform.SetParent(parent, false);
            cityBlock.transform.position = new Vector3(x, skylineBase + height * 0.5f, backgroundZ + 0.01f);
            var towerColor = i % 4 == 0 ? new Color32(50, 34, 98, 255) : new Color32(29, 27, 76, 255);
            CreateWorldRect(cityBlock.transform, "Tower Face", cityBlock.transform.position, new Vector2(width, height), towerColor, -70);
            for (var row = 0; row < 6; row++)
            {
                for (var column = 0; column < 2; column++)
                {
                    if (Random.value < 0.28f)
                    {
                        continue;
                    }

                    var wx = (column == 0 ? -1f : 1f) * width * 0.22f;
                    var wy = -height * 0.36f + row * height * 0.13f;
                    var windowColor = Random.value < 0.5f ? primary : secondary;
                    windowColor.a = 0.92f;
                    var window = CreateWorldRect(cityBlock.transform, "Lit Tower Window", cityBlock.transform.position, new Vector2(0.065f, 0.12f), windowColor, -65);
                    window.transform.localPosition = new Vector3(wx, wy, -0.01f);
                }
            }

            RegisterMovingPart(cityBlock.transform, 0.13f, cameraWidth * 2.8f + 30f);
        }
    }

    private void RegisterMovingPart(Transform item, float speedFactor, float wrapWidth)
    {
        _movingParts.Add(new MovingPart
        {
            Transform = item,
            SpeedFactor = speedFactor,
            WrapWidth = wrapWidth,
        });
    }

    private SpriteRenderer CreateWorldRect(Transform parent, string name, Vector3 position, Vector2 size, Color color, int order)
    {
        var item = new GameObject(name, typeof(SpriteRenderer));
        item.transform.SetParent(parent, false);
        item.transform.position = position;
        item.transform.localScale = new Vector3(size.x, size.y, 1f);
        var renderer = item.GetComponent<SpriteRenderer>();
        renderer.sprite = _whiteSprite;
        renderer.color = color;
        renderer.sortingLayerName = "Default";
        renderer.sortingOrder = order;
        return renderer;
    }

    private void Update()
    {
        var cameraX = _camera != null ? _camera.transform.position.x : 0f;
        var viewWidth = _camera != null ? _camera.orthographicSize * 2f * _camera.aspect : 20f;
        foreach (var part in _movingParts)
        {
            if (part.Transform == null)
            {
                continue;
            }

            var position = part.Transform.position;
            position.x -= _scrollSpeed * part.SpeedFactor * Time.deltaTime;
            if (position.x < cameraX - viewWidth * 0.5f - 8f)
            {
                position.x += part.WrapWidth;
            }

            part.Transform.position = position;
        }

        if (_crtGroup != null)
        {
            _flickerTimer -= Time.unscaledDeltaTime;
            if (_flickerTimer <= 0f)
            {
                _crtGroup.alpha = Random.Range(0.93f, 0.985f);
                _flickerTimer = Random.Range(0.09f, 0.24f);
            }
        }
    }

    public void SetScrollSpeed(float speed)
    {
        _scrollSpeed = Mathf.Max(0f, speed);
    }

    private void EnsureEventSystem()
    {
        var eventSystem = FindObjectOfType<EventSystem>(true);
        if (eventSystem == null)
        {
            var systemObject = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            eventSystem = systemObject.GetComponent<EventSystem>();
        }
        else if (eventSystem.GetComponent<BaseInputModule>() == null)
        {
            eventSystem.gameObject.AddComponent<StandaloneInputModule>();
        }

        var eventCanvas = eventSystem.GetComponentInParent<Canvas>();
        if (eventCanvas != null && eventCanvas != _canvas)
        {
            eventSystem.transform.SetParent(null, true);
        }
    }

    private void DisableLegacyCanvases()
    {
        var canvases = FindObjectsOfType<Canvas>(true);
        foreach (var oldCanvas in canvases)
        {
            if (oldCanvas != null && oldCanvas != _canvas && oldCanvas.gameObject.activeSelf)
            {
                oldCanvas.gameObject.SetActive(false);
            }
        }
    }

    private void OpenScenerySelect()
    {
        var screens = GetComponentsInChildren<Transform>(true);
        SetNamedScreen(screens, "Main Screen", false);
        SetNamedScreen(screens, "Scenery Select Screen", true);
    }

    private void StartScenery(Sceneries scenery)
    {
        GameSettings.Init(scenery, Difficulties.Adventure);
        SceneManager.LoadScene("In-Game");
    }

    private void RestartGame()
    {
        GameSettings.Init(GameSettings.Scenery, GameSettings.Difficulty);
        SceneManager.LoadScene("In-Game");
    }

    private void ShowScreen(GameObject hide, GameObject show)
    {
        hide.SetActive(false);
        show.SetActive(true);
    }

    private void SetNamedScreen(Transform[] screens, string screenName, bool isActive)
    {
        foreach (var item in screens)
        {
            if (item.name == screenName)
            {
                item.gameObject.SetActive(isActive);
            }
        }
    }

    private GameObject CreateScreen(string name, bool isActive)
    {
        var screen = new GameObject(name, typeof(RectTransform));
        screen.transform.SetParent(_canvas.transform, false);
        var rect = screen.GetComponent<RectTransform>();
        Stretch(rect);
        screen.SetActive(isActive);
        return screen;
    }

    private Image CreatePanel(Transform parent, string name, Vector2 position, Vector2 size, Color color)
    {
        var image = CreateImage(parent, name, color);
        var rect = image.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return image;
    }

    private Image CreateAnchoredPanel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax, Color color)
    {
        var image = CreateImage(parent, name, color);
        var rect = image.rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        return image;
    }

    private Image CreateImage(Transform parent, string name, Color color)
    {
        var imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
        imageObject.transform.SetParent(parent, false);
        var image = imageObject.GetComponent<Image>();
        image.sprite = _whiteSprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private TextMeshProUGUI CreateText(Transform parent, string name, string content, float size, Color color, TextAlignmentOptions alignment, Vector2 position, Vector2 dimensions)
    {
        var textObject = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        var rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;
        var text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = _font;
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = alignment;
        text.fontStyle = FontStyles.Bold;
        text.characterSpacing = 1.25f;
        text.enableWordWrapping = true;
        text.raycastTarget = false;
        text.outlineWidth = 0.16f;
        text.outlineColor = new Color32(2, 5, 18, 255);
        return text;
    }

    private Button CreateButton(Transform parent, string name, string label, Vector2 position, UnityEngine.Events.UnityAction action, Color accent, bool prominent)
    {
        var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        var rect = buttonObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(340f, 54f);
        var image = buttonObject.GetComponent<Image>();
        image.sprite = _whiteSprite;
        image.color = prominent ? PanelRaised : Panel;
        var outline = buttonObject.AddComponent<Outline>();
        outline.effectColor = accent;
        outline.effectDistance = new Vector2(2f, -2f);
        var button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        var colors = button.colors;
        colors.normalColor = prominent ? PanelRaised : Panel;
        colors.highlightedColor = new Color32(38, 58, 111, 255);
        colors.pressedColor = accent;
        colors.selectedColor = colors.highlightedColor;
        colors.disabledColor = new Color32(28, 31, 52, 255);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(action);
        CreateText(buttonObject.transform, name + " Text", label, 18f, accent, TextAlignmentOptions.Center, Vector2.zero, new Vector2(318f, 48f));
        return button;
    }

    private void AddOutline(GameObject target, Color color, Vector2 distance)
    {
        var outline = target.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = distance;
        outline.useGraphicAlpha = true;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static Sprite CreateWhiteSprite()
    {
        var texture = Texture2D.whiteTexture;
        return Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
    }
}

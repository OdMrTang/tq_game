using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class SoloBilliardsApp : MonoBehaviour
{
    private const float LandscapeReferenceWidth = 1920f;
    private const float LandscapeReferenceHeight = 1080f;

    private readonly string[] cueNames = { "经典木杆", "黑曜之刃", "璀璨星辰", "烈焰红莲", "翡翠龙纹" };
    private readonly string[] skinNames = { "经典绿茵", "深海蓝", "皇家红", "暗夜黑", "鎏金时代", "靛黑之夜" };
    private readonly string[] characterNames = { "凌云", "维克多", "纱织", "马库斯" };
    private readonly string[] chapterNames = { "第1章 新手之路", "第2章 进阶挑战", "第3章 专家之路", "第4章 高难残局" };
    private readonly string[] missionNames =
    {
        "赢得3场比赛",
        "单杆得分超过100分",
        "完成1次一杆清台",
        "使用右塞击球5次",
        "分享游戏1次",
    };

    private Canvas canvas;
    private CanvasScaler scaler;
    private RectTransform safeRoot;
    private RectTransform screenRoot;
    private RectTransform modalRoot;
    private Camera worldCamera;
    private SoloBilliardsGameBoard board;
    private GameObject boardHost;
    private RectTransform currentDesignFrame;
    private Text hudBanner;
    private Text hudCenterTitle;
    private Text hudScore;
    private Text hudMode;
    private Text hudTarget;
    private Text hudTurnPill;
    private Text hudPowerValue;
    private Text hudAimAngle;
    private Text hudPrecisionLabel;
    private Text hudPlayerName;
    private Text hudRightName;
    private Text hudShotLabel;
    private Text freeBallLabel;
    private RectTransform hudPlayerBallRow;
    private RectTransform hudAiBallRow;
    private RectTransform hudPowerIndicator;
    private RectTransform powerPanel;
    private RectTransform spinTouchArea;
    private Image hudPowerFill;
    private Image hudShotImage;
    private Image hudBannerImage;
    private Image hudStateTint;
    private Image freeBallImage;
    private RectTransform hudSpinDot;
    private Image[] hudSpinButtonImages;
    private Text[] hudSpinButtonTexts;
    private string playerBallRowKey = string.Empty;
    private string aiBallRowKey = string.Empty;
    private GameObject freeBallButton;
    private GameObject freeBallResetButton;
    private GameObject undoButton;
    private Button hudShotButton;
    private bool shotHeld;
    private bool highPowerVibrated;
    private bool precisionAimHeld;
    private bool precisionAimToggle;
    private float pinchDistance;
    private float viewZoom = 4.9f;
    private bool tutorialSeen;
    private bool aimAssist = true;
    private bool leftHandMode;
    private bool vibration = true;
    private bool soundEnabled = true;
    private bool musicEnabled = true;
    private int aimAssistStrength = 1;
    private int qualityLevel = 2;
    private int frameRateLimit = 60;
    private bool currentScreenUsesDesign;
    private bool useDesignCuts = false;
    private float bannerTimer;
    private SoloBilliardsMode pendingMode = SoloBilliardsMode.Classic8;
    private SoloBilliardsDifficulty selectedDifficulty = SoloBilliardsDifficulty.Normal;
    private int level = 12;
    private int exp = 320;
    private int coins = 12680;
    private int gems = 320;
    private int signDays = 7;
    private int totalMatches;
    private int totalWins;
    private int totalPots;
    private int totalFouls;
    private bool localVersusEnabled;
    private SoloBilliardsMode localVersusRules = SoloBilliardsMode.Classic8;
    private int localBestOf = 3;
    private int localBreakPlayer;
    private int localSeriesPlayerOneWins;
    private int localSeriesPlayerTwoWins;
    private bool localSeriesComplete;
    private string localPlayerOneName = "玩家 1";
    private string localPlayerTwoName = "玩家 2";
    private readonly Dictionary<string, Sprite> gameSprites = new();

    private void Awake()
    {
        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        Screen.fullScreen = true;
        leftHandMode = PlayerPrefs.GetInt("solo_left_hand", 0) == 1;
        aimAssist = PlayerPrefs.GetInt("solo_aim_assist", 1) == 1;
        vibration = PlayerPrefs.GetInt("solo_vibration", 1) == 1;
        soundEnabled = PlayerPrefs.GetInt("solo_sound", 1) == 1;
        musicEnabled = PlayerPrefs.GetInt("solo_music", 1) == 1;
        aimAssistStrength = PlayerPrefs.GetInt("solo_aim_strength", 1);
        qualityLevel = PlayerPrefs.GetInt("solo_quality", 2);
        frameRateLimit = PlayerPrefs.GetInt("solo_fps", 60);
        Application.targetFrameRate = frameRateLimit;
        QualitySettings.SetQualityLevel(Mathf.Clamp(qualityLevel, 0, QualitySettings.names.Length - 1), true);
        tutorialSeen = PlayerPrefs.GetInt("solo_tutorial_seen", 0) == 1;
        signDays = PlayerPrefs.GetInt("solo_sign_days", signDays);
        totalMatches = PlayerPrefs.GetInt("solo_total_matches", 0);
        totalWins = PlayerPrefs.GetInt("solo_total_wins", 0);
        totalPots = PlayerPrefs.GetInt("solo_total_pots", 0);
        totalFouls = PlayerPrefs.GetInt("solo_total_fouls", 0);
        localPlayerOneName = PlayerPrefs.GetString("solo_player_one", localPlayerOneName);
        localPlayerTwoName = PlayerPrefs.GetString("solo_player_two", localPlayerTwoName);
    }

    private void Start()
    {
        BuildRuntime();
        StartCoroutine(BootSequence());
    }

    private void Update()
    {
        if (board != null)
        {
            board.Tick(Time.deltaTime);
            board.TickCharge(Time.deltaTime, shotHeld);
            HandleViewGestures();
            RefreshGameHud();
        }

        if (bannerTimer > 0f && hudBanner != null)
        {
            bannerTimer -= Time.deltaTime;
            if (bannerTimer <= 0f)
            {
                hudBanner.text = string.Empty;
                if (hudBannerImage != null)
                {
                    var color = hudBannerImage.color;
                    color.a = 0f;
                    hudBannerImage.color = color;
                }
                if (hudStateTint != null)
                {
                    var color = hudStateTint.color;
                    color.a = 0f;
                    hudStateTint.color = color;
                }
            }
        }
    }

    private void OnDestroy()
    {
        SaveProgressPrefs();
    }

    private void SaveProgressPrefs()
    {
        PlayerPrefs.SetInt("solo_left_hand", leftHandMode ? 1 : 0);
        PlayerPrefs.SetInt("solo_aim_assist", aimAssist ? 1 : 0);
        PlayerPrefs.SetInt("solo_vibration", vibration ? 1 : 0);
        PlayerPrefs.SetInt("solo_sound", soundEnabled ? 1 : 0);
        PlayerPrefs.SetInt("solo_music", musicEnabled ? 1 : 0);
        PlayerPrefs.SetInt("solo_aim_strength", aimAssistStrength);
        PlayerPrefs.SetInt("solo_quality", qualityLevel);
        PlayerPrefs.SetInt("solo_fps", frameRateLimit);
        PlayerPrefs.SetInt("solo_tutorial_seen", tutorialSeen ? 1 : 0);
        PlayerPrefs.SetInt("solo_sign_days", signDays);
        PlayerPrefs.SetInt("solo_total_matches", totalMatches);
        PlayerPrefs.SetInt("solo_total_wins", totalWins);
        PlayerPrefs.SetInt("solo_total_pots", totalPots);
        PlayerPrefs.SetInt("solo_total_fouls", totalFouls);
        PlayerPrefs.SetString("solo_player_one", localPlayerOneName);
        PlayerPrefs.SetString("solo_player_two", localPlayerTwoName);
        PlayerPrefs.Save();
    }

    private IEnumerator BootSequence()
    {
        ShowLoadingScreen();
        float progress = 0f;
        while (progress < 1f)
        {
            progress += Time.deltaTime * 0.9f;
            UpdateLoadingProgress(progress);
            yield return null;
        }

        ShowHomeScreen();
    }

    private void BuildRuntime()
    {
        if (EventSystem.current == null)
        {
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            DontDestroyOnLoad(eventSystem);
        }

        var canvasGo = new GameObject("SoloBilliardsCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(canvasGo);
        canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(LandscapeReferenceWidth, LandscapeReferenceHeight);
        scaler.matchWidthOrHeight = 0.5f;

        safeRoot = SoloBilliardsUi.CreateNode("SafeArea", canvas.transform);
        modalRoot = SoloBilliardsUi.CreateNode("ModalLayer", canvas.transform);
        SoloBilliardsUi.Stretch(modalRoot, Vector2.zero, Vector2.zero);

        var cameraGo = new GameObject("BoardCamera");
        DontDestroyOnLoad(cameraGo);
        worldCamera = cameraGo.AddComponent<Camera>();
        worldCamera.clearFlags = CameraClearFlags.SolidColor;
        worldCamera.backgroundColor = new Color(0.03f, 0.04f, 0.05f, 1f);
        worldCamera.orthographic = true;
        worldCamera.orthographicSize = 4.9f;
        worldCamera.transform.position = new Vector3(0f, 0f, -10f);
        worldCamera.enabled = false;

        boardHost = new GameObject("SoloBilliardsBoard");
        DontDestroyOnLoad(boardHost);
        board = boardHost.AddComponent<SoloBilliardsGameBoard>();
        board.Initialize(worldCamera);
        board.TurnEnded += OnBoardTurnEnded;
        boardHost.SetActive(false);
        ApplySafeArea();
    }

    private void ApplySafeArea()
    {
        Rect area = Screen.safeArea;
        if (area.width <= 0f || area.height <= 0f)
        {
            SoloBilliardsUi.Stretch(safeRoot, Vector2.zero, Vector2.zero);
            return;
        }

        Vector2 anchorMin = area.position;
        Vector2 anchorMax = area.position + area.size;
        anchorMin.x /= Screen.width;
        anchorMin.y /= Screen.height;
        anchorMax.x /= Screen.width;
        anchorMax.y /= Screen.height;
        safeRoot.anchorMin = anchorMin;
        safeRoot.anchorMax = anchorMax;
        safeRoot.offsetMin = Vector2.zero;
        safeRoot.offsetMax = Vector2.zero;
    }

    private RectTransform BeginScreen(string name, bool landscape)
    {
        shotHeld = false;
        // The game is intentionally landscape-first. Keeping one reference frame prevents
        // the old portrait cuts from forcing a second, distorted layout system.
        SwitchOrientation(true);
        ApplySafeArea();

        if (screenRoot != null)
        {
            Destroy(screenRoot.gameObject);
        }

        ClearModals();
        screenRoot = SoloBilliardsUi.CreateNode(name, safeRoot);
        SoloBilliardsUi.Stretch(screenRoot, Vector2.zero, Vector2.zero);

        currentScreenUsesDesign = false;
        currentDesignFrame = null;

        if (useDesignCuts)
        {
            var designPath = GetDesignScreenPath(name);
            if (!string.IsNullOrEmpty(designPath))
            {
                if (!landscape)
                {
                    boardHost.SetActive(false);
                    worldCamera.enabled = false;
                }

                currentDesignFrame = AddDesignFrame(screenRoot, designPath);
                currentScreenUsesDesign = currentDesignFrame != null;
                if (currentScreenUsesDesign)
                {
                    return screenRoot;
                }
            }
        }

        bool isGameScreen = name == "Game";
        if (!isGameScreen)
        {
            boardHost.SetActive(false);
            worldCamera.enabled = false;
            BuildMenuBackground(screenRoot);
        }

        return screenRoot;
    }

    private bool UseDesignScreenIfAvailable(RectTransform root)
    {
        if (!currentScreenUsesDesign || currentDesignFrame == null)
        {
            return false;
        }

        BuildDesignHotspots(root.name, currentDesignFrame);
        return true;
    }

    private string GetDesignScreenPath(string screenName)
    {
        return screenName switch
        {
            "Loading" => "DesignCuts2/Portrait/loading_ref",
            // Keep the first-run flow light; the live screens below expose only the core game loop.
            "Home" => null,
            "ModeSelect" => null,
            "Difficulty" => null,
            "Chapters" => "DesignCuts2/Portrait/chapters_ref",
            "Daily" => "DesignCuts2/Portrait/daily_ref",
            "LocalVersus" => "DesignCuts2/Portrait/local_ref",
            "Cues" => "DesignCuts2/Portrait/cues_list_ref",
            "Skins" => "DesignCuts2/Portrait/skins_ref",
            "Characters" => "DesignCuts2/Portrait/characters_ref",
            "Achievements" => "DesignCuts2/Portrait/achievements_ref",
            "Missions" => "DesignCuts2/Portrait/missions_ref",
            "Stats" => "DesignCuts2/Portrait/stats_ref",
            // The match screen must stay live-rendered so aiming, charging and ball physics are visible.
            "Game" => null,
            "ResultWin" => "DesignCuts2/Portrait/win_ref",
            "ResultLose" => "DesignCuts2/Portrait/lose_ref",
            "Reward" => "DesignCuts2/Portrait/reward_ref",
            "LevelUp" => "DesignCuts2/Portrait/levelup_ref",
            _ => null,
        };
    }

    private RectTransform AddDesignFrame(RectTransform parent, string resourcePath, bool preserveAspect = false)
    {
        var texture = Resources.Load<Texture2D>(resourcePath);
        if (texture == null)
        {
            Debug.LogWarning("Missing design cut: " + resourcePath);
            return null;
        }

        var backdrop = SoloBilliardsUi.CreateNode("DesignBackdrop", parent);
        SoloBilliardsUi.Stretch(backdrop, Vector2.zero, Vector2.zero);
        var backdropColor = preserveAspect ? new Color(0f, 0f, 0f, 0.64f) : Color.black;
        SoloBilliardsUi.AddImage(backdrop, backdropColor, SoloBilliardsTheme.GetRoundedSprite()).raycastTarget = false;

        var frame = SoloBilliardsUi.CreateNode("DesignFrame", backdrop);
        if (preserveAspect)
        {
            var textureAspect = texture.width / (float)texture.height;
            var modalScale = textureAspect < 1f ? 0.74f : 0.86f;
            var maxSize = scaler.referenceResolution * modalScale;
            var maxAspect = maxSize.x / maxSize.y;
            var size = textureAspect > maxAspect
                ? new Vector2(maxSize.x, maxSize.x / textureAspect)
                : new Vector2(maxSize.y * textureAspect, maxSize.y);
            SoloBilliardsUi.Anchor(frame, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), size, Vector2.zero);
        }
        else
        {
            SoloBilliardsUi.Stretch(frame, Vector2.zero, Vector2.zero);
        }
        var image = SoloBilliardsUi.AddAspectRawImage(frame, texture, Color.white, texture.width / (float)texture.height, AspectRatioFitter.AspectMode.EnvelopeParent);
        image.raycastTarget = false;
        return frame;
    }

    private Button AddDesignHotspot(RectTransform parent, Rect normalizedRect, UnityEngine.Events.UnityAction action)
    {
        var hotspot = SoloBilliardsUi.CreateNode("Hotspot", parent);
        hotspot.anchorMin = new Vector2(normalizedRect.xMin, normalizedRect.yMin);
        hotspot.anchorMax = new Vector2(normalizedRect.xMax, normalizedRect.yMax);
        hotspot.offsetMin = Vector2.zero;
        hotspot.offsetMax = Vector2.zero;
        var image = hotspot.gameObject.AddComponent<Image>();
        image.color = new Color(1f, 1f, 1f, 0.001f);
        var button = hotspot.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(action);
        return button;
    }

    private SoloBilliardsGestureRelay AddDesignGestureHotspot(RectTransform parent, Rect normalizedRect)
    {
        var hotspot = SoloBilliardsUi.CreateNode("GestureHotspot", parent);
        hotspot.anchorMin = new Vector2(normalizedRect.xMin, normalizedRect.yMin);
        hotspot.anchorMax = new Vector2(normalizedRect.xMax, normalizedRect.yMax);
        hotspot.offsetMin = Vector2.zero;
        hotspot.offsetMax = Vector2.zero;
        var image = hotspot.gameObject.AddComponent<Image>();
        image.color = new Color(1f, 1f, 1f, 0.001f);
        return hotspot.gameObject.AddComponent<SoloBilliardsGestureRelay>();
    }

    private void BuildDesignHotspots(string screenName, RectTransform frame)
    {
        switch (screenName)
        {
            case "Home":
                AddDesignHotspot(frame, new Rect(0.14f, 0.15f, 0.72f, 0.14f), ShowModeSelectScreen);
                AddDesignHotspot(frame, new Rect(0.03f, 0.56f, 0.22f, 0.10f), ShowMissionScreen);
                AddDesignHotspot(frame, new Rect(0.03f, 0.44f, 0.22f, 0.10f), ShowAchievementScreen);
                AddDesignHotspot(frame, new Rect(0.03f, 0.32f, 0.22f, 0.10f), ShowSignInModal);
                AddDesignHotspot(frame, new Rect(0.25f, 0.02f, 0.22f, 0.12f), ShowCueScreen);
                AddDesignHotspot(frame, new Rect(0.72f, 0.02f, 0.24f, 0.12f), ShowStatsScreen);
                break;
            case "ModeSelect":
                AddDesignHotspot(frame, new Rect(0.00f, 0.86f, 0.18f, 0.12f), ShowHomeScreen);
                AddDesignHotspot(frame, new Rect(0.06f, 0.68f, 0.88f, 0.15f), () =>
                {
                    localVersusEnabled = false;
                    pendingMode = SoloBilliardsMode.Practice;
                    StartGame();
                });
                AddDesignHotspot(frame, new Rect(0.06f, 0.52f, 0.88f, 0.15f), () =>
                {
                    localVersusEnabled = false;
                    pendingMode = SoloBilliardsMode.Classic8;
                    ShowDifficultyScreen();
                });
                AddDesignHotspot(frame, new Rect(0.06f, 0.36f, 0.88f, 0.15f), () =>
                {
                    localVersusEnabled = false;
                    pendingMode = SoloBilliardsMode.NineBall;
                    ShowDifficultyScreen();
                });
                AddDesignHotspot(frame, new Rect(0.06f, 0.20f, 0.88f, 0.15f), ShowChapterScreen);
                AddDesignHotspot(frame, new Rect(0.06f, 0.04f, 0.88f, 0.15f), ShowLocalVersusScreen);
                break;
            case "Difficulty":
                AddDesignHotspot(frame, new Rect(0.05f, 0.87f, 0.12f, 0.08f), ShowModeSelectScreen);
                AddDesignHotspot(frame, new Rect(0.10f, 0.30f, 0.24f, 0.42f), () => selectedDifficulty = SoloBilliardsDifficulty.Easy);
                AddDesignHotspot(frame, new Rect(0.38f, 0.30f, 0.24f, 0.42f), () => selectedDifficulty = SoloBilliardsDifficulty.Normal);
                AddDesignHotspot(frame, new Rect(0.66f, 0.30f, 0.24f, 0.42f), () => selectedDifficulty = SoloBilliardsDifficulty.Hard);
                AddDesignHotspot(frame, new Rect(0.24f, 0.07f, 0.52f, 0.10f), StartGame);
                break;
            case "Chapters":
                AddDesignHotspot(frame, new Rect(0.05f, 0.87f, 0.12f, 0.08f), ShowModeSelectScreen);
                AddDesignHotspot(frame, new Rect(0.14f, 0.06f, 0.72f, 0.12f), () =>
                {
                    pendingMode = SoloBilliardsMode.Challenge;
                    StartGame();
                });
                break;
            case "Daily":
                AddDesignHotspot(frame, new Rect(0.05f, 0.87f, 0.12f, 0.08f), ShowHomeScreen);
                AddDesignHotspot(frame, new Rect(0.22f, 0.14f, 0.56f, 0.12f), () =>
                {
                    pendingMode = SoloBilliardsMode.Challenge;
                    StartGame();
                });
                break;
            case "LocalVersus":
                AddDesignHotspot(frame, new Rect(0.05f, 0.87f, 0.12f, 0.08f), ShowModeSelectScreen);
                AddDesignNameInput(frame, new Rect(0.07f, 0.67f, 0.25f, 0.10f), true);
                AddDesignNameInput(frame, new Rect(0.68f, 0.67f, 0.25f, 0.10f), false);
                AddDesignHotspot(frame, new Rect(0.20f, 0.49f, 0.25f, 0.08f), () =>
                {
                    localVersusRules = SoloBilliardsMode.Classic8;
                    ShowLocalVersusScreen();
                });
                AddDesignHotspot(frame, new Rect(0.48f, 0.49f, 0.25f, 0.08f), () =>
                {
                    localVersusRules = SoloBilliardsMode.NineBall;
                    ShowLocalVersusScreen();
                });
                AddDesignHotspot(frame, new Rect(0.20f, 0.37f, 0.22f, 0.08f), () =>
                {
                    localBestOf = 1;
                    ShowLocalVersusScreen();
                });
                AddDesignHotspot(frame, new Rect(0.40f, 0.37f, 0.22f, 0.08f), () =>
                {
                    localBestOf = 3;
                    ShowLocalVersusScreen();
                });
                AddDesignHotspot(frame, new Rect(0.60f, 0.37f, 0.22f, 0.08f), () =>
                {
                    localBestOf = 5;
                    ShowLocalVersusScreen();
                });
                AddDesignHotspot(frame, new Rect(0.20f, 0.25f, 0.22f, 0.08f), () =>
                {
                    localBreakPlayer = 0;
                    ShowLocalVersusScreen();
                });
                AddDesignHotspot(frame, new Rect(0.40f, 0.25f, 0.22f, 0.08f), () =>
                {
                    localBreakPlayer = 1;
                    ShowLocalVersusScreen();
                });
                AddDesignHotspot(frame, new Rect(0.60f, 0.25f, 0.22f, 0.08f), () =>
                {
                    localBreakPlayer = 2;
                    ShowLocalVersusScreen();
                });
                AddDesignHotspot(frame, new Rect(0.20f, 0.08f, 0.60f, 0.10f), StartGame);
                break;
            case "Cues":
                AddDesignHotspot(frame, new Rect(0.05f, 0.87f, 0.12f, 0.08f), ShowHomeScreen);
                AddDesignHotspot(frame, new Rect(0.36f, 0.03f, 0.26f, 0.08f), ShowSkinScreen);
                AddDesignHotspot(frame, new Rect(0.62f, 0.03f, 0.22f, 0.08f), ShowCharacterScreen);
                break;
            case "Skins":
                AddDesignHotspot(frame, new Rect(0.05f, 0.87f, 0.12f, 0.08f), ShowCueScreen);
                AddDesignHotspot(frame, new Rect(0.18f, 0.03f, 0.22f, 0.08f), ShowCueScreen);
                AddDesignHotspot(frame, new Rect(0.62f, 0.03f, 0.22f, 0.08f), ShowCharacterScreen);
                break;
            case "Characters":
                AddDesignHotspot(frame, new Rect(0.05f, 0.87f, 0.12f, 0.08f), ShowHomeScreen);
                AddDesignHotspot(frame, new Rect(0.10f, 0.03f, 0.42f, 0.08f), ShowLevelUpModal);
                AddDesignHotspot(frame, new Rect(0.52f, 0.03f, 0.40f, 0.08f), ShowRewardModal);
                break;
            case "Achievements":
            case "Missions":
            case "Stats":
                AddDesignHotspot(frame, new Rect(0.05f, 0.87f, 0.12f, 0.08f), ShowHomeScreen);
                break;
        }
    }

    private void AddDesignNameInput(RectTransform parent, Rect normalizedRect, bool firstPlayer)
    {
        var inputRect = SoloBilliardsUi.CreateNode(firstPlayer ? "PlayerOneName" : "PlayerTwoName", parent);
        inputRect.anchorMin = new Vector2(normalizedRect.xMin, normalizedRect.yMin);
        inputRect.anchorMax = new Vector2(normalizedRect.xMax, normalizedRect.yMax);
        inputRect.offsetMin = Vector2.zero;
        inputRect.offsetMax = Vector2.zero;
        SoloBilliardsUi.AddImage(inputRect, new Color(0f, 0f, 0f, 0.001f));

        var input = inputRect.gameObject.AddComponent<InputField>();
        var textRect = SoloBilliardsUi.CreateNode("Text", inputRect);
        SoloBilliardsUi.Stretch(textRect, new Vector2(8f, 4f), new Vector2(-8f, -4f));
        var text = SoloBilliardsUi.AddText(textRect, firstPlayer ? localPlayerOneName : localPlayerTwoName, 22, TextAnchor.MiddleCenter, SoloBilliardsTheme.Text, FontStyle.Bold);
        text.raycastTarget = false;
        input.textComponent = text;
        input.text = text.text;
        input.characterLimit = 8;
        input.onEndEdit.AddListener(value =>
        {
            var normalized = string.IsNullOrWhiteSpace(value) ? (firstPlayer ? "玩家 1" : "玩家 2") : value.Trim();
            if (firstPlayer)
            {
                localPlayerOneName = normalized;
            }
            else
            {
                localPlayerTwoName = normalized;
            }

            SaveProgressPrefs();
        });
    }

    private void SwitchOrientation(bool landscape)
    {
        Screen.orientation = ScreenOrientation.LandscapeLeft;
        scaler.referenceResolution = new Vector2(LandscapeReferenceWidth, LandscapeReferenceHeight);
        worldCamera.enabled = landscape;
    }

    private void ClearModals()
    {
        for (int index = modalRoot.childCount - 1; index >= 0; index--)
        {
            Destroy(modalRoot.GetChild(index).gameObject);
        }
    }

    private void BuildMenuBackground(Transform parent)
    {
        var bg = SoloBilliardsUi.CreateNode("Background", parent);
        SoloBilliardsUi.Stretch(bg, Vector2.zero, Vector2.zero);
        var backdropTexture = Resources.Load<Texture2D>("ArtCuts/Landscape/home_backdrop");
        RawImage backdropImage;
        if (backdropTexture != null)
        {
            backdropImage = SoloBilliardsUi.AddAspectRawImage(bg, backdropTexture, Color.white, backdropTexture.width / (float)backdropTexture.height);
        }
        else
        {
            backdropImage = SoloBilliardsUi.AddRawImage(bg, SoloBilliardsTheme.GetDarkNoiseTexture(), Color.white);
        }

        backdropImage.raycastTarget = false;

        var shade = SoloBilliardsUi.CreateNode("Shade", bg);
        SoloBilliardsUi.Stretch(shade, Vector2.zero, Vector2.zero);
        var shadeImage = SoloBilliardsUi.AddImage(shade, new Color(0.01f, 0.02f, 0.025f, 0.58f), SoloBilliardsTheme.GetRoundedSprite());
        shadeImage.raycastTarget = false;

        var horizon = SoloBilliardsUi.CreateNode("Horizon", bg);
        SoloBilliardsUi.Anchor(horizon, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 460f), Vector2.zero);
        var horizonImage = SoloBilliardsUi.AddImage(horizon, new Color(0.01f, 0.02f, 0.025f, 0.34f), SoloBilliardsTheme.GetRoundedSprite());
        horizonImage.raycastTarget = false;

        var accent = SoloBilliardsUi.CreateNode("Accent", bg);
        SoloBilliardsUi.Anchor(accent, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, 360f), new Vector2(44f, -150f));
        var accentImage = SoloBilliardsUi.AddImage(accent, SoloBilliardsTheme.Gold, SoloBilliardsTheme.GetRoundedSprite());
        accentImage.raycastTarget = false;
    }

    private void ShowLoadingScreen()
    {
        var root = BeginScreen("Loading", false);
        if (UseDesignScreenIfAvailable(root))
        {
            return;
        }

        var title = SoloBilliardsUi.CreateNode("Title", root);
        SoloBilliardsUi.Anchor(title, new Vector2(0.5f, 0.75f), new Vector2(0.5f, 0.75f), new Vector2(0.5f, 0.5f), new Vector2(700f, 140f), Vector2.zero);
        var titleText = SoloBilliardsUi.AddText(title, "单机台球", 92, TextAnchor.MiddleCenter, SoloBilliardsTheme.Gold, FontStyle.Bold);
        SoloBilliardsUi.AddShadow(titleText, new Color(0f, 0f, 0f, 0.55f), new Vector2(0f, -8f));

        var subtitle = SoloBilliardsUi.CreateNode("Subtitle", root);
        SoloBilliardsUi.Anchor(subtitle, new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.5f), new Vector2(500f, 60f), Vector2.zero);
        SoloBilliardsUi.AddText(subtitle, "轻竞技 · 高质感 · 单机可玩", 30, TextAnchor.MiddleCenter, SoloBilliardsTheme.TextMuted);

        var bar = SoloBilliardsUi.CreateNode("Bar", root);
        SoloBilliardsUi.Anchor(bar, new Vector2(0.5f, 0.16f), new Vector2(0.5f, 0.16f), new Vector2(0.5f, 0.5f), new Vector2(700f, 40f), Vector2.zero);
        SoloBilliardsUi.AddImage(bar, new Color(0f, 0f, 0f, 0.35f));

        var fill = SoloBilliardsUi.CreateNode("Fill", bar);
        hudPowerFill = SoloBilliardsUi.AddImage(fill, SoloBilliardsTheme.GreenBright);
        fill.anchorMin = new Vector2(0f, 0f);
        fill.anchorMax = new Vector2(0.2f, 1f);
        fill.offsetMin = new Vector2(4f, 4f);
        fill.offsetMax = new Vector2(-4f, -4f);

        var progressLabel = SoloBilliardsUi.CreateNode("Progress", root);
        SoloBilliardsUi.Anchor(progressLabel, new Vector2(0.5f, 0.11f), new Vector2(0.5f, 0.11f), new Vector2(0.5f, 0.5f), new Vector2(500f, 50f), Vector2.zero);
        hudPowerValue = SoloBilliardsUi.AddText(progressLabel, "加载中 0%", 28, TextAnchor.MiddleCenter, SoloBilliardsTheme.Text);
    }

    private void UpdateLoadingProgress(float progress)
    {
        if (hudPowerFill != null)
        {
            hudPowerFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);
        }

        if (hudPowerValue != null)
        {
            hudPowerValue.text = $"加载中 {Mathf.RoundToInt(progress * 100f)}%";
        }
    }

    private void ShowHomeScreen()
    {
        localVersusEnabled = false;
        var root = BeginScreen("Home", true);

        var brand = SoloBilliardsUi.CreateNode("Brand", root);
        SoloBilliardsUi.Anchor(brand, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(620f, 74f), new Vector2(92f, -64f));
        var brandText = SoloBilliardsUi.AddText(brand, "单机台球", 42, TextAnchor.MiddleLeft, SoloBilliardsTheme.Text, FontStyle.Bold);
        SoloBilliardsUi.AddShadow(brandText, new Color(0f, 0f, 0f, 0.7f), new Vector2(0f, -3f));

        var status = SoloBilliardsUi.CreateNode("Status", root);
        SoloBilliardsUi.Anchor(status, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(620f, 34f), new Vector2(96f, -104f));
        SoloBilliardsUi.AddText(status, "OFFLINE PLAY  /  一个人也能随时开局", 18, TextAnchor.MiddleLeft, SoloBilliardsTheme.TextMuted);

        var settings = SoloBilliardsUi.CreateTextButton(root, "Settings", "设置", new Color(0f, 0f, 0f, 0.58f), SoloBilliardsTheme.Text, 24, ShowSettingsModal);
        SoloBilliardsUi.Anchor(settings.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(154f, 64f), new Vector2(-92f, -64f));

        var hero = CreatePanel(root, new Vector2(0.5f, 0.5f), new Vector2(980f, 720f), new Color(0.035f, 0.055f, 0.06f, 0.86f));
        hero.anchoredPosition = new Vector2(-380f, -20f);
        var heroLine = SoloBilliardsUi.CreateNode("Line", hero);
        SoloBilliardsUi.Anchor(heroLine, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(8f, 260f), new Vector2(48f, -48f));
        SoloBilliardsUi.AddImage(heroLine, SoloBilliardsTheme.Gold, SoloBilliardsTheme.GetRoundedSprite());

        var heroEyebrow = SoloBilliardsUi.CreateNode("Eyebrow", hero);
        SoloBilliardsUi.Anchor(heroEyebrow, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(720f, 34f), new Vector2(92f, -70f));
        SoloBilliardsUi.AddText(heroEyebrow, "ONE TABLE. ONE SHOT.", 20, TextAnchor.MiddleLeft, SoloBilliardsTheme.Gold, FontStyle.Bold);

        var title = SoloBilliardsUi.CreateNode("Title", hero);
        SoloBilliardsUi.Anchor(title, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(760f, 120f), new Vector2(92f, -106f));
        var titleText = SoloBilliardsUi.AddText(title, "一杆上桌", 84, TextAnchor.MiddleLeft, SoloBilliardsTheme.Text, FontStyle.Bold);
        SoloBilliardsUi.AddShadow(titleText, new Color(0f, 0f, 0f, 0.75f), new Vector2(0f, -6f));

        var subtitle = SoloBilliardsUi.CreateNode("Subtitle", hero);
        SoloBilliardsUi.Anchor(subtitle, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(740f, 62f), new Vector2(96f, -238f));
        SoloBilliardsUi.AddText(subtitle, "无联网、无等待，瞄准、蓄力、击球。", 28, TextAnchor.MiddleLeft, SoloBilliardsTheme.TextMuted);

        var quickStart = SoloBilliardsUi.CreateTextButton(hero, "QuickStart", "快速开始  ·  8球经典", new Color(0.9f, 0.7f, 0.25f, 1f), new Color(0.19f, 0.13f, 0.02f, 1f), 38, StartQuickMatch);
        SoloBilliardsUi.Anchor(quickStart.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(570f, 112f), new Vector2(92f, 104f));

        var practice = SoloBilliardsUi.CreateTextButton(hero, "Practice", "练习", SoloBilliardsTheme.PanelSoft, SoloBilliardsTheme.Text, 28, StartPracticeMatch);
        SoloBilliardsUi.Anchor(practice.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(270f, 76f), new Vector2(92f, 28f));

        var nineBall = SoloBilliardsUi.CreateTextButton(hero, "NineBall", "9球挑战", SoloBilliardsTheme.PanelSoft, SoloBilliardsTheme.Text, 28, StartNineBallMatch);
        SoloBilliardsUi.Anchor(nineBall.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(270f, 76f), new Vector2(392f, 28f));

        var modes = CreatePanel(root, new Vector2(0.5f, 0.5f), new Vector2(520f, 720f), new Color(0.025f, 0.035f, 0.04f, 0.88f));
        modes.anchoredPosition = new Vector2(420f, -20f);
        var modeTitle = SoloBilliardsUi.CreateNode("Title", modes);
        SoloBilliardsUi.Anchor(modeTitle, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(420f, 48f), new Vector2(44f, -52f));
        SoloBilliardsUi.AddText(modeTitle, "快速入口", 30, TextAnchor.MiddleLeft, SoloBilliardsTheme.Text, FontStyle.Bold);
        var modeHint = SoloBilliardsUi.CreateNode("Hint", modes);
        SoloBilliardsUi.Anchor(modeHint, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(420f, 34f), new Vector2(44f, -92f));
        SoloBilliardsUi.AddText(modeHint, "选择一种节奏，马上开始。", 20, TextAnchor.MiddleLeft, SoloBilliardsTheme.TextMuted);

        var modeClassic = SoloBilliardsUi.CreateTextButton(modes, "Classic", "8球经典\nAI 对战", new Color(0.12f, 0.34f, 0.48f, 0.92f), SoloBilliardsTheme.Text, 28, StartQuickMatch);
        SoloBilliardsUi.Anchor(modeClassic.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(432f, 154f), new Vector2(44f, 330f));
        var modePractice = SoloBilliardsUi.CreateTextButton(modes, "Practice", "练习模式\n自由走位", new Color(0.12f, 0.34f, 0.24f, 0.92f), SoloBilliardsTheme.Text, 28, StartPracticeMatch);
        SoloBilliardsUi.Anchor(modePractice.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(432f, 154f), new Vector2(44f, 150f));
        var modeNine = SoloBilliardsUi.CreateTextButton(modes, "Nine", "9球挑战\n顺序清台", new Color(0.48f, 0.27f, 0.1f, 0.92f), SoloBilliardsTheme.Text, 28, StartNineBallMatch);
        SoloBilliardsUi.Anchor(modeNine.GetComponent<RectTransform>(), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(432f, 154f), new Vector2(44f, -30f));
    }

    private void StartQuickMatch()
    {
        localVersusEnabled = false;
        pendingMode = SoloBilliardsMode.Classic8;
        selectedDifficulty = SoloBilliardsDifficulty.Normal;
        StartGame();
    }

    private void StartPracticeMatch()
    {
        localVersusEnabled = false;
        pendingMode = SoloBilliardsMode.Practice;
        StartGame();
    }

    private void StartNineBallMatch()
    {
        localVersusEnabled = false;
        pendingMode = SoloBilliardsMode.NineBall;
        selectedDifficulty = SoloBilliardsDifficulty.Normal;
        StartGame();
    }

    private void ShowModeSelectScreen()
    {
        localVersusEnabled = false;
        var root = BeginScreen("ModeSelect", true);
        if (UseDesignScreenIfAvailable(root))
        {
            return;
        }

        BuildTopHeader(root, "选择模式", true, ShowHomeScreen);

        CreateModeCard(root, new Vector2(-430f, 110f), "练习", "自由练杆与走位练习", SoloBilliardsTheme.Green, () =>
        {
            StartPracticeMatch();
        });
        CreateModeCard(root, new Vector2(430f, 110f), "8球经典", "与 AI 进行完整一局对战", SoloBilliardsTheme.Blue, () =>
        {
            StartQuickMatch();
        });
        CreateModeCard(root, new Vector2(0f, -240f), "9球挑战", "顺序击球，快速终结", SoloBilliardsTheme.Orange, () =>
        {
            StartNineBallMatch();
        });
    }

    private void ShowDifficultyScreen()
    {
        localVersusEnabled = false;
        var root = BeginScreen("Difficulty", true);
        if (UseDesignScreenIfAvailable(root))
        {
            return;
        }

        BuildTopHeader(root, "AI难度", true, ShowModeSelectScreen);

        CreateDifficultyCard(root, new Vector2(-360f, 40f), "简单", "适合新手体验", SoloBilliardsTheme.Green, SoloBilliardsDifficulty.Easy);
        CreateDifficultyCard(root, new Vector2(0f, 40f), "普通", "有一定挑战性", SoloBilliardsTheme.Blue, SoloBilliardsDifficulty.Normal);
        CreateDifficultyCard(root, new Vector2(360f, 40f), "困难", "会防守和走位", SoloBilliardsTheme.Purple, SoloBilliardsDifficulty.Hard);

        var confirm = SoloBilliardsUi.CreateTextButton(root, "Confirm", "确认", new Color(0.9f, 0.72f, 0.26f, 1f), new Color(0.2f, 0.14f, 0.03f, 1f), 46, StartGame);
        SoloBilliardsUi.Anchor(confirm.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(420f, 110f), new Vector2(0f, 120f));
    }

    private void ShowChapterScreen()
    {
        localVersusEnabled = false;
        var root = BeginScreen("Chapters", false);
        if (UseDesignScreenIfAvailable(root))
        {
            return;
        }

        BuildTopHeader(root, "章节", true, ShowModeSelectScreen);

        var boardPanel = CreatePanel(root, new Vector2(0.5f, 0.48f), new Vector2(920f, 1180f), SoloBilliardsTheme.PanelGlass);
        var boardRaw = boardPanel.gameObject.AddComponent<RawImage>();
        boardRaw.texture = SoloBilliardsTheme.GetFeltTexture();
        boardRaw.color = Color.white;

        for (int index = 0; index < chapterNames.Length; index++)
        {
            float y = 360f - index * 220f;
            var node = CreatePanel(boardPanel, new Vector2(0.5f, 0.5f), new Vector2(760f, 160f), index == 0 ? new Color(0.23f, 0.35f, 0.13f, 0.92f) : new Color(0.09f, 0.09f, 0.1f, 0.84f));
            node.anchoredPosition = new Vector2(index % 2 == 0 ? -40f : 40f, y);
            SoloBilliardsUi.AddButton(node, () =>
            {
                pendingMode = SoloBilliardsMode.Challenge;
                StartGame();
            });

            var title = SoloBilliardsUi.CreateNode("Title", node);
            SoloBilliardsUi.Stretch(title, new Vector2(40f, 24f), new Vector2(-40f, -24f));
            SoloBilliardsUi.AddText(title, chapterNames[index], 34, TextAnchor.UpperLeft, SoloBilliardsTheme.Text, FontStyle.Bold);

            var desc = SoloBilliardsUi.CreateNode("Desc", node);
            SoloBilliardsUi.Anchor(desc, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(-80f, 40f), new Vector2(0f, 24f));
            SoloBilliardsUi.AddText(desc, index == 0 ? "9/9 星完成 · 推荐章节" : "章节未解锁", 26, TextAnchor.MiddleLeft, index == 0 ? SoloBilliardsTheme.Gold : SoloBilliardsTheme.TextMuted);
        }

        var startButton = SoloBilliardsUi.CreateTextButton(root, "Start", "开始游戏", new Color(0.9f, 0.72f, 0.26f, 1f), new Color(0.2f, 0.14f, 0.03f, 1f), 46, () =>
        {
            pendingMode = SoloBilliardsMode.Challenge;
            StartGame();
        });
        SoloBilliardsUi.Anchor(startButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(460f, 110f), new Vector2(0f, 110f));
    }

    private void ShowDailyChallengeScreen()
    {
        localVersusEnabled = false;
        var root = BeginScreen("Daily", false);
        if (UseDesignScreenIfAvailable(root))
        {
            return;
        }

        BuildTopHeader(root, "每日挑战", true, ShowHomeScreen);

        var panel = CreatePanel(root, new Vector2(0.5f, 0.52f), new Vector2(900f, 1000f), SoloBilliardsTheme.Panel);
        var title = SoloBilliardsUi.CreateNode("Title", panel);
        SoloBilliardsUi.Anchor(title, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(780f, 80f), new Vector2(0f, -60f));
        SoloBilliardsUi.AddText(title, "今日挑战目标", 42, TextAnchor.MiddleCenter, SoloBilliardsTheme.Gold, FontStyle.Bold);

        var textBlock = SoloBilliardsUi.CreateNode("TextBlock", panel);
        SoloBilliardsUi.Anchor(textBlock, new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.68f), new Vector2(0.5f, 0.5f), new Vector2(760f, 180f), Vector2.zero);
        SoloBilliardsUi.AddText(textBlock, "一杆清台（8球）\n在限定杆数内完成清台\n奖励：金币 x200 · 钻石 x10", 36, TextAnchor.MiddleCenter, SoloBilliardsTheme.Text);

        var tip = SoloBilliardsUi.CreateNode("Timer", panel);
        SoloBilliardsUi.Anchor(tip, new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.2f), new Vector2(0.5f, 0.5f), new Vector2(760f, 60f), Vector2.zero);
        SoloBilliardsUi.AddText(tip, "剩余时间 15:27:36", 28, TextAnchor.MiddleCenter, SoloBilliardsTheme.Gold);

        var startButton = SoloBilliardsUi.CreateTextButton(panel, "Start", "开始挑战", new Color(0.9f, 0.72f, 0.26f, 1f), new Color(0.2f, 0.14f, 0.03f, 1f), 46, () =>
        {
            pendingMode = SoloBilliardsMode.Challenge;
            StartGame();
        });
        SoloBilliardsUi.Anchor(startButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0.08f), new Vector2(0.5f, 0.08f), new Vector2(0.5f, 0.5f), new Vector2(460f, 110f), Vector2.zero);
    }

    private void ShowLocalVersusScreen()
    {
        localVersusEnabled = true;
        localSeriesPlayerOneWins = 0;
        localSeriesPlayerTwoWins = 0;
        localSeriesComplete = false;
        pendingMode = SoloBilliardsMode.LocalVersus;
        var root = BeginScreen("LocalVersus", false);
        if (UseDesignScreenIfAvailable(root))
        {
            return;
        }

        BuildTopHeader(root, "本地双人", true, ShowModeSelectScreen);

        var panel = CreatePanel(root, new Vector2(0.5f, 0.52f), new Vector2(920f, 1040f), SoloBilliardsTheme.Panel);
        CreatePlayerCard(panel, new Vector2(-220f, 240f), localPlayerOneName, SoloBilliardsTheme.Blue, true);
        CreatePlayerCard(panel, new Vector2(220f, 240f), localPlayerTwoName, new Color(0.65f, 0.28f, 0.18f, 1f), false);

        CreateToggleStrip(panel, new Vector2(0f, -10f), "球局", new[] { "8球", "9球" }, localVersusRules == SoloBilliardsMode.NineBall ? 1 : 0, index =>
        {
            localVersusRules = index == 1 ? SoloBilliardsMode.NineBall : SoloBilliardsMode.Classic8;
            ShowLocalVersusScreen();
        });
        CreateToggleStrip(panel, new Vector2(0f, -120f), "胜局", new[] { "1局", "3局", "5局" }, localBestOf == 1 ? 0 : localBestOf == 5 ? 2 : 1, index =>
        {
            localBestOf = index == 0 ? 1 : index == 2 ? 5 : 3;
            ShowLocalVersusScreen();
        });
        CreateToggleStrip(panel, new Vector2(0f, -230f), "开球权", new[] { "玩家1", "玩家2", "随机" }, localBreakPlayer, index =>
        {
            localBreakPlayer = index;
            ShowLocalVersusScreen();
        });

        var startButton = SoloBilliardsUi.CreateTextButton(panel, "Start", "开始游戏", new Color(0.9f, 0.72f, 0.26f, 1f), new Color(0.2f, 0.14f, 0.03f, 1f), 46, StartGame);
        SoloBilliardsUi.Anchor(startButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0.06f), new Vector2(0.5f, 0.06f), new Vector2(0.5f, 0.5f), new Vector2(500f, 110f), Vector2.zero);
    }

    private void ShowCueScreen()
    {
        var root = BeginScreen("Cues", false);
        if (UseDesignScreenIfAvailable(root))
        {
            return;
        }

        BuildTopHeader(root, "球杆", true, ShowHomeScreen);

        var list = CreateVerticalList(root, new Vector2(0.5f, 0.46f), new Vector2(930f, 1280f), 24f);
        for (int index = 0; index < cueNames.Length; index++)
        {
            var item = CreateListItem(list, 180f);
            var accent = index == 0 ? SoloBilliardsTheme.Gold : SoloBilliardsTheme.TextMuted;
            BuildListTitle(item, cueNames[index], index == 0 ? "使用中" : index == 1 ? "已拥有" : "解锁");
            BuildProgressBars(item, accent);
        }

        BuildCollectionNav(root, "球杆");
    }

    private void ShowSkinScreen()
    {
        var root = BeginScreen("Skins", false);
        if (UseDesignScreenIfAvailable(root))
        {
            return;
        }

        BuildTopHeader(root, "球桌皮肤", true, ShowCueScreen);

        var grid = CreatePanel(root, new Vector2(0.5f, 0.44f), new Vector2(930f, 1280f), SoloBilliardsTheme.Panel);
        for (int index = 0; index < skinNames.Length; index++)
        {
            int row = index / 2;
            int column = index % 2;
            var item = CreatePanel(grid, new Vector2(0.5f, 1f), new Vector2(400f, 260f), new Color(0.1f, 0.1f, 0.11f, 0.95f));
            item.anchoredPosition = new Vector2(column == 0 ? -210f : 210f, -160f - row * 300f);
            var felt = SoloBilliardsUi.CreateNode("Preview", item);
            SoloBilliardsUi.Anchor(felt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(340f, 140f), new Vector2(0f, -24f));
            SoloBilliardsUi.AddRawImage(felt, SoloBilliardsTheme.GetFeltTexture(), Color.Lerp(SoloBilliardsTheme.Green, Color.white, index * 0.08f));

            var label = SoloBilliardsUi.CreateNode("Label", item);
            SoloBilliardsUi.Anchor(label, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(340f, 70f), new Vector2(0f, 22f));
            SoloBilliardsUi.AddText(label, skinNames[index], 28, TextAnchor.MiddleCenter, SoloBilliardsTheme.Text, FontStyle.Bold);
        }

        BuildCollectionNav(root, "球桌皮肤");
    }

    private void ShowCharacterScreen()
    {
        var root = BeginScreen("Characters", false);
        if (UseDesignScreenIfAvailable(root))
        {
            return;
        }

        BuildTopHeader(root, "角色", true, ShowHomeScreen);

        var panel = CreatePanel(root, new Vector2(0.5f, 0.48f), new Vector2(940f, 1300f), SoloBilliardsTheme.Panel);
        var portrait = CreatePanel(panel, new Vector2(0.72f, 0.68f), new Vector2(360f, 520f), new Color(0.14f, 0.15f, 0.18f, 1f));
        portrait.anchoredPosition += new Vector2(0f, -40f);
        var portraitText = SoloBilliardsUi.CreateNode("PortraitText", portrait);
        SoloBilliardsUi.Stretch(portraitText, Vector2.zero, Vector2.zero);
        SoloBilliardsUi.AddText(portraitText, "凌云", 86, TextAnchor.MiddleCenter, SoloBilliardsTheme.Gold, FontStyle.Bold);

        var info = SoloBilliardsUi.CreateNode("Info", panel);
        SoloBilliardsUi.Anchor(info, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(430f, 420f), new Vector2(60f, -80f));
        SoloBilliardsUi.AddText(info, "凌云\n中式高手\n等级 12\n力量 7  稳定 8\n旋转 8  控制 7\n专属技能：精准控球", 32, TextAnchor.UpperLeft, SoloBilliardsTheme.Text);

        for (int index = 0; index < characterNames.Length; index++)
        {
            var thumb = CreatePanel(panel, new Vector2(0f, 0f), new Vector2(180f, 220f), index == 0 ? new Color(0.17f, 0.16f, 0.11f, 1f) : SoloBilliardsTheme.PanelSoft);
            thumb.anchoredPosition = new Vector2(-270f + index * 180f, -440f);
            SoloBilliardsUi.AddButton(thumb, ShowCharacterScreen);
            var label = SoloBilliardsUi.CreateNode("Label", thumb);
            SoloBilliardsUi.Stretch(label, new Vector2(10f, 10f), new Vector2(-10f, -10f));
            SoloBilliardsUi.AddText(label, characterNames[index], 28, TextAnchor.MiddleCenter, SoloBilliardsTheme.Text);
        }

        var upgradeButton = SoloBilliardsUi.CreateTextButton(panel, "Upgrade", "角色升级", new Color(0.88f, 0.68f, 0.24f, 1f), new Color(0.24f, 0.17f, 0.03f, 1f), 40, ShowLevelUpModal);
        SoloBilliardsUi.Anchor(upgradeButton.GetComponent<RectTransform>(), new Vector2(0.28f, 0f), new Vector2(0.28f, 0f), new Vector2(0.5f, 0f), new Vector2(300f, 90f), new Vector2(0f, 70f));
    }

    private void ShowAchievementScreen()
    {
        var root = BeginScreen("Achievements", false);
        if (UseDesignScreenIfAvailable(root))
        {
            return;
        }

        BuildTopHeader(root, "成就", true, ShowHomeScreen);

        var panel = CreateVerticalList(root, new Vector2(0.5f, 0.44f), new Vector2(930f, 1280f), 18f);
        for (int index = 0; index < 5; index++)
        {
            var item = CreateListItem(panel, 150f);
            BuildListTitle(item, index == 0 ? "初露锋芒" : $"成就 {index + 1}", index < 2 ? "已完成" : "进行中");
            var desc = SoloBilliardsUi.CreateNode("Desc", item);
            SoloBilliardsUi.Anchor(desc, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(-180f, 42f), new Vector2(24f, 18f));
            SoloBilliardsUi.AddText(desc, index == 0 ? "完成10场比赛" : "继续完成目标，解锁更多奖励。", 24, TextAnchor.MiddleLeft, SoloBilliardsTheme.TextMuted);
        }
    }

    private void ShowMissionScreen()
    {
        var root = BeginScreen("Missions", false);
        if (UseDesignScreenIfAvailable(root))
        {
            return;
        }

        BuildTopHeader(root, "任务", true, ShowHomeScreen);

        var panel = CreateVerticalList(root, new Vector2(0.5f, 0.44f), new Vector2(930f, 1280f), 18f);
        for (int index = 0; index < missionNames.Length; index++)
        {
            var item = CreateListItem(panel, 160f);
            BuildListTitle(item, missionNames[index], index == 1 ? "领取" : "前往");
            var desc = SoloBilliardsUi.CreateNode("Reward", item);
            SoloBilliardsUi.Anchor(desc, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(-180f, 42f), new Vector2(24f, 18f));
            SoloBilliardsUi.AddText(desc, "金币 x100   钻石 x5", 24, TextAnchor.MiddleLeft, SoloBilliardsTheme.Gold);
        }
    }

    private void ShowStatsScreen()
    {
        var root = BeginScreen("Stats", false);
        if (UseDesignScreenIfAvailable(root))
        {
            return;
        }

        BuildTopHeader(root, "统计", true, ShowHomeScreen);

        var panel = CreatePanel(root, new Vector2(0.5f, 0.44f), new Vector2(930f, 1280f), SoloBilliardsTheme.Panel);
        CreateStatCard(panel, new Vector2(-250f, 420f), "比赛场次", Mathf.Max(totalMatches, 0).ToString());
        CreateStatCard(panel, new Vector2(0f, 420f), "胜利场次", Mathf.Max(totalWins, 0).ToString());
        CreateStatCard(panel, new Vector2(250f, 420f), "胜率", totalMatches <= 0 ? "0%" : $"{Mathf.RoundToInt(totalWins * 100f / totalMatches)}%");

        var chart = CreatePanel(panel, new Vector2(0.5f, 0.44f), new Vector2(800f, 420f), new Color(0.07f, 0.09f, 0.11f, 0.94f));
        SoloBilliardsUi.AddText(SoloBilliardsUi.CreateNode("Title", chart), "综合能力", 32, TextAnchor.UpperCenter, SoloBilliardsTheme.Gold, FontStyle.Bold);

        for (int index = 0; index < 6; index++)
        {
            var bar = CreatePanel(chart, new Vector2(0f, 0f), new Vector2(90f, 180f), new Color(0.18f, 0.17f, 0.12f, 1f));
            bar.anchoredPosition = new Vector2(-270f + index * 108f, -100f);
            var fill = SoloBilliardsUi.CreateNode("Fill", bar);
            float statHeight = index switch
            {
                0 => Mathf.Clamp(totalWins * 8f, 54f, 170f),
                1 => Mathf.Clamp(totalPots * 2f, 46f, 170f),
                2 => Mathf.Clamp((totalMatches - totalFouls) * 8f, 48f, 170f),
                _ => 90f + index * 12f,
            };
            SoloBilliardsUi.Anchor(fill, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(46f, statHeight), new Vector2(0f, 18f));
            SoloBilliardsUi.AddImage(fill, SoloBilliardsTheme.Gold);
        }
    }

    private void StartGame()
    {
        var root = BeginScreen("Game", true);
        boardHost.SetActive(true);
        worldCamera.enabled = true;
        var matchMode = localVersusEnabled ? localVersusRules : pendingMode;
        bool useAi = !localVersusEnabled && matchMode != SoloBilliardsMode.Practice;
        board.ResetMatch(matchMode, selectedDifficulty, useAi);
        if (localVersusEnabled && localBreakPlayer == 2)
        {
            localBreakPlayer = UnityEngine.Random.Range(0, 2);
        }
        if (localVersusEnabled)
        {
            board.SetOpeningTurn(localBreakPlayer == 0);
        }
        board.SetAimAssist(aimAssist);
        board.SetAimAssistStrength(aimAssistStrength);
        viewZoom = 4.9f;
        board.SetViewZoom(viewZoom);
        playerBallRowKey = string.Empty;
        aiBallRowKey = string.Empty;
        highPowerVibrated = false;

        if (currentScreenUsesDesign)
        {
            BuildDesignGameHud(root);
            return;
        }

        BuildGameHud(root);
        RefreshGameHud();

        // The live table is the tutorial now; keep the first shot uninterrupted.
        tutorialSeen = true;
        SaveProgressPrefs();
    }

    private void RebuildGameHudOnly()
    {
        if (screenRoot == null || screenRoot.name != "Game")
        {
            return;
        }

        for (int index = screenRoot.childCount - 1; index >= 0; index--)
        {
            Destroy(screenRoot.GetChild(index).gameObject);
        }

        BuildGameHud(screenRoot);
        RefreshGameHud();
    }

    private void HandleViewGestures()
    {
        if (screenRoot == null || screenRoot.name != "Game" || board == null)
        {
            pinchDistance = 0f;
            return;
        }

        if (Input.touchCount >= 2)
        {
            var first = Input.GetTouch(0).position;
            var second = Input.GetTouch(1).position;
            float distance = Vector2.Distance(first, second);
            if (pinchDistance > 0f)
            {
                viewZoom = Mathf.Clamp(viewZoom - (distance - pinchDistance) * 0.0035f, 3.8f, 5.5f);
                board.SetViewZoom(viewZoom);
            }

            pinchDistance = distance;
        }
        else
        {
            pinchDistance = 0f;
        }

        if (Mathf.Abs(Input.mouseScrollDelta.y) > 0.01f)
        {
            viewZoom = Mathf.Clamp(viewZoom - Input.mouseScrollDelta.y * 0.18f, 3.8f, 5.5f);
            board.SetViewZoom(viewZoom);
        }
    }

    private void SetPowerFromScreenPoint(Vector2 screenPoint)
    {
        if (powerPanel == null)
        {
            return;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(powerPanel, screenPoint, null, out var localPoint))
        {
            return;
        }

        float normalized = Mathf.InverseLerp(powerPanel.rect.yMin, powerPanel.rect.yMax, localPoint.y);
        board.SetChargeValue(normalized);
    }

    private void SetSpinFromScreenPoint(Vector2 screenPoint)
    {
        if (spinTouchArea == null)
        {
            return;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(spinTouchArea, screenPoint, null, out var localPoint))
        {
            return;
        }

        float x = Mathf.Clamp(localPoint.x / (spinTouchArea.rect.width * 0.5f), -1f, 1f);
        float y = Mathf.Clamp(localPoint.y / (spinTouchArea.rect.height * 0.5f), -1f, 1f);
        board.SetSpinPoint(new Vector2(x, y));
    }

    private Sprite LoadGameSprite(string resourcePath)
    {
        if (gameSprites.TryGetValue(resourcePath, out var cached))
        {
            return cached;
        }

        var texture = Resources.Load<Texture2D>(resourcePath);
        if (texture == null)
        {
            Debug.LogWarning("Missing game art: " + resourcePath);
            return null;
        }

        var sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
        gameSprites[resourcePath] = sprite;
        return sprite;
    }

    private Button CreateGameTextureButton(Transform parent, string name, string resourcePath, Vector2 size, Vector2 anchor, UnityEngine.Events.UnityAction onClick)
    {
        var rect = SoloBilliardsUi.CreateNode(name, parent);
        SoloBilliardsUi.Anchor(rect, anchor, anchor, new Vector2(0.5f, 0.5f), size, Vector2.zero);
        var image = SoloBilliardsUi.AddImage(rect, Color.white, LoadGameSprite(resourcePath));
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        return SoloBilliardsUi.AddButton(rect, onClick);
    }

    private void BuildGameHud(RectTransform root)
    {
        hudSpinDot = null;
        hudSpinButtonImages = null;
        hudSpinButtonTexts = null;
        hudShotButton = null;
        hudShotImage = null;
        hudShotLabel = null;
        hudStateTint = null;
        hudPowerIndicator = null;
        hudAimAngle = null;
        hudPrecisionLabel = null;
        powerPanel = null;
        spinTouchArea = null;
        precisionAimHeld = false;
        precisionAimToggle = false;
        board.SetPrecisionAim(false);
        freeBallButton = null;
        freeBallResetButton = null;
        undoButton = null;
        playerBallRowKey = string.Empty;
        aiBallRowKey = string.Empty;

        var aimArea = SoloBilliardsUi.CreateNode("AimArea", root);
        SoloBilliardsUi.Anchor(aimArea, leftHandMode ? new Vector2(0.60f, 0.5f) : new Vector2(0.47f, 0.5f), leftHandMode ? new Vector2(0.60f, 0.5f) : new Vector2(0.47f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(1280f, 680f), Vector2.zero);
        var aimRelay = SoloBilliardsUi.AddGestureRelay(aimArea);
        aimRelay.pointerDown += data =>
        {
            if (board.FreeBallPlacement)
            {
                board.TryMoveCueBall(data.position);
            }
            else
            {
                precisionAimHeld = true;
                ApplyPrecisionAimState();
                board.SetAimFromScreenPoint(data.position);
            }
        };
        aimRelay.pointerDrag += data =>
        {
            if (board.FreeBallPlacement)
            {
                board.TryMoveCueBall(data.position);
            }
            else
            {
                board.SetAimFromScreenPoint(data.position);
            }
        };
        aimRelay.pointerUp += _ =>
        {
            if (precisionAimHeld)
            {
                precisionAimHeld = false;
                ApplyPrecisionAimState();
            }
        };

        var stateTint = SoloBilliardsUi.CreateNode("StateTint", root);
        SoloBilliardsUi.Stretch(stateTint, Vector2.zero, Vector2.zero);
        hudStateTint = SoloBilliardsUi.AddImage(stateTint, new Color(0.7f, 0.08f, 0.05f, 0f), SoloBilliardsTheme.GetRoundedSprite());
        hudStateTint.raycastTarget = false;

        var topBar = CreatePanel(root, new Vector2(0.5f, 1f), new Vector2(1760f, 128f), new Color(0.04f, 0.045f, 0.05f, 0.82f));
        topBar.anchoredPosition = new Vector2(0f, -72f);
        BuildGameScoreTop(topBar);

        var banner = CreatePanel(root, new Vector2(0.5f, 0.62f), new Vector2(520f, 68f), new Color(0.55f, 0.13f, 0.1f, 0.8f));
        hudBannerImage = banner.GetComponent<Image>();
        hudBannerImage.color = new Color(0.55f, 0.13f, 0.1f, 0f);
        hudBanner = SoloBilliardsUi.AddText(SoloBilliardsUi.CreateNode("BannerText", banner), string.Empty, 28, TextAnchor.MiddleCenter, SoloBilliardsTheme.Text, FontStyle.Bold);
        SoloBilliardsUi.Stretch(hudBanner.rectTransform, new Vector2(20f, 6f), new Vector2(-20f, -6f));

        powerPanel = SoloBilliardsUi.CreateNode("Power", root);
        SoloBilliardsUi.Anchor(powerPanel, leftHandMode ? new Vector2(0.075f, 0.50f) : new Vector2(0.925f, 0.50f), leftHandMode ? new Vector2(0.075f, 0.50f) : new Vector2(0.925f, 0.50f), new Vector2(0.5f, 0.5f), new Vector2(86f, 360f), Vector2.zero);
        var powerArt = SoloBilliardsUi.AddImage(powerPanel, Color.white, LoadGameSprite("ArtCuts/Landscape/power_meter"));
        powerArt.type = Image.Type.Simple;
        powerArt.preserveAspect = true;
        var powerRelay = SoloBilliardsUi.AddGestureRelay(powerPanel);
        powerRelay.pointerDown += data => SetPowerFromScreenPoint(data.position);
        powerRelay.pointerDrag += data => SetPowerFromScreenPoint(data.position);

        hudPowerIndicator = SoloBilliardsUi.CreateNode("PowerIndicator", powerPanel);
        SoloBilliardsUi.Anchor(hudPowerIndicator, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(58f, 7f), new Vector2(0f, 30f));
        hudPowerFill = SoloBilliardsUi.AddImage(hudPowerIndicator, SoloBilliardsTheme.Text, SoloBilliardsTheme.GetRoundedSprite());
        hudPowerFill.raycastTarget = false;

        var powerValue = SoloBilliardsUi.CreateNode("PowerValue", powerPanel);
        SoloBilliardsUi.Anchor(powerValue, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(120f, 40f), new Vector2(0f, 24f));
        hudPowerValue = SoloBilliardsUi.AddText(powerValue, "35", 24, TextAnchor.MiddleCenter, SoloBilliardsTheme.Gold);

        var spinPanel = CreatePanel(root, leftHandMode ? new Vector2(0.78f, 0.14f) : new Vector2(0.22f, 0.14f), new Vector2(430f, 170f), new Color(0f, 0f, 0f, 0.55f));
        BuildSpinPanel(spinPanel);

        var shotButton = CreateGameTextureButton(root, "Shot", "ArtCuts/Landscape/shot_button", new Vector2(188f, 200f), leftHandMode ? new Vector2(0.08f, 0.16f) : new Vector2(0.92f, 0.16f), () => { });
        hudShotButton = shotButton;
        hudShotImage = shotButton.GetComponent<Image>();
        hudShotLabel = null;
        var shotRelay = shotButton.gameObject.AddComponent<SoloBilliardsGestureRelay>();
        shotRelay.pointerDown += _ =>
        {
            shotHeld = true;
            highPowerVibrated = false;
            board.BeginCharge();
        };
        shotRelay.pointerUp += _ =>
        {
            shotHeld = false;
            highPowerVibrated = false;
            board.ReleaseShot();
        };

        CreateGameTextureButton(root, "Pause", "ArtCuts/Landscape/pause_button", new Vector2(76f, 78f), new Vector2(0.045f, 0.93f), ShowPauseModal);
        CreateGameTextureButton(root, "Rules", "ArtCuts/Landscape/rules_button", new Vector2(72f, 82f), new Vector2(0.955f, 0.93f), ShowRulesModal);

        var footer = CreatePanel(root, new Vector2(0.5f, 0.07f), new Vector2(420f, 86f), new Color(0f, 0f, 0f, 0.42f));
        var angleReadout = SoloBilliardsUi.CreateNode("AimReadout", footer);
        SoloBilliardsUi.Anchor(angleReadout, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(300f, 24f), new Vector2(0f, 14f));
        hudAimAngle = SoloBilliardsUi.AddText(angleReadout, "瞄准 0°", 18, TextAnchor.MiddleCenter, SoloBilliardsTheme.TextMuted);

        CreateRoundHudButton(footer, -150f, "-", () => board.NudgeAim(-2f));
        CreatePrecisionHudButton(footer, 0f);
        CreateRoundHudButton(footer, 150f, "+", () => board.NudgeAim(2f));

        freeBallButton = SoloBilliardsUi.CreateTextButton(root, "FreeBall", "确认放置", new Color(0.88f, 0.68f, 0.24f, 1f), new Color(0.24f, 0.17f, 0.03f, 1f), 34, () => board.ConfirmFreeBallPlacement()).gameObject;
        freeBallImage = freeBallButton.GetComponent<Image>();
        freeBallLabel = freeBallButton.GetComponentInChildren<Text>();
        SoloBilliardsUi.Anchor(freeBallButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.5f), new Vector2(280f, 78f), Vector2.zero);
        freeBallButton.SetActive(false);

        freeBallResetButton = SoloBilliardsUi.CreateTextButton(root, "FreeBallReset", "重置位置", new Color(0f, 0f, 0f, 0.58f), SoloBilliardsTheme.Text, 26, () => board.ResetFreeBallPlacement()).gameObject;
        SoloBilliardsUi.Anchor(freeBallResetButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.5f), new Vector2(170f, 66f), new Vector2(-240f, 0f));
        freeBallResetButton.SetActive(false);

        undoButton = SoloBilliardsUi.CreateTextButton(root, "Undo", "撤销上一杆", new Color(0f, 0f, 0f, 0.58f), SoloBilliardsTheme.Text, 24, UndoPracticeShot).gameObject;
        SoloBilliardsUi.Anchor(undoButton.GetComponent<RectTransform>(), new Vector2(0.5f, 0.18f), new Vector2(0.5f, 0.18f), new Vector2(0.5f, 0.5f), new Vector2(180f, 64f), new Vector2(0f, 0f));
        undoButton.SetActive(false);
    }

    private void BuildDesignGameHud(RectTransform root)
    {
        var frame = currentDesignFrame;
        if (frame == null)
        {
            BuildGameHud(root);
            return;
        }

        var aimArea = AddDesignGestureHotspot(frame, new Rect(0.05f, 0.15f, 0.75f, 0.68f));
        aimArea.pointerDown += data =>
        {
            if (board.FreeBallPlacement)
            {
                board.TryMoveCueBall(data.position);
            }
            else
            {
                board.SetAimFromScreenPoint(data.position);
            }
        };
        aimArea.pointerDrag += data =>
        {
            if (board.FreeBallPlacement)
            {
                board.TryMoveCueBall(data.position);
            }
            else
            {
                board.SetAimFromScreenPoint(data.position);
            }
        };

        var shot = AddDesignGestureHotspot(frame, new Rect(0.84f, 0.02f, 0.15f, 0.28f));
        shot.pointerDown += _ =>
        {
            shotHeld = true;
            board.BeginCharge();
        };
        shot.pointerUp += _ =>
        {
            shotHeld = false;
            board.ReleaseShot();
        };

        AddDesignHotspot(frame, new Rect(0.00f, 0.84f, 0.08f, 0.15f), ShowPauseModal);
        AddDesignHotspot(frame, new Rect(0.91f, 0.84f, 0.09f, 0.15f), ShowRulesModal);
        AddDesignHotspot(frame, new Rect(0.13f, 0.02f, 0.08f, 0.12f), () => board.SetSpinMode(-1));
        AddDesignHotspot(frame, new Rect(0.21f, 0.02f, 0.08f, 0.12f), () => board.SetSpinMode(0));
        AddDesignHotspot(frame, new Rect(0.29f, 0.02f, 0.08f, 0.12f), () => board.SetSpinMode(1));
        AddDesignHotspot(frame, new Rect(0.60f, 0.01f, 0.08f, 0.10f), ShowSettingsModal);
    }

    private void BuildGameScoreTop(RectTransform parent)
    {
        CreateHudAvatar(parent, true);
        CreateHudAvatar(parent, false);
        hudPlayerName = CreateHudName(parent, new Vector2(170f, 18f), localVersusEnabled ? localPlayerOneName : "玩家");
        hudRightName = CreateHudName(parent, new Vector2(-170f, 18f), localVersusEnabled ? localPlayerTwoName : "AI角色", false);

        hudMode = SoloBilliardsUi.AddText(SoloBilliardsUi.CreateNode("Mode", parent), GetModeLabel(), 34, TextAnchor.UpperCenter, SoloBilliardsTheme.Gold, FontStyle.Bold);
        SoloBilliardsUi.Anchor(hudMode.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(420f, 40f), new Vector2(0f, -24f));

        var turnPill = CreatePanel(parent, new Vector2(0.5f, 0.52f), new Vector2(180f, 36f), new Color(0.9f, 0.74f, 0.34f, 0.16f));
        hudTurnPill = SoloBilliardsUi.AddText(SoloBilliardsUi.CreateNode("Turn", turnPill), "当前回合", 22, TextAnchor.MiddleCenter, SoloBilliardsTheme.Gold, FontStyle.Bold);
        SoloBilliardsUi.Stretch(hudTurnPill.rectTransform, Vector2.zero, Vector2.zero);
        hudCenterTitle = hudTurnPill;

        hudScore = SoloBilliardsUi.AddText(SoloBilliardsUi.CreateNode("Score", parent), "0 : 0", 48, TextAnchor.MiddleCenter, SoloBilliardsTheme.Text, FontStyle.Bold);
        SoloBilliardsUi.Anchor(hudScore.rectTransform, new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.5f), new Vector2(200f, 60f), Vector2.zero);

        hudTarget = SoloBilliardsUi.AddText(SoloBilliardsUi.CreateNode("Target", parent), "目标", 22, TextAnchor.MiddleCenter, SoloBilliardsTheme.TextMuted);
        SoloBilliardsUi.Anchor(hudTarget.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(360f, 32f), new Vector2(0f, 10f));

        hudPlayerBallRow = SoloBilliardsUi.CreateNode("PlayerBalls", parent);
        SoloBilliardsUi.Anchor(hudPlayerBallRow, new Vector2(0f, 0.38f), new Vector2(0f, 0.38f), new Vector2(0f, 0.5f), new Vector2(560f, 40f), new Vector2(310f, 0f));

        hudAiBallRow = SoloBilliardsUi.CreateNode("AiBalls", parent);
        SoloBilliardsUi.Anchor(hudAiBallRow, new Vector2(1f, 0.38f), new Vector2(1f, 0.38f), new Vector2(1f, 0.5f), new Vector2(560f, 40f), new Vector2(-310f, 0f));
    }

    private void CreateHudAvatar(RectTransform parent, bool left)
    {
        var avatar = SoloBilliardsUi.CreateNode(left ? "PlayerAvatar" : "OpponentAvatar", parent);
        SoloBilliardsUi.Anchor(avatar, left ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f), left ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f), left ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f), new Vector2(104f, 104f), new Vector2(left ? 48f : -48f, 2f));
        var ring = SoloBilliardsUi.AddImage(avatar, left ? SoloBilliardsTheme.GreenBright : new Color(0.23f, 0.51f, 1f, 1f), SoloBilliardsTheme.GetCircleSprite());
        ring.type = Image.Type.Simple;

        var inner = SoloBilliardsUi.CreateNode("Inner", avatar);
        SoloBilliardsUi.Stretch(inner, new Vector2(10f, 10f), new Vector2(-10f, -10f));
        var innerImage = SoloBilliardsUi.AddImage(inner, new Color(0.18f, 0.2f, 0.23f, 1f), SoloBilliardsTheme.GetCircleSprite());
        innerImage.type = Image.Type.Simple;

        var face = SoloBilliardsUi.CreateNode("Face", inner);
        SoloBilliardsUi.Stretch(face, new Vector2(18f, 18f), new Vector2(-18f, -18f));
        SoloBilliardsUi.AddText(face, left ? "我" : localVersusEnabled ? "P2" : "AI", 30, TextAnchor.MiddleCenter, SoloBilliardsTheme.TextMuted, FontStyle.Bold);

        var level = CreatePanel(parent, left ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f), new Vector2(48f, 42f), left ? SoloBilliardsTheme.Green : SoloBilliardsTheme.Blue);
        level.pivot = left ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
        level.anchoredPosition = new Vector2(left ? 118f : -118f, -42f);
        SoloBilliardsUi.AddText(SoloBilliardsUi.CreateNode("Level", level), this.level.ToString(), 20, TextAnchor.MiddleCenter, SoloBilliardsTheme.Text, FontStyle.Bold);
        SoloBilliardsUi.Stretch(level.GetChild(0).GetComponent<RectTransform>(), Vector2.zero, Vector2.zero);
    }

    private void BuildPowerMeterTicks(RectTransform parent)
    {
        for (int index = 0; index <= 10; index++)
        {
            var tick = SoloBilliardsUi.CreateNode("Tick", parent);
            tick.anchorMin = new Vector2(0.5f, index / 10f);
            tick.anchorMax = new Vector2(0.5f, index / 10f);
            tick.pivot = new Vector2(0.5f, 0.5f);
            tick.sizeDelta = new Vector2(index % 5 == 0 ? 48f : 30f, 3f);
            tick.anchoredPosition = new Vector2(0f, 0f);
            SoloBilliardsUi.AddImage(tick, new Color(1f, 1f, 1f, index % 5 == 0 ? 0.48f : 0.24f), SoloBilliardsTheme.GetRoundedSprite()).raycastTarget = false;
        }
    }

    private void RefreshGameHud()
    {
        if (board == null || hudPowerFill == null || screenRoot == null || screenRoot.name != "Game")
        {
            return;
        }

        board.SetAimAssist(aimAssist);
        board.SetAimAssistStrength(aimAssistStrength);
        if (hudPowerIndicator != null)
        {
            hudPowerIndicator.anchoredPosition = new Vector2(0f, Mathf.Lerp(30f, 382f, Mathf.Clamp01(board.ChargeValue)));
        }
        if (hudPowerValue != null)
        {
            hudPowerValue.text = Mathf.RoundToInt(board.ChargeValue * 100f).ToString();
        }

        if (hudPowerFill != null)
        {
            float power = Mathf.Clamp01(board.ChargeValue);
            hudPowerFill.color = power < 0.55f
                ? Color.Lerp(SoloBilliardsTheme.GreenBright, SoloBilliardsTheme.Gold, power / 0.55f)
                : Color.Lerp(SoloBilliardsTheme.Gold, new Color(0.88f, 0.22f, 0.12f, 1f), (power - 0.55f) / 0.45f);
        }

        if (hudAimAngle != null)
        {
            int angle = Mathf.RoundToInt(Mathf.Repeat(board.AimAngle + 180f, 360f) - 180f);
            hudAimAngle.text = board.PrecisionAim ? $"精瞄 · {angle}°" : $"瞄准 {angle}°";
        }

        if (hudPrecisionLabel != null)
        {
            hudPrecisionLabel.text = board.PrecisionAim ? "退出精瞄" : "精瞄";
        }

        if (shotHeld && vibration && !highPowerVibrated && board.ChargeValue >= 0.82f)
        {
            highPowerVibrated = true;
            Handheld.Vibrate();
        }

        if (hudMode != null)
        {
            hudMode.text = GetModeLabel();
        }

        bool humanTurn = board.PlayerTurn || localVersusEnabled || board.CurrentMode == SoloBilliardsMode.Practice;
        if (hudCenterTitle != null)
        {
            hudCenterTitle.text = board.PlayerTurn ? "玩家回合" : localVersusEnabled ? "玩家 2 回合" : "AI回合";
        }

        if (hudTarget != null)
        {
            hudTarget.text = board.FreeBallPlacement ? board.FreeBallHint : board.CurrentTargetLabel;
        }

        var playerRemaining = board.PlayerRemaining;
        var aiRemaining = board.AiRemaining;
        if (hudScore != null)
        {
            hudScore.text = board.CurrentMode == SoloBilliardsMode.NineBall
                ? $"{9 - playerRemaining.Count} / 9"
                : board.CurrentMode == SoloBilliardsMode.Practice
                    ? "练习"
                    : $"{7 - CountScoringBalls(playerRemaining)} : {7 - CountScoringBalls(aiRemaining)}";
        }

        bool canShoot = humanTurn && !board.BallsMoving && !board.FreeBallPlacement;
        if (hudShotButton != null)
        {
            hudShotButton.interactable = canShoot;
        }

        if (hudShotImage != null)
        {
            hudShotImage.color = canShoot
                ? new Color(0.9f, 0.72f, 0.26f, 1f)
                : new Color(0.35f, 0.35f, 0.36f, 0.82f);
        }

        if (hudShotLabel != null)
        {
            hudShotLabel.text = board.BallsMoving ? "等待" : board.FreeBallPlacement ? "摆球" : humanTurn ? "按住\n释放击球" : "AI中";
            hudShotLabel.color = canShoot ? new Color(0.24f, 0.17f, 0.03f, 1f) : SoloBilliardsTheme.TextMuted;
        }

        bool showFreeBallButton = board.FreeBallPlacement && humanTurn;
        if (freeBallButton != null)
        {
            freeBallButton.SetActive(showFreeBallButton);
        }
        if (freeBallResetButton != null)
        {
            freeBallResetButton.SetActive(showFreeBallButton);
        }

        if (undoButton != null)
        {
            bool canUndo = board.CurrentMode == SoloBilliardsMode.Practice && !board.FreeBallPlacement && board.CanUndo;
            undoButton.SetActive(canUndo);
            var undoSelectable = undoButton.GetComponent<Button>();
            if (undoSelectable != null)
            {
                undoSelectable.interactable = canUndo;
            }
        }

        if (showFreeBallButton && freeBallImage != null)
        {
            freeBallImage.color = board.FreeBallPlacementLegal
                ? new Color(0.88f, 0.68f, 0.24f, 1f)
                : new Color(0.68f, 0.2f, 0.14f, 1f);
        }

        if (showFreeBallButton && freeBallLabel != null)
        {
            freeBallLabel.text = board.FreeBallPlacementLegal ? "确认放置" : "位置冲突";
        }

        RefreshSpinHud();

        string playerKey = BuildBallRowKey(playerRemaining);
        if (playerKey != playerBallRowKey)
        {
            BuildBallIconRow(hudPlayerBallRow, playerRemaining, false);
            playerBallRowKey = playerKey;
        }

        string aiKey = BuildBallRowKey(aiRemaining);
        if (aiKey != aiBallRowKey)
        {
            BuildBallIconRow(hudAiBallRow, aiRemaining, true);
            aiBallRowKey = aiKey;
        }
    }

    private void OnBoardTurnEnded(SoloBilliardsTurnSummary summary)
    {
        if (summary == null)
        {
            return;
        }

        if (hudBanner == null)
        {
            return;
        }

        totalPots += summary.pottedOwnCount + summary.pottedOpponentCount + summary.pottedNeutralCount;
        if (summary.foul)
        {
            totalFouls++;
        }

        if (hudBannerImage != null)
        {
            hudBannerImage.color = summary.freeBallForPlayer
                ? new Color(0.82f, 0.52f, 0.08f, 0.88f)
                : summary.foul
                ? new Color(0.62f, 0.13f, 0.1f, 0.86f)
                : new Color(0.05f, 0.36f, 0.18f, 0.82f);
        }

        if (hudStateTint != null)
        {
            hudStateTint.color = summary.freeBallForPlayer
                ? new Color(0.75f, 0.48f, 0.08f, 0.1f)
                : summary.foul
                ? new Color(0.7f, 0.08f, 0.05f, 0.14f)
                : new Color(0.1f, 0.5f, 0.18f, 0.06f);
        }

        hudBanner.text = summary.message;
        bannerTimer = 2.8f;

        if (summary.playerWon || summary.aiWon)
        {
            StartCoroutine(ShowResultAfterDelay(summary.playerWon));
        }
    }

    private IEnumerator ShowResultAfterDelay(bool playerWon)
    {
        yield return new WaitForSeconds(0.8f);
        ShowResultModal(playerWon);
    }

    private void ShowPauseModal()
    {
        board.SetPaused(true);
        if (useDesignCuts && screenRoot != null && screenRoot.name == "Game")
        {
            var frame = AddDesignFrame(modalRoot, "ArtCuts/Modal/pause_panel", true);
            if (frame != null)
            {
                AddDesignHotspot(frame, new Rect(0.05f, 0.69f, 0.90f, 0.14f), () =>
                {
                    board.SetPaused(false);
                    ClearModals();
                });
                AddDesignHotspot(frame, new Rect(0.05f, 0.53f, 0.90f, 0.14f), () =>
                {
                    ShowRestartConfirmModal();
                });
                AddDesignHotspot(frame, new Rect(0.05f, 0.37f, 0.90f, 0.14f), ShowSettingsModal);
                AddDesignHotspot(frame, new Rect(0.05f, 0.21f, 0.90f, 0.14f), ShowRulesModal);
                AddDesignHotspot(frame, new Rect(0.05f, 0.05f, 0.90f, 0.14f), ShowExitConfirmModal);
                return;
            }
        }

        var modal = CreateModal("暂停", new Vector2(600f, 720f));
        CreateModalButton(modal, 170f, "继续", () =>
        {
            board.SetPaused(false);
            ClearModals();
        }, new Color(0.88f, 0.68f, 0.24f, 1f));
        CreateModalButton(modal, 50f, "重新开始", ShowRestartConfirmModal, SoloBilliardsTheme.PanelSoft);
        CreateModalButton(modal, -70f, "设置", ShowSettingsModal, SoloBilliardsTheme.PanelSoft);
        CreateModalButton(modal, -190f, "规则", ShowRulesModal, SoloBilliardsTheme.PanelSoft);
        CreateModalButton(modal, -310f, "退出比赛", ShowExitConfirmModal, new Color(0.63f, 0.2f, 0.15f, 1f));
    }

    private void ShowRestartConfirmModal()
    {
        var modal = CreateModal("重新开始", new Vector2(640f, 430f));
        var message = SoloBilliardsUi.CreateNode("Message", modal);
        SoloBilliardsUi.Stretch(message, new Vector2(40f, 140f), new Vector2(-40f, -110f));
        SoloBilliardsUi.AddText(message, "当前对局进度将被清除。\n确定重新开始吗？", 30, TextAnchor.MiddleCenter, SoloBilliardsTheme.Text);

        var cancel = SoloBilliardsUi.CreateTextButton(modal, "Cancel", "取消", SoloBilliardsTheme.PanelSoft, SoloBilliardsTheme.Text, 32, () =>
        {
            ClearModals();
            board.SetPaused(true);
            ShowPauseModal();
        });
        SoloBilliardsUi.Anchor(cancel.GetComponent<RectTransform>(), new Vector2(0.28f, 0f), new Vector2(0.28f, 0f), new Vector2(0.5f, 0f), new Vector2(200f, 78f), new Vector2(0f, 28f));

        var confirm = SoloBilliardsUi.CreateTextButton(modal, "Confirm", "重新开始", SoloBilliardsTheme.Gold, new Color(0.24f, 0.17f, 0.03f, 1f), 32, () =>
        {
            ClearModals();
            board.SetPaused(false);
            StartGame();
        });
        SoloBilliardsUi.Anchor(confirm.GetComponent<RectTransform>(), new Vector2(0.72f, 0f), new Vector2(0.72f, 0f), new Vector2(0.5f, 0f), new Vector2(200f, 78f), new Vector2(0f, 28f));
    }

    private void ShowSettingsModal()
    {
        bool inGame = screenRoot != null && screenRoot.name == "Game" && board != null;
        if (inGame)
        {
            board.SetPaused(true);
        }

        var modal = CreateModal("设置", new Vector2(620f, 620f));
        CreateToggleSettingRow(modal, 130f, "音效", soundEnabled, value => soundEnabled = value);
        CreateToggleSettingRow(modal, 30f, "音乐", musicEnabled, value => musicEnabled = value);
        CreateToggleSettingRow(modal, -70f, "震动", vibration, value => vibration = value);
        CreateToggleSettingRow(modal, -170f, "瞄准辅助", aimAssist, value => aimAssist = value);

        var close = SoloBilliardsUi.CreateTextButton(modal, "Close", "关闭", new Color(0.88f, 0.68f, 0.24f, 1f), new Color(0.24f, 0.17f, 0.03f, 1f), 34, () =>
        {
            ClearModals();
            if (board != null)
            {
                board.SetAimAssist(aimAssist);
                board.SetAimAssistStrength(aimAssistStrength);
                SaveProgressPrefs();
                if (inGame)
                {
                    RebuildGameHudOnly();
                }

                board.SetPaused(false);
            }
        });
        SoloBilliardsUi.Anchor(close.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(240f, 84f), new Vector2(0f, 32f));
    }

    private void ShowRulesModal()
    {
        bool inGame = screenRoot != null && screenRoot.name == "Game" && board != null;
        if (inGame)
        {
            board.SetPaused(true);
        }

        var modal = CreateModal("规则", new Vector2(860f, 780f));
        var body = SoloBilliardsUi.CreateNode("Body", modal);
        SoloBilliardsUi.Stretch(body, new Vector2(40f, 120f), new Vector2(-40f, -120f));
        SoloBilliardsUi.AddText(body, GetRuleText(), 28, TextAnchor.UpperLeft, SoloBilliardsTheme.Text);

        var close = SoloBilliardsUi.CreateTextButton(modal, "Close", "知道了", new Color(0.88f, 0.68f, 0.24f, 1f), new Color(0.24f, 0.17f, 0.03f, 1f), 34, () =>
        {
            ClearModals();
            if (board != null)
            {
                board.SetPaused(false);
            }
        });
        SoloBilliardsUi.Anchor(close.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(240f, 84f), new Vector2(0f, 36f));
    }

    private string GetRuleText()
    {
        var rulesMode = board != null && screenRoot != null && screenRoot.name == "Game"
            ? board.CurrentMode
            : localVersusEnabled ? localVersusRules : pendingMode;

        return rulesMode switch
        {
            SoloBilliardsMode.NineBall => "1. 必须先碰桌面上编号最小的球。\n2. 合法击球后打进9号球即可获胜。\n3. 白球落袋、首碰错误或未碰库均为犯规。\n4. 犯规后对手获得自由球，可重新放置母球。",
            SoloBilliardsMode.Practice => "1. 自由摆放母球，练习瞄准、力度和杆法。\n2. 可反复击球，不记录失败，也不会触发对手回合。\n3. 白球落袋后重新摆球即可继续练习。",
            _ => "1. 先清完自己的目标球，再打黑8。\n2. 首碰非目标球、白球落袋、未碰库且未进球均为犯规。\n3. 犯规后对手获得自由球，可重新放置母球。\n4. 黑8合法进袋获胜，提前进袋判负。",
        };
    }

    private void ShowResultModal(bool playerWon)
    {
        board.SetPaused(true);
        totalMatches++;
        if (playerWon)
        {
            totalWins++;
        }

        if (localVersusEnabled)
        {
            if (playerWon)
            {
                localSeriesPlayerOneWins++;
            }
            else
            {
                localSeriesPlayerTwoWins++;
            }

            int winsRequired = (localBestOf + 1) / 2;
            localSeriesComplete = localSeriesPlayerOneWins >= winsRequired || localSeriesPlayerTwoWins >= winsRequired;
        }

        coins += playerWon ? 120 : -30;
        exp += playerWon ? 60 : -15;
        SaveProgressPrefs();

        if (useDesignCuts)
        {
            var root = BeginScreen(playerWon ? "ResultWin" : "ResultLose", false);
            if (UseDesignScreenIfAvailable(root) && currentDesignFrame != null)
            {
                AddDesignHotspot(currentDesignFrame, new Rect(0.08f, 0.05f, 0.38f, 0.10f), () =>
                {
                    if (localVersusEnabled && localSeriesComplete)
                    {
                        localSeriesPlayerOneWins = 0;
                        localSeriesPlayerTwoWins = 0;
                        localSeriesComplete = false;
                    }

                    StartGame();
                });
                AddDesignHotspot(currentDesignFrame, new Rect(0.54f, 0.05f, 0.38f, 0.10f), ShowHomeScreen);
                return;
            }
        }

        var modal = CreateModal(playerWon ? "胜利" : "失败", new Vector2(720f, 820f));
        var stats = SoloBilliardsUi.CreateNode("Stats", modal);
        SoloBilliardsUi.Anchor(stats, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.5f), new Vector2(620f, 260f), Vector2.zero);
        var opponentLabel = localVersusEnabled ? localPlayerTwoName : "AI大师";
        var seriesText = localVersusEnabled
            ? $"系列赛 {localSeriesPlayerOneWins} : {localSeriesPlayerTwoWins}\n{(localSeriesComplete ? "本轮系列赛已结束" : $"先赢 {(localBestOf + 1) / 2} 局")}" : string.Empty;
        var rewardText = playerWon ? "金币 +120\n经验 +60" : "金币 -30\n经验 -15";
        SoloBilliardsUi.AddText(stats, localVersusEnabled
            ? $"对手：{opponentLabel}\n{seriesText}\n{rewardText}"
            : $"对手：{opponentLabel}\n{rewardText}", 36, TextAnchor.MiddleCenter, SoloBilliardsTheme.Text);

        var again = SoloBilliardsUi.CreateTextButton(modal, "Again", "再来一局", new Color(0.18f, 0.32f, 0.58f, 1f), SoloBilliardsTheme.Text, 36, () =>
        {
            ClearModals();
            if (localVersusEnabled && localSeriesComplete)
            {
                localSeriesPlayerOneWins = 0;
                localSeriesPlayerTwoWins = 0;
                localSeriesComplete = false;
            }
            board.SetPaused(false);
            StartGame();
        });
        SoloBilliardsUi.Anchor(again.GetComponent<RectTransform>(), new Vector2(0.26f, 0f), new Vector2(0.26f, 0f), new Vector2(0.5f, 0f), new Vector2(220f, 88f), new Vector2(0f, 36f));

        var next = SoloBilliardsUi.CreateTextButton(modal, "Next", playerWon ? "下一关" : "返回", new Color(0.88f, 0.68f, 0.24f, 1f), new Color(0.24f, 0.17f, 0.03f, 1f), 36, () =>
        {
            ClearModals();
            board.SetPaused(false);
            ShowHomeScreen();
        });
        SoloBilliardsUi.Anchor(next.GetComponent<RectTransform>(), new Vector2(0.74f, 0f), new Vector2(0.74f, 0f), new Vector2(0.5f, 0f), new Vector2(220f, 88f), new Vector2(0f, 36f));
    }

    private void ShowRewardModal()
    {
        if (useDesignCuts)
        {
            var root = BeginScreen("Reward", false);
            if (UseDesignScreenIfAvailable(root) && currentDesignFrame != null)
            {
                AddDesignHotspot(currentDesignFrame, new Rect(0.24f, 0.05f, 0.52f, 0.10f), ShowHomeScreen);
                return;
            }
        }

        var modal = CreateModal("奖励", new Vector2(640f, 780f));
        var body = SoloBilliardsUi.CreateNode("Body", modal);
        SoloBilliardsUi.Stretch(body, new Vector2(40f, 160f), new Vector2(-40f, -140f));
        SoloBilliardsUi.AddText(body, "恭喜获得\n金币 +200\n钻石 +10", 40, TextAnchor.MiddleCenter, SoloBilliardsTheme.Text);
        CreateModalButton(modal, -250f, "领取", () =>
        {
            coins += 200;
            gems += 10;
            ClearModals();
        }, new Color(0.88f, 0.68f, 0.24f, 1f));
    }

    private void ShowLevelUpModal()
    {
        if (useDesignCuts)
        {
            var root = BeginScreen("LevelUp", false);
            if (UseDesignScreenIfAvailable(root) && currentDesignFrame != null)
            {
                AddDesignHotspot(currentDesignFrame, new Rect(0.24f, 0.05f, 0.52f, 0.10f), ShowCharacterScreen);
                return;
            }
        }

        var modal = CreateModal("升级", new Vector2(640f, 760f));
        var body = SoloBilliardsUi.CreateNode("Body", modal);
        SoloBilliardsUi.Stretch(body, new Vector2(40f, 160f), new Vector2(-40f, -140f));
        SoloBilliardsUi.AddText(body, "等级提升！\n15\n金币 +150\n钻石 +5", 42, TextAnchor.MiddleCenter, SoloBilliardsTheme.Gold);
        CreateModalButton(modal, -240f, "确认", ClearModals, new Color(0.88f, 0.68f, 0.24f, 1f));
    }

    private void ShowExitConfirmModal()
    {
        var modal = CreateModal("确认退出", new Vector2(620f, 420f));
        var message = SoloBilliardsUi.CreateNode("Message", modal);
        SoloBilliardsUi.Stretch(message, new Vector2(40f, 140f), new Vector2(-40f, -110f));
        SoloBilliardsUi.AddText(message, "确定要退出当前对局吗？\n进度将不会保存。", 30, TextAnchor.MiddleCenter, SoloBilliardsTheme.Text);

        var cancel = SoloBilliardsUi.CreateTextButton(modal, "Cancel", "取消", new Color(0.18f, 0.32f, 0.58f, 1f), SoloBilliardsTheme.Text, 32, () =>
        {
            ClearModals();
            board.SetPaused(false);
        });
        SoloBilliardsUi.Anchor(cancel.GetComponent<RectTransform>(), new Vector2(0.28f, 0f), new Vector2(0.28f, 0f), new Vector2(0.5f, 0f), new Vector2(200f, 78f), new Vector2(0f, 28f));

        var confirm = SoloBilliardsUi.CreateTextButton(modal, "Confirm", "确认退出", new Color(0.68f, 0.2f, 0.14f, 1f), SoloBilliardsTheme.Text, 32, () =>
        {
            ClearModals();
            board.SetPaused(false);
            ShowHomeScreen();
        });
        SoloBilliardsUi.Anchor(confirm.GetComponent<RectTransform>(), new Vector2(0.72f, 0f), new Vector2(0.72f, 0f), new Vector2(0.5f, 0f), new Vector2(200f, 78f), new Vector2(0f, 28f));
    }

    private void ShowTutorialModal()
    {
        var modal = CreateModal("新手教学", new Vector2(760f, 520f));
        var body = SoloBilliardsUi.CreateNode("Body", modal);
        SoloBilliardsUi.Stretch(body, new Vector2(40f, 150f), new Vector2(-40f, -120f));
        SoloBilliardsUi.AddText(body, "1. 拖动台面瞄准。\n2. 长按右下按钮蓄力，松开击球。\n3. 左下可切换杆法与旋转。\n4. 犯规后可重新放置母球。", 30, TextAnchor.UpperLeft, SoloBilliardsTheme.Text);

        var skip = SoloBilliardsUi.CreateTextButton(modal, "Skip", "跳过", SoloBilliardsTheme.PanelSoft, SoloBilliardsTheme.Text, 30, ClearModals);
        SoloBilliardsUi.Anchor(skip.GetComponent<RectTransform>(), new Vector2(0.28f, 0f), new Vector2(0.28f, 0f), new Vector2(0.5f, 0f), new Vector2(180f, 70f), new Vector2(0f, 28f));

        var done = SoloBilliardsUi.CreateTextButton(modal, "Done", "完成", new Color(0.88f, 0.68f, 0.24f, 1f), new Color(0.24f, 0.17f, 0.03f, 1f), 30, ClearModals);
        SoloBilliardsUi.Anchor(done.GetComponent<RectTransform>(), new Vector2(0.72f, 0f), new Vector2(0.72f, 0f), new Vector2(0.5f, 0f), new Vector2(180f, 70f), new Vector2(0f, 28f));
    }

    private void ShowRestoreSaveModal()
    {
        var modal = CreateModal("恢复存档", new Vector2(620f, 560f));
        var body = SoloBilliardsUi.CreateNode("Body", modal);
        SoloBilliardsUi.Stretch(body, new Vector2(40f, 170f), new Vector2(-40f, -120f));
        SoloBilliardsUi.AddText(body, "检测到本地存档与云端不一致。\n请选择要恢复的存档。", 30, TextAnchor.UpperCenter, SoloBilliardsTheme.Text);

        CreateSaveEntry(modal, 40f, "本地存档", "2024/05/20 14:30");
        CreateSaveEntry(modal, -70f, "云端存档", "2024/05/20 16:45");

        var cancel = SoloBilliardsUi.CreateTextButton(modal, "Cancel", "取消", new Color(0.18f, 0.32f, 0.58f, 1f), SoloBilliardsTheme.Text, 30, ClearModals);
        SoloBilliardsUi.Anchor(cancel.GetComponent<RectTransform>(), new Vector2(0.32f, 0f), new Vector2(0.32f, 0f), new Vector2(0.5f, 0f), new Vector2(180f, 70f), new Vector2(0f, 28f));

        var restore = SoloBilliardsUi.CreateTextButton(modal, "Restore", "恢复", new Color(0.88f, 0.68f, 0.24f, 1f), new Color(0.24f, 0.17f, 0.03f, 1f), 30, ClearModals);
        SoloBilliardsUi.Anchor(restore.GetComponent<RectTransform>(), new Vector2(0.68f, 0f), new Vector2(0.68f, 0f), new Vector2(0.5f, 0f), new Vector2(180f, 70f), new Vector2(0f, 28f));
    }

    private void ShowSignInModal()
    {
        var modal = CreateModal("每日签到", new Vector2(860f, 960f));
        for (int index = 0; index < 15; index++)
        {
            int row = index / 5;
            int column = index % 5;
            var cell = CreatePanel(modal, new Vector2(0f, 1f), new Vector2(130f, 150f), index < signDays ? new Color(0.2f, 0.33f, 0.16f, 1f) : SoloBilliardsTheme.PanelSoft);
            cell.anchoredPosition = new Vector2(120f + column * 145f, -170f - row * 170f);
            var label = SoloBilliardsUi.CreateNode("Label", cell);
            SoloBilliardsUi.Stretch(label, new Vector2(8f, 8f), new Vector2(-8f, -8f));
            SoloBilliardsUi.AddText(label, $"第{index + 1}天\n奖励", 24, TextAnchor.MiddleCenter, SoloBilliardsTheme.Text);
        }

        var claim = SoloBilliardsUi.CreateTextButton(modal, "Claim", "领取", new Color(0.88f, 0.68f, 0.24f, 1f), new Color(0.24f, 0.17f, 0.03f, 1f), 34, () =>
        {
            signDays = Mathf.Min(15, signDays + 1);
            ClearModals();
        });
        SoloBilliardsUi.Anchor(claim.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(260f, 84f), new Vector2(0f, 36f));
    }

    private void BuildTopHeader(Transform parent, string title, bool back, UnityEngine.Events.UnityAction backAction)
    {
        var header = CreatePanel(parent, new Vector2(0.5f, 1f), new Vector2(1680f, 104f), new Color(0.015f, 0.025f, 0.03f, 0.86f));
        header.anchoredPosition = new Vector2(0f, -58f);

        if (back)
        {
            var backButton = SoloBilliardsUi.CreateTextButton(header, "Back", "返回", new Color(0f, 0f, 0f, 0.24f), SoloBilliardsTheme.Text, 24, backAction);
            SoloBilliardsUi.Anchor(backButton.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(132f, 62f), new Vector2(22f, 0f));
        }

        var titleRect = SoloBilliardsUi.CreateNode("Title", header);
        SoloBilliardsUi.Anchor(titleRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(460f, 60f), new Vector2(184f, 0f));
        SoloBilliardsUi.AddText(titleRect, title, 38, TextAnchor.MiddleLeft, SoloBilliardsTheme.Text, FontStyle.Bold);

        CreateCurrencyChip(header, new Vector2(560f, 0f), $" {coins}");
        CreateCurrencyChip(header, new Vector2(730f, 0f), $" {gems}", true);
    }

    private void BuildShortcutRail(Transform parent)
    {
        CreateShortcutButton(parent, new Vector2(84f, 1040f), "每日挑战", ShowDailyChallengeScreen);
        CreateShortcutButton(parent, new Vector2(84f, 900f), "成就", ShowAchievementScreen);
        CreateShortcutButton(parent, new Vector2(84f, 760f), "签到", ShowSignInModal);
        CreateShortcutButton(parent, new Vector2(876f, 1040f), "球桌皮肤", ShowSkinScreen);
        CreateShortcutButton(parent, new Vector2(876f, 900f), "任务", ShowMissionScreen);
        CreateShortcutButton(parent, new Vector2(876f, 760f), "统计", ShowStatsScreen);
    }

    private void BuildHomeBottomNav(Transform parent)
    {
        var nav = CreatePanel(parent, new Vector2(0.5f, 0f), new Vector2(1040f, 120f), new Color(0f, 0f, 0f, 0.48f));
        nav.anchoredPosition = new Vector2(0f, 60f);
        CreateNavButton(nav, -360f, "首页", ShowHomeScreen);
        CreateNavButton(nav, -120f, "球杆", ShowCueScreen);
        CreateNavButton(nav, 120f, "角色", ShowCharacterScreen);
        CreateNavButton(nav, 360f, "统计", ShowStatsScreen);
    }

    private void BuildCollectionNav(Transform parent, string current)
    {
        var nav = CreatePanel(parent, new Vector2(0.5f, 0f), new Vector2(1040f, 120f), new Color(0f, 0f, 0f, 0.48f));
        nav.anchoredPosition = new Vector2(0f, 60f);
        CreateNavButton(nav, -340f, "球杆", ShowCueScreen, current == "球杆");
        CreateNavButton(nav, -110f, "球桌皮肤", ShowSkinScreen, current == "球桌皮肤");
        CreateNavButton(nav, 110f, "角色", ShowCharacterScreen, current == "角色");
        CreateNavButton(nav, 340f, "任务", ShowMissionScreen, current == "任务");
    }

    private void CreateModeCard(Transform parent, Vector2 position, string title, string desc, Color color, UnityEngine.Events.UnityAction onClick)
    {
        var card = CreatePanel(parent, new Vector2(0.5f, 0.5f), new Vector2(860f, 200f), color);
        card.anchoredPosition = position;
        SoloBilliardsUi.AddButton(card, onClick);

        var titleRect = SoloBilliardsUi.CreateNode("Title", card);
        SoloBilliardsUi.Anchor(titleRect, new Vector2(0f, 0.65f), new Vector2(0f, 0.65f), new Vector2(0f, 0.5f), new Vector2(420f, 60f), new Vector2(40f, 0f));
        SoloBilliardsUi.AddText(titleRect, title, 54, TextAnchor.MiddleLeft, SoloBilliardsTheme.Text, FontStyle.Bold);

        var descRect = SoloBilliardsUi.CreateNode("Desc", card);
        SoloBilliardsUi.Anchor(descRect, new Vector2(0f, 0.28f), new Vector2(0f, 0.28f), new Vector2(0f, 0.5f), new Vector2(520f, 40f), new Vector2(40f, 0f));
        SoloBilliardsUi.AddText(descRect, desc, 24, TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, 0.86f));

        CreateDecorativeBall(card, new Vector2(300f, 0f), 110f, SoloBilliardsTheme.Gold, title.Contains("9") ? "9" : title.Contains("8") ? "8" : string.Empty);
        CreateDecorativeBall(card, new Vector2(220f, -18f), 54f, Color.white, string.Empty);
    }

    private void CreateModeHalfCard(Transform parent, Vector2 position, string title, string desc, Color color, UnityEngine.Events.UnityAction onClick)
    {
        var card = CreatePanel(parent, new Vector2(0.5f, 0.5f), new Vector2(410f, 180f), color);
        card.anchoredPosition = position;
        SoloBilliardsUi.AddButton(card, onClick);

        var titleRect = SoloBilliardsUi.CreateNode("Title", card);
        SoloBilliardsUi.Anchor(titleRect, new Vector2(0f, 0.62f), new Vector2(0f, 0.62f), new Vector2(0f, 0.5f), new Vector2(240f, 50f), new Vector2(24f, 0f));
        SoloBilliardsUi.AddText(titleRect, title, 40, TextAnchor.MiddleLeft, SoloBilliardsTheme.Text, FontStyle.Bold);

        var descRect = SoloBilliardsUi.CreateNode("Desc", card);
        SoloBilliardsUi.Anchor(descRect, new Vector2(0f, 0.25f), new Vector2(0f, 0.25f), new Vector2(0f, 0.5f), new Vector2(240f, 40f), new Vector2(24f, 0f));
        SoloBilliardsUi.AddText(descRect, desc, 22, TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, 0.82f));

        CreateDecorativeBall(card, new Vector2(130f, 0f), 82f, Color.white, string.Empty);
    }

    private void CreateDifficultyCard(Transform parent, Vector2 pos, string title, string desc, Color color, SoloBilliardsDifficulty difficulty)
    {
        var card = CreatePanel(parent, new Vector2(0.5f, 0.5f), new Vector2(250f, 520f), color);
        card.anchoredPosition = pos;
        SoloBilliardsUi.AddButton(card, () => selectedDifficulty = difficulty);

        var titleRect = SoloBilliardsUi.CreateNode("Title", card);
        SoloBilliardsUi.Anchor(titleRect, new Vector2(0.5f, 0.82f), new Vector2(0.5f, 0.82f), new Vector2(0.5f, 0.5f), new Vector2(220f, 60f), Vector2.zero);
        SoloBilliardsUi.AddText(titleRect, title, 48, TextAnchor.MiddleCenter, SoloBilliardsTheme.Text, FontStyle.Bold);

        var badge = SoloBilliardsUi.CreateNode("Badge", card);
        SoloBilliardsUi.Anchor(badge, new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.52f), new Vector2(0.5f, 0.5f), new Vector2(140f, 140f), Vector2.zero);
        SoloBilliardsUi.AddImage(badge, new Color(1f, 1f, 1f, 0.16f), SoloBilliardsTheme.GetCircleSprite());
        SoloBilliardsUi.AddText(SoloBilliardsUi.CreateNode("BadgeText", badge), difficulty == SoloBilliardsDifficulty.Easy ? "1" : difficulty == SoloBilliardsDifficulty.Normal ? "2" : "3", 78, TextAnchor.MiddleCenter, SoloBilliardsTheme.Gold, FontStyle.Bold);
        SoloBilliardsUi.Stretch(badge.GetChild(0).GetComponent<RectTransform>(), Vector2.zero, Vector2.zero);

        var descRect = SoloBilliardsUi.CreateNode("Desc", card);
        SoloBilliardsUi.Anchor(descRect, new Vector2(0.5f, 0.16f), new Vector2(0.5f, 0.16f), new Vector2(0.5f, 0.5f), new Vector2(210f, 80f), Vector2.zero);
        SoloBilliardsUi.AddText(descRect, desc, 24, TextAnchor.MiddleCenter, SoloBilliardsTheme.Text);
    }

    private RectTransform CreatePanel(Transform parent, Vector2 anchor, Vector2 size, Color color)
    {
        var rect = SoloBilliardsUi.CreateNode("Panel", parent);
        SoloBilliardsUi.Anchor(rect, anchor, anchor, new Vector2(0.5f, 0.5f), size, Vector2.zero);
        SoloBilliardsUi.AddImage(rect, color);
        return rect;
    }

    private RectTransform CreateVerticalList(Transform parent, Vector2 anchor, Vector2 size, float spacing)
    {
        var panel = CreatePanel(parent, anchor, size, SoloBilliardsTheme.Panel);
        var viewport = SoloBilliardsUi.CreateNode("Viewport", panel);
        SoloBilliardsUi.Stretch(viewport, new Vector2(14f, 14f), new Vector2(-14f, -14f));
        viewport.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        var viewportImage = viewport.gameObject.AddComponent<Image>();
        viewportImage.color = new Color(1f, 1f, 1f, 0.001f);

        var content = SoloBilliardsUi.CreateNode("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = new Vector2(-20f, 0f);
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = spacing;
        layout.padding = new RectOffset(14, 14, 14, 14);
        layout.childControlHeight = false;
        layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var scrollRect = panel.gameObject.AddComponent<ScrollRect>();
        scrollRect.viewport = viewport;
        scrollRect.content = content;
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        return content;
    }

    private RectTransform CreateListItem(Transform parent, float height)
    {
        var item = SoloBilliardsUi.CreateNode("Item", parent);
        var layoutElement = item.gameObject.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = height;
        SoloBilliardsUi.AddImage(item, new Color(0.1f, 0.11f, 0.12f, 0.96f));
        return item;
    }

    private void BuildListTitle(RectTransform item, string title, string badge)
    {
        var titleRect = SoloBilliardsUi.CreateNode("Title", item);
        SoloBilliardsUi.Anchor(titleRect, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(400f, 40f), new Vector2(24f, -24f));
        SoloBilliardsUi.AddText(titleRect, title, 32, TextAnchor.MiddleLeft, SoloBilliardsTheme.Text, FontStyle.Bold);

        var badgeRect = CreatePanel(item, new Vector2(1f, 1f), new Vector2(150f, 52f), badge == "使用中" || badge == "领取" ? SoloBilliardsTheme.Gold : SoloBilliardsTheme.PanelSoft);
        badgeRect.pivot = new Vector2(1f, 1f);
        badgeRect.anchoredPosition = new Vector2(-24f, -24f);
        var color = badge == "使用中" || badge == "领取" ? new Color(0.2f, 0.15f, 0.03f, 1f) : SoloBilliardsTheme.Text;
        SoloBilliardsUi.AddText(SoloBilliardsUi.CreateNode("Label", badgeRect), badge, 22, TextAnchor.MiddleCenter, color, FontStyle.Bold);
        SoloBilliardsUi.Stretch(badgeRect.GetChild(0).GetComponent<RectTransform>(), Vector2.zero, Vector2.zero);
    }

    private void BuildProgressBars(RectTransform item, Color accent)
    {
        string[] labels = { "力量", "瞄准", "旋转", "控制" };
        for (int index = 0; index < labels.Length; index++)
        {
            var labelRect = SoloBilliardsUi.CreateNode("BarLabel", item);
            SoloBilliardsUi.Anchor(labelRect, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(80f, 28f), new Vector2(24f + index * 210f, 24f));
            SoloBilliardsUi.AddText(labelRect, labels[index], 20, TextAnchor.MiddleLeft, SoloBilliardsTheme.TextMuted);

            var bar = CreatePanel(item, new Vector2(0f, 0f), new Vector2(120f, 18f), new Color(0f, 0f, 0f, 0.35f));
            bar.pivot = new Vector2(0f, 0f);
            bar.anchoredPosition = new Vector2(80f + index * 210f, 28f);
            var fill = SoloBilliardsUi.CreateNode("Fill", bar);
            fill.anchorMin = new Vector2(0f, 0f);
            fill.anchorMax = new Vector2(0.65f + index * 0.06f, 1f);
            fill.offsetMin = new Vector2(2f, 2f);
            fill.offsetMax = new Vector2(-2f, -2f);
            SoloBilliardsUi.AddImage(fill, accent);
        }
    }

    private void BuildSpinPanel(RectTransform parent)
    {
        hudSpinButtonImages = new Image[3];
        hudSpinButtonTexts = null;

        var parentImage = parent.GetComponent<Image>();
        if (parentImage != null)
        {
            parentImage.color = new Color(1f, 1f, 1f, 0f);
        }

        var art = SoloBilliardsUi.CreateNode("SpinArt", parent);
        SoloBilliardsUi.Stretch(art, Vector2.zero, Vector2.zero);
        var artImage = SoloBilliardsUi.AddImage(art, Color.white, LoadGameSprite("ArtCuts/Landscape/spin_panel"));
        artImage.type = Image.Type.Simple;
        artImage.preserveAspect = true;
        artImage.raycastTarget = false;

        var ball = SoloBilliardsUi.CreateNode("Ball", parent);
        SoloBilliardsUi.Anchor(ball, new Vector2(0.18f, 0.5f), new Vector2(0.18f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(110f, 110f), Vector2.zero);
        var ballHitImage = SoloBilliardsUi.AddImage(ball, new Color(1f, 1f, 1f, 0.001f), SoloBilliardsTheme.GetCircleSprite());
        ballHitImage.raycastTarget = true;
        spinTouchArea = ball;
        var spinRelay = SoloBilliardsUi.AddGestureRelay(ball);
        spinRelay.pointerDown += data => SetSpinFromScreenPoint(data.position);
        spinRelay.pointerDrag += data => SetSpinFromScreenPoint(data.position);
        var dot = SoloBilliardsUi.CreateNode("Dot", ball);
        SoloBilliardsUi.Anchor(dot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(20f, 20f), Vector2.zero);
        SoloBilliardsUi.AddImage(dot, new Color(1f, 0.82f, 0.2f, 1f), SoloBilliardsTheme.GetCircleSprite()).raycastTarget = false;
        hudSpinDot = dot;

        CreateSpinHotspot(parent, new Rect(0.39f, 0.05f, 0.18f, 0.90f), -1, 0);
        CreateSpinHotspot(parent, new Rect(0.59f, 0.05f, 0.18f, 0.90f), 0, 1);
        CreateSpinHotspot(parent, new Rect(0.79f, 0.05f, 0.18f, 0.90f), 1, 2);
        RefreshSpinHud();
    }

    private void CreateSpinHotspot(RectTransform parent, Rect normalizedRect, int spinValue, int index)
    {
        var button = AddDesignHotspot(parent, normalizedRect, () => board.SetSpinMode(spinValue));
        var selection = SoloBilliardsUi.CreateNode("Selection", button.transform);
        SoloBilliardsUi.Stretch(selection, new Vector2(10f, 10f), new Vector2(-10f, -10f));
        hudSpinButtonImages[index] = SoloBilliardsUi.AddImage(selection, new Color(1f, 0.82f, 0.2f, 0f), SoloBilliardsTheme.GetCircleSprite());
        hudSpinButtonImages[index].type = Image.Type.Simple;
        hudSpinButtonImages[index].raycastTarget = false;
    }

    private void CreatePlayerCard(RectTransform parent, Vector2 pos, string title, Color color, bool firstPlayer)
    {
        var card = CreatePanel(parent, new Vector2(0.5f, 0.5f), new Vector2(260f, 280f), color);
        card.anchoredPosition = pos;
        var label = SoloBilliardsUi.CreateNode("Label", card);
        SoloBilliardsUi.Anchor(label, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(220f, 120f), new Vector2(0f, -22f));
        SoloBilliardsUi.AddText(label, "点击选择头像", 24, TextAnchor.MiddleCenter, SoloBilliardsTheme.TextMuted);

        var nameField = SoloBilliardsUi.CreateNode("NameInput", card);
        SoloBilliardsUi.Anchor(nameField, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(220f, 62f), new Vector2(0f, 28f));
        SoloBilliardsUi.AddImage(nameField, new Color(0f, 0f, 0f, 0.34f));
        var input = nameField.gameObject.AddComponent<InputField>();
        var inputText = SoloBilliardsUi.CreateNode("Text", nameField);
        SoloBilliardsUi.Stretch(inputText, new Vector2(12f, 4f), new Vector2(-12f, -4f));
        var text = SoloBilliardsUi.AddText(inputText, title, 24, TextAnchor.MiddleCenter, SoloBilliardsTheme.Text, FontStyle.Bold);
        text.raycastTarget = false;
        input.textComponent = text;
        input.text = title;
        input.characterLimit = 8;
        input.onEndEdit.AddListener(value =>
        {
            var normalized = string.IsNullOrWhiteSpace(value) ? (firstPlayer ? "玩家 1" : "玩家 2") : value.Trim();
            if (firstPlayer)
            {
                localPlayerOneName = normalized;
            }
            else
            {
                localPlayerTwoName = normalized;
            }

            SaveProgressPrefs();
        });
    }

    private void CreateToggleStrip(RectTransform parent, Vector2 pos, string title, string[] options, int selectedIndex, System.Action<int> onChanged = null)
    {
        var group = CreatePanel(parent, new Vector2(0.5f, 0.5f), new Vector2(760f, 84f), new Color(0.08f, 0.08f, 0.09f, 0.8f));
        group.anchoredPosition = pos;
        var titleRect = SoloBilliardsUi.CreateNode("Title", group);
        SoloBilliardsUi.Anchor(titleRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(120f, 32f), new Vector2(20f, 0f));
        SoloBilliardsUi.AddText(titleRect, title, 26, TextAnchor.MiddleLeft, SoloBilliardsTheme.TextMuted);

        for (int index = 0; index < options.Length; index++)
        {
            var option = CreatePanel(group, new Vector2(0f, 0.5f), new Vector2(150f, 54f), index == selectedIndex ? SoloBilliardsTheme.Gold : SoloBilliardsTheme.PanelSoft);
            option.pivot = new Vector2(0f, 0.5f);
            option.anchoredPosition = new Vector2(150f + index * 180f, 0f);
            var optionLabel = SoloBilliardsUi.AddText(SoloBilliardsUi.CreateNode("Label", option), options[index], 24, TextAnchor.MiddleCenter, index == selectedIndex ? new Color(0.2f, 0.15f, 0.03f, 1f) : SoloBilliardsTheme.Text, FontStyle.Bold);
            SoloBilliardsUi.Stretch(optionLabel.rectTransform, Vector2.zero, Vector2.zero);
            optionLabel.raycastTarget = false;
            if (onChanged != null)
            {
                SoloBilliardsUi.AddButton(option, () => onChanged(index));
            }
        }
    }

    private RectTransform CreateModal(string title, Vector2 size)
    {
        ClearModals();
        var dim = SoloBilliardsUi.CreateNode("Dim", modalRoot);
        SoloBilliardsUi.Stretch(dim, Vector2.zero, Vector2.zero);
        SoloBilliardsUi.AddImage(dim, new Color(0f, 0f, 0f, 0.74f), SoloBilliardsTheme.GetRoundedSprite());

        var modal = CreatePanel(modalRoot, new Vector2(0.5f, 0.5f), size, SoloBilliardsTheme.Panel);
        var titleRect = SoloBilliardsUi.CreateNode("Title", modal);
        SoloBilliardsUi.Anchor(titleRect, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(size.x - 80f, 60f), new Vector2(0f, -40f));
        SoloBilliardsUi.AddText(titleRect, title, 46, TextAnchor.MiddleCenter, SoloBilliardsTheme.Gold, FontStyle.Bold);
        return modal;
    }

    private void CreateModalButton(RectTransform modal, float anchoredY, string label, UnityEngine.Events.UnityAction onClick, Color color)
    {
        var button = SoloBilliardsUi.CreateTextButton(modal, label, label, color, label == "继续" || label == "确认" || label == "领取" ? new Color(0.24f, 0.17f, 0.03f, 1f) : SoloBilliardsTheme.Text, 34, onClick);
        SoloBilliardsUi.Anchor(button.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(420f, 86f), new Vector2(0f, anchoredY));
    }

    private void CreateSettingRow(RectTransform parent, float anchoredY, string label, string value)
    {
        var row = SoloBilliardsUi.CreateNode("Row", parent);
        SoloBilliardsUi.Anchor(row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(580f, 70f), new Vector2(0f, anchoredY));
        SoloBilliardsUi.AddText(row, label, 30, TextAnchor.MiddleLeft, SoloBilliardsTheme.Text);
        var valueRect = SoloBilliardsUi.CreateNode("Value", row);
        SoloBilliardsUi.Anchor(valueRect, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(120f, 40f), Vector2.zero);
        SoloBilliardsUi.AddText(valueRect, value, 28, TextAnchor.MiddleRight, SoloBilliardsTheme.Gold);
    }

    private void CreateToggleSettingRow(RectTransform parent, float anchoredY, string label, bool value, System.Action<bool> setter)
    {
        var row = SoloBilliardsUi.CreateNode("Row", parent);
        SoloBilliardsUi.Anchor(row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(580f, 70f), new Vector2(0f, anchoredY));
        SoloBilliardsUi.AddText(row, label, 30, TextAnchor.MiddleLeft, SoloBilliardsTheme.Text);
        var toggle = SoloBilliardsUi.CreateTextButton(row, "Toggle", value ? "开" : "关", value ? SoloBilliardsTheme.GreenBright : SoloBilliardsTheme.PanelSoft, value ? new Color(0.08f, 0.18f, 0.06f, 1f) : SoloBilliardsTheme.Text, 24, () =>
        {
            setter(!value);
            ShowSettingsModal();
        });
        SoloBilliardsUi.Anchor(toggle.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(120f, 52f), Vector2.zero);
    }

    private void CreateCycleSettingRow(RectTransform parent, float anchoredY, string label, string[] options, int selectedIndex, System.Action<int> setter)
    {
        var row = SoloBilliardsUi.CreateNode("Row", parent);
        SoloBilliardsUi.Anchor(row, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(620f, 70f), new Vector2(0f, anchoredY));
        SoloBilliardsUi.AddText(row, label, 30, TextAnchor.MiddleLeft, SoloBilliardsTheme.Text);

        int safeIndex = Mathf.Clamp(selectedIndex, 0, options.Length - 1);
        var valueButton = SoloBilliardsUi.CreateTextButton(row, "Cycle", options[safeIndex], SoloBilliardsTheme.PanelSoft, SoloBilliardsTheme.Text, 24, () =>
        {
            setter((safeIndex + 1) % options.Length);
            ShowSettingsModal();
        });
        SoloBilliardsUi.Anchor(valueButton.GetComponent<RectTransform>(), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(150f, 52f), Vector2.zero);
    }

    private void CreateSaveEntry(RectTransform parent, float anchoredY, string title, string time)
    {
        var row = CreatePanel(parent, new Vector2(0.5f, 0.5f), new Vector2(500f, 84f), new Color(0.07f, 0.08f, 0.09f, 0.9f));
        row.anchoredPosition = new Vector2(0f, anchoredY);
        var label = SoloBilliardsUi.CreateNode("Label", row);
        SoloBilliardsUi.Stretch(label, new Vector2(18f, 10f), new Vector2(-18f, -10f));
        SoloBilliardsUi.AddText(label, $"{title}\n{time}", 24, TextAnchor.MiddleLeft, SoloBilliardsTheme.Text);
    }

    private Text CreateHudName(RectTransform parent, Vector2 offset, string label, bool left = true)
    {
        var holder = SoloBilliardsUi.CreateNode("Name", parent);
        SoloBilliardsUi.Anchor(holder, left ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f), left ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f), left ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f), new Vector2(240f, 100f), offset);
        return SoloBilliardsUi.AddText(holder, label, 34, left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, SoloBilliardsTheme.Text, FontStyle.Bold);
    }

    private void BuildBallIconRow(RectTransform parent, IReadOnlyList<int> numbers, bool alignRight)
    {
        if (parent == null)
        {
            return;
        }

        for (int index = parent.childCount - 1; index >= 0; index--)
        {
            Destroy(parent.GetChild(index).gameObject);
        }

        float start = alignRight ? -20f : 20f;
        for (int index = 0; index < numbers.Count; index++)
        {
            var icon = SoloBilliardsUi.CreateNode("Ball", parent);
            SoloBilliardsUi.Anchor(icon, alignRight ? new Vector2(1f, 0.5f) : new Vector2(0f, 0.5f), alignRight ? new Vector2(1f, 0.5f) : new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(36f, 36f), new Vector2(start + (alignRight ? -index * 44f : index * 44f), 0f));
            var image = SoloBilliardsUi.AddImage(icon, Color.white, SoloBilliardsTheme.GetBallSprite(numbers[index]));
            image.type = Image.Type.Simple;
        }
    }

    private static int CountScoringBalls(IReadOnlyList<int> numbers)
    {
        int count = 0;
        for (int index = 0; index < numbers.Count; index++)
        {
            if (numbers[index] != 8)
            {
                count++;
            }
        }

        return count;
    }

    private static string BuildBallRowKey(IReadOnlyList<int> numbers)
    {
        if (numbers == null || numbers.Count == 0)
        {
            return "-";
        }

        var key = string.Empty;
        for (int index = 0; index < numbers.Count; index++)
        {
            if (index > 0)
            {
                key += ",";
            }

            key += numbers[index].ToString();
        }

        return key;
    }

    private void RefreshSpinHud()
    {
        if (board == null)
        {
            return;
        }

        if (hudSpinDot != null)
        {
            hudSpinDot.anchoredPosition = new Vector2(board.SpinPoint.x * 34f, board.SpinPoint.y * 34f);
        }

        if (hudSpinButtonImages == null)
        {
            return;
        }

        for (int index = 0; index < hudSpinButtonImages.Length; index++)
        {
            int spinValue = index - 1;
            bool active = board.SpinMode == spinValue;
            if (hudSpinButtonImages[index] != null)
            {
                hudSpinButtonImages[index].color = active ? SoloBilliardsTheme.Gold : SoloBilliardsTheme.PanelSoft;
            }

            if (hudSpinButtonTexts != null && hudSpinButtonTexts[index] != null)
            {
                hudSpinButtonTexts[index].color = active ? new Color(0.24f, 0.17f, 0.03f, 1f) : SoloBilliardsTheme.Text;
            }
        }
    }

    private void CreateSpinButton(RectTransform parent, Vector2 pos, string label, int spinValue, int index)
    {
        var button = SoloBilliardsUi.CreateTextButton(parent, label, label, SoloBilliardsTheme.PanelSoft, SoloBilliardsTheme.Text, 24, () => board.SetSpinMode(spinValue));
        SoloBilliardsUi.Anchor(button.GetComponent<RectTransform>(), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(150f, 44f), pos);
        if (hudSpinButtonImages != null && index >= 0 && index < hudSpinButtonImages.Length)
        {
            hudSpinButtonImages[index] = button.GetComponent<Image>();
            hudSpinButtonTexts[index] = button.GetComponentInChildren<Text>();
        }
    }

    private void CreateRoundHudButton(RectTransform parent, float x, string label, UnityEngine.Events.UnityAction action)
    {
        var button = SoloBilliardsUi.CreateTextButton(parent, label, label, SoloBilliardsTheme.PanelSoft, SoloBilliardsTheme.Text, 24, action);
        SoloBilliardsUi.Anchor(button.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(92f, 54f), new Vector2(x, 0f));
    }

    private void CreatePrecisionHudButton(RectTransform parent, float x)
    {
        var button = SoloBilliardsUi.CreateTextButton(parent, "Precision", "精瞄", SoloBilliardsTheme.PanelSoft, SoloBilliardsTheme.Text, 24, () =>
        {
            precisionAimToggle = !precisionAimToggle;
            ApplyPrecisionAimState();
        });
        SoloBilliardsUi.Anchor(button.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(112f, 54f), new Vector2(x, 0f));
        hudPrecisionLabel = button.GetComponentInChildren<Text>();

        var relay = button.gameObject.AddComponent<SoloBilliardsGestureRelay>();
        relay.pointerDown += _ =>
        {
            precisionAimHeld = true;
            ApplyPrecisionAimState();
        };
        relay.pointerUp += _ =>
        {
            precisionAimHeld = false;
            ApplyPrecisionAimState();
        };
    }

    private void ApplyPrecisionAimState()
    {
        if (board != null)
        {
            board.SetPrecisionAim(precisionAimHeld || precisionAimToggle);
        }
    }

    private void UndoPracticeShot()
    {
        if (board == null || !board.UndoLastShot())
        {
            return;
        }

        bannerTimer = 0f;
        if (hudBanner != null)
        {
            hudBanner.text = string.Empty;
        }

        if (hudBannerImage != null)
        {
            var color = hudBannerImage.color;
            color.a = 0f;
            hudBannerImage.color = color;
        }

        if (hudStateTint != null)
        {
            var color = hudStateTint.color;
            color.a = 0f;
            hudStateTint.color = color;
        }
    }

    private void CreateShortcutButton(Transform parent, Vector2 anchoredPosition, string label, UnityEngine.Events.UnityAction action)
    {
        var button = SoloBilliardsUi.CreateTextButton(parent, label, label, new Color(0f, 0f, 0f, 0.52f), SoloBilliardsTheme.Text, 26, action);
        SoloBilliardsUi.Anchor(button.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(120f, 120f), anchoredPosition);
    }

    private void CreateNavButton(RectTransform parent, float x, string label, UnityEngine.Events.UnityAction action, bool active = false)
    {
        var button = SoloBilliardsUi.CreateTextButton(parent, label, label, active ? SoloBilliardsTheme.Gold : new Color(0f, 0f, 0f, 0.01f), active ? new Color(0.24f, 0.17f, 0.03f, 1f) : SoloBilliardsTheme.TextMuted, 24, action);
        SoloBilliardsUi.Anchor(button.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(190f, 70f), new Vector2(x, 0f));
    }

    private RectTransform CreateCurrencyChip(RectTransform parent, Vector2 offset, string value, bool gem = false)
    {
        var chip = CreatePanel(parent, new Vector2(0.5f, 0.5f), new Vector2(150f, 54f), new Color(0f, 0f, 0f, 0.48f));
        chip.anchoredPosition = offset;
        var icon = SoloBilliardsUi.CreateNode("Icon", chip);
        SoloBilliardsUi.Anchor(icon, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, 40f), new Vector2(12f, 0f));
        SoloBilliardsUi.AddImage(icon, gem ? new Color(0.13f, 0.56f, 0.98f, 1f) : new Color(0.94f, 0.74f, 0.2f, 1f), SoloBilliardsTheme.GetCircleSprite());
        var text = SoloBilliardsUi.CreateNode("Value", chip);
        SoloBilliardsUi.Anchor(text, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(110f, 36f), new Vector2(16f, 0f));
        SoloBilliardsUi.AddText(text, value, 22, TextAnchor.MiddleCenter, SoloBilliardsTheme.Text);
        return chip;
    }

    private void CreateDecorativeBall(Transform parent, Vector2 pos, float size, Color color, string label)
    {
        var ball = SoloBilliardsUi.CreateNode("Ball", parent);
        SoloBilliardsUi.Anchor(ball, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(size, size), pos);
        SoloBilliardsUi.AddImage(ball, color, SoloBilliardsTheme.GetCircleSprite());
        if (!string.IsNullOrEmpty(label))
        {
            var text = SoloBilliardsUi.CreateNode("Label", ball);
            SoloBilliardsUi.Stretch(text, Vector2.zero, Vector2.zero);
            SoloBilliardsUi.AddText(text, label, Mathf.RoundToInt(size * 0.34f), TextAnchor.MiddleCenter, color == Color.white ? Color.black : SoloBilliardsTheme.Text, FontStyle.Bold);
        }
    }

    private void CreateStatCard(RectTransform parent, Vector2 pos, string label, string value)
    {
        var card = CreatePanel(parent, new Vector2(0.5f, 1f), new Vector2(220f, 160f), new Color(0.08f, 0.09f, 0.11f, 0.94f));
        card.anchoredPosition = pos;
        var text = SoloBilliardsUi.CreateNode("Text", card);
        SoloBilliardsUi.Stretch(text, new Vector2(10f, 10f), new Vector2(-10f, -10f));
        SoloBilliardsUi.AddText(text, $"{label}\n{value}", 30, TextAnchor.MiddleCenter, SoloBilliardsTheme.Text);
    }

    private string GetModeLabel()
    {
        if (localVersusEnabled)
        {
            return localVersusRules == SoloBilliardsMode.NineBall ? "9球 · 本地双人" : "8球 · 本地双人";
        }

        return pendingMode switch
        {
            SoloBilliardsMode.Practice => "练习模式",
            SoloBilliardsMode.NineBall => "9球挑战",
            SoloBilliardsMode.Challenge => "闯关模式",
            SoloBilliardsMode.LocalVersus => "本地双人",
            _ => "8球经典",
        };
    }
}

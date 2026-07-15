using System;
using System.Collections.Generic;
using UnityEngine;

public enum SoloBilliardsMode
{
    Practice,
    Classic8,
    NineBall,
    Challenge,
    LocalVersus,
}

public enum SoloBilliardsDifficulty
{
    Easy,
    Normal,
    Hard,
}

public sealed class SoloBilliardsTurnSummary
{
    public bool playerWon;
    public bool aiWon;
    public bool foul;
    public bool freeBallForPlayer;
    public bool freeBallForAi;
    public bool nextTurnIsPlayer;
    public int pottedOwnCount;
    public int pottedOpponentCount;
    public int pottedNeutralCount;
    public string message;
    public string foulReason;
}

public sealed class SoloBilliardsGameBoard : MonoBehaviour
{
    private sealed class BallState
    {
        public int number;
        public bool isCue;
        public bool potted;
        public Vector2 position;
        public Vector2 velocity;
        public GameObject root;
        public SpriteRenderer renderer;
        public SpriteRenderer highlight;
        public TextMesh label;
    }

    private sealed class BallSnapshot
    {
        public int number;
        public bool potted;
        public Vector2 position;
        public Vector2 velocity;
    }

    private sealed class ShotSnapshot
    {
        public readonly List<BallSnapshot> balls = new();
        public bool playerTurn;
        public bool groupsAssigned;
        public bool freeBallPlacement;
        public bool freeBallPlacementLegal;
        public int requiredFirstHitNumber;
        public int ownRemainingBeforeShot;
        public float chargeValue;
        public float aimAngle;
        public float verticalSpin;
        public int spinMode;
    }

    private const float TableWidth = 14f;
    private const float TableHeight = 7.4f;
    private const float RailPadding = 0.52f;
    private const float BallRadius = 0.23f;
    private const float PocketRadius = 0.46f;
    private const float StopThreshold = 0.025f;

    private readonly List<BallState> balls = new();
    private readonly List<int> pottedThisShotNumbers = new();
    private readonly List<ShotSnapshot> undoSnapshots = new();
    private readonly HashSet<int> playerTargets = new() { 1, 2, 3, 4, 5, 6, 7 };
    private readonly HashSet<int> aiTargets = new() { 9, 10, 11, 12, 13, 14, 15 };
    private readonly Vector2[] pockets =
    {
        new(-TableWidth * 0.5f, -TableHeight * 0.5f),
        new(0f, -TableHeight * 0.5f),
        new(TableWidth * 0.5f, -TableHeight * 0.5f),
        new(-TableWidth * 0.5f, TableHeight * 0.5f),
        new(0f, TableHeight * 0.5f),
        new(TableWidth * 0.5f, TableHeight * 0.5f),
    };

    private Camera boardCamera;
    private Transform boardRoot;
    private Transform ballRoot;
    private SpriteRenderer feltRenderer;
    private SpriteRenderer glowRenderer;
    private LineRenderer aimLine;
    private LineRenderer targetLine;
    private GameObject cueVisual;
    private BallState cueBall;
    private int firstHitNumber = -1;
    private bool anyRailAfterHit;
    private bool anyPotThisShot;
    private bool cueBallPocketedThisShot;
    private bool shotInProgress;
    private bool ballsMoving;
    private bool playerTurn = true;
    private bool aiEnabled = true;
    private bool groupsAssigned;
    private bool freeBallPlacement;
    private bool freeBallPlacementLegal = true;
    private bool aimAssistEnabled = true;
    private float aimAssistLengthScale = 1f;
    private bool precisionAim;
    private bool paused;
    private float aiDelay = -1f;
    private float chargeValue = 0.35f;
    private float chargeDirection = 1f;
    private float aimAngle = 12f;
    private float verticalSpin;
    private float viewZoom = 4.9f;
    private float baseViewZoom = 4.9f;
    private int spinMode;
    private int requiredFirstHitNumber = -1;
    private int ownRemainingBeforeShot;
    private SoloBilliardsMode currentMode = SoloBilliardsMode.Classic8;
    private SoloBilliardsDifficulty currentDifficulty = SoloBilliardsDifficulty.Normal;

    public event Action<SoloBilliardsTurnSummary> TurnEnded;

    public bool PlayerTurn => playerTurn;
    public bool BallsMoving => ballsMoving;
    public bool FreeBallPlacement => freeBallPlacement;
    public bool FreeBallPlacementLegal => freeBallPlacementLegal;
    public float ChargeValue => chargeValue;
    public int SpinMode => spinMode;
    public float VerticalSpin => verticalSpin;
    public Vector2 SpinPoint => new Vector2(spinMode, verticalSpin);
    public bool PrecisionAim => precisionAim;
    public float AimAngle => aimAngle;
    public SoloBilliardsMode CurrentMode => currentMode;
    public bool CanUndo => currentMode == SoloBilliardsMode.Practice && !ballsMoving && undoSnapshots.Count > 0;
    public int CurrentLegalTargetNumber => GetCurrentLegalTargetNumber();
    public string CurrentTargetLabel => GetCurrentTargetLabel();
    public string FreeBallHint => freeBallPlacementLegal ? "拖动白球，确认放置" : "位置重叠，不能放置";

    public IReadOnlyList<int> PlayerRemaining => GetRemainingBalls(true);
    public IReadOnlyList<int> AiRemaining => GetRemainingBalls(false);

    public void Initialize(Camera camera)
    {
        boardCamera = camera;
        BuildBoard();
        ResetMatch(SoloBilliardsMode.Classic8, SoloBilliardsDifficulty.Normal, true);
    }

    public void ResetMatch(SoloBilliardsMode mode, SoloBilliardsDifficulty difficulty, bool useAi)
    {
        currentMode = mode;
        currentDifficulty = difficulty;
        aiEnabled = useAi && mode != SoloBilliardsMode.LocalVersus;
        playerTurn = true;
        paused = false;
        freeBallPlacement = false;
        freeBallPlacementLegal = true;
        aiDelay = -1f;
        chargeValue = 0.35f;
        chargeDirection = 1f;
        spinMode = 0;
        verticalSpin = 0f;
        aimAngle = -8f;
        viewZoom = baseViewZoom;
        precisionAim = false;
        shotInProgress = false;
        ballsMoving = false;
        firstHitNumber = -1;
        anyRailAfterHit = false;
        anyPotThisShot = false;
        cueBallPocketedThisShot = false;
        groupsAssigned = false;
        ResetTargetGroups();
        requiredFirstHitNumber = -1;
        ownRemainingBeforeShot = 0;
        pottedThisShotNumbers.Clear();
        undoSnapshots.Clear();
        ClearBalls();
        CreateRack();
        UpdateVisuals();
    }

    public void SetOpeningTurn(bool playerOneStarts)
    {
        if (ballsMoving || freeBallPlacement)
        {
            return;
        }

        playerTurn = playerOneStarts;
        UpdateVisuals();
    }

    public void SetAimAssist(bool value)
    {
        aimAssistEnabled = value;
        UpdateVisuals();
    }

    public void SetAimAssistStrength(int strength)
    {
        aimAssistLengthScale = Mathf.Clamp(strength, 0, 2) switch
        {
            0 => 0.7f,
            2 => 1.25f,
            _ => 1f,
        };
        UpdateVisuals();
    }

    public void SetSpinMode(int value)
    {
        spinMode = Mathf.Clamp(value, -1, 1);
        UpdateVisuals();
    }

    public void SetSpinPoint(Vector2 normalizedPoint)
    {
        spinMode = Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp(normalizedPoint.x, -1f, 1f)), -1, 1);
        verticalSpin = Mathf.Clamp(normalizedPoint.y, -1f, 1f);
        UpdateVisuals();
    }

    public void SetChargeValue(float value)
    {
        if (paused || ballsMoving || freeBallPlacement)
        {
            return;
        }

        chargeValue = Mathf.Clamp(value, 0.08f, 1f);
        chargeDirection = chargeValue >= 0.98f ? -1f : 1f;
        UpdateVisuals();
    }

    public void SetPrecisionAim(bool value)
    {
        precisionAim = value;
        UpdateViewZoom();
    }

    public void SetViewZoom(float value)
    {
        viewZoom = Mathf.Clamp(value, 3.8f, 5.5f);
        UpdateViewZoom();
    }

    public void SetPaused(bool value)
    {
        paused = value;
        if (aimLine != null)
        {
            aimLine.enabled = !value;
            targetLine.enabled = !value;
        }
    }

    public void SetAimFromScreenPoint(Vector2 screenPoint)
    {
        if (paused || ballsMoving || cueBall == null || cueBall.potted)
        {
            return;
        }

        if (!ScreenToBoard(screenPoint, out var boardPoint))
        {
            return;
        }

        var direction = boardPoint - cueBall.position;
        if (direction.sqrMagnitude < 0.0001f)
        {
            return;
        }

        aimAngle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        UpdateVisuals();
    }

    public void NudgeAim(float degrees)
    {
        aimAngle += degrees;
        UpdateVisuals();
    }

    public void BeginCharge()
    {
        if (paused || ballsMoving || freeBallPlacement || cueBall == null || cueBall.potted || (aiEnabled && !playerTurn))
        {
            return;
        }

        chargeDirection = 1f;
    }

    public void TickCharge(float deltaTime, bool charging)
    {
        if (!charging || paused || ballsMoving || freeBallPlacement || (aiEnabled && !playerTurn))
        {
            return;
        }

        chargeValue += chargeDirection * deltaTime * 0.9f;
        if (chargeValue > 1f)
        {
            chargeValue = 1f;
            chargeDirection = -1f;
        }
        else if (chargeValue < 0.15f)
        {
            chargeValue = 0.15f;
            chargeDirection = 1f;
        }
    }

    public bool ReleaseShot(bool allowAiTurn = false)
    {
        if (paused || ballsMoving || freeBallPlacement || cueBall == null || cueBall.potted || (aiEnabled && !playerTurn && !allowAiTurn))
        {
            return false;
        }

        if (currentMode == SoloBilliardsMode.Practice)
        {
            undoSnapshots.Add(CaptureSnapshot());
        }

        Vector2 direction = AngleToDirection(aimAngle);
        float power = Mathf.Lerp(8f, 18f, chargeValue);
        cueBall.velocity += direction * power;
        Vector2 perpendicular = new Vector2(-direction.y, direction.x);
        cueBall.velocity += perpendicular * (spinMode * 0.35f);
        cueBall.velocity += direction * (verticalSpin * Mathf.Lerp(0.12f, 0.72f, chargeValue));
        shotInProgress = true;
        firstHitNumber = -1;
        requiredFirstHitNumber = GetCurrentLegalTargetNumber();
        ownRemainingBeforeShot = RemainingCount(playerTurn ? playerTargets : aiTargets);
        anyRailAfterHit = false;
        anyPotThisShot = false;
        cueBallPocketedThisShot = false;
        pottedThisShotNumbers.Clear();
        ballsMoving = true;
        UpdateVisuals();
        return true;
    }

    public bool UndoLastShot()
    {
        if (!CanUndo)
        {
            return false;
        }

        var snapshot = undoSnapshots[undoSnapshots.Count - 1];
        undoSnapshots.RemoveAt(undoSnapshots.Count - 1);

        foreach (var state in snapshot.balls)
        {
            var ball = FindBall(state.number);
            if (ball == null)
            {
                continue;
            }

            ball.potted = state.potted;
            ball.position = state.position;
            ball.velocity = state.velocity;
            ball.root.SetActive(!state.potted);
        }

        playerTurn = snapshot.playerTurn;
        groupsAssigned = snapshot.groupsAssigned;
        freeBallPlacement = snapshot.freeBallPlacement;
        freeBallPlacementLegal = snapshot.freeBallPlacementLegal;
        requiredFirstHitNumber = snapshot.requiredFirstHitNumber;
        ownRemainingBeforeShot = snapshot.ownRemainingBeforeShot;
        chargeValue = snapshot.chargeValue;
        aimAngle = snapshot.aimAngle;
        verticalSpin = snapshot.verticalSpin;
        spinMode = snapshot.spinMode;
        shotInProgress = false;
        ballsMoving = false;
        aiDelay = -1f;
        pottedThisShotNumbers.Clear();
        UpdateVisuals();
        return true;
    }

    public void TryMoveCueBall(Vector2 screenPoint)
    {
        if (!freeBallPlacement || cueBall == null)
        {
            return;
        }

        if (!ScreenToBoard(screenPoint, out var boardPoint))
        {
            return;
        }

        var clamped = ClampInsideTable(boardPoint);
        cueBall.position = clamped;
        cueBall.velocity = Vector2.zero;
        cueBall.potted = false;
        freeBallPlacementLegal = IsCueBallPlacementLegal(clamped);
        UpdateVisuals();
    }

    public void ConfirmFreeBallPlacement()
    {
        if (!freeBallPlacement || !freeBallPlacementLegal)
        {
            return;
        }

        freeBallPlacement = false;
        UpdateVisuals();
    }

    public void ResetFreeBallPlacement()
    {
        if (!freeBallPlacement || cueBall == null)
        {
            return;
        }

        cueBall.position = FindNearestLegalCuePlacement(new Vector2(playerTurn ? -4.2f : 4.2f, 0f));
        cueBall.velocity = Vector2.zero;
        cueBall.potted = false;
        cueBall.root.SetActive(true);
        freeBallPlacementLegal = true;
        UpdateVisuals();
    }

    public void Tick(float deltaTime)
    {
        if (paused)
        {
            return;
        }

        if (aiEnabled && !playerTurn && freeBallPlacement)
        {
            aiDelay -= deltaTime;
            if (aiDelay <= 0f)
            {
                PerformAiFreeBallPlacement();
                aiDelay = 0.55f;
            }
        }

        if (aiEnabled && !playerTurn && !ballsMoving && !freeBallPlacement)
        {
            aiDelay -= deltaTime;
            if (aiDelay <= 0f)
            {
                PerformAiShot();
                aiDelay = -1f;
            }
        }

        UpdateVisuals();
        UpdateViewZoom();
    }

    private void FixedUpdate()
    {
        if (paused)
        {
            return;
        }

        SimulateBalls(Time.fixedDeltaTime);
    }

    private void BuildBoard()
    {
        boardRoot = new GameObject("BoardRoot").transform;
        boardRoot.SetParent(transform, false);

        var felt = CreateSpriteObject("Felt", boardRoot, SoloBilliardsTheme.GetCircleSprite(), Vector3.zero, new Vector3(TableWidth, TableHeight, 1f), 0);
        feltRenderer = felt.GetComponent<SpriteRenderer>();
        feltRenderer.sprite = Sprite.Create(SoloBilliardsTheme.GetFeltTexture(), new Rect(0f, 0f, SoloBilliardsTheme.GetFeltTexture().width, SoloBilliardsTheme.GetFeltTexture().height), new Vector2(0.5f, 0.5f), 64f);
        feltRenderer.drawMode = SpriteDrawMode.Sliced;
        feltRenderer.size = new Vector2(TableWidth, TableHeight);

        var frameTop = CreateWoodRail("RailTop", new Vector3(0f, TableHeight * 0.5f + RailPadding * 0.5f, 0f), new Vector2(TableWidth + RailPadding * 2f, RailPadding));
        var frameBottom = CreateWoodRail("RailBottom", new Vector3(0f, -TableHeight * 0.5f - RailPadding * 0.5f, 0f), new Vector2(TableWidth + RailPadding * 2f, RailPadding));
        var frameLeft = CreateWoodRail("RailLeft", new Vector3(-TableWidth * 0.5f - RailPadding * 0.5f, 0f, 0f), new Vector2(RailPadding, TableHeight));
        var frameRight = CreateWoodRail("RailRight", new Vector3(TableWidth * 0.5f + RailPadding * 0.5f, 0f, 0f), new Vector2(RailPadding, TableHeight));
        frameTop.SetParent(boardRoot, false);
        frameBottom.SetParent(boardRoot, false);
        frameLeft.SetParent(boardRoot, false);
        frameRight.SetParent(boardRoot, false);

        CreateCushion("CushionTop", new Vector3(0f, TableHeight * 0.5f - 0.18f, -0.02f), new Vector2(TableWidth - 1.25f, 0.28f));
        CreateCushion("CushionBottom", new Vector3(0f, -TableHeight * 0.5f + 0.18f, -0.02f), new Vector2(TableWidth - 1.25f, 0.28f));
        CreateCushion("CushionLeft", new Vector3(-TableWidth * 0.5f + 0.18f, 0f, -0.02f), new Vector2(0.28f, TableHeight - 1.2f));
        CreateCushion("CushionRight", new Vector3(TableWidth * 0.5f - 0.18f, 0f, -0.02f), new Vector2(0.28f, TableHeight - 1.2f));
        CreateRailDiamonds();

        for (int index = 0; index < pockets.Length; index++)
        {
            var pocket = CreateSpriteObject("Pocket" + index, boardRoot, SoloBilliardsTheme.GetCircleSprite(), new Vector3(pockets[index].x, pockets[index].y, 0f), Vector3.one * 1.05f, 9);
            var pocketRenderer = pocket.GetComponent<SpriteRenderer>();
            pocketRenderer.color = new Color(0f, 0f, 0f, 0.96f);
        }

        glowRenderer = CreateSpriteObject("Glow", boardRoot, SoloBilliardsTheme.GetRoundedSprite(), Vector3.zero, new Vector3(TableWidth + 1f, TableHeight + 1f, 1f), -4).GetComponent<SpriteRenderer>();
        glowRenderer.color = new Color(0.15f, 0.7f, 0.28f, 0.08f);

        ballRoot = new GameObject("Balls").transform;
        ballRoot.SetParent(boardRoot, false);

        var lineMaterial = new Material(Shader.Find("Sprites/Default"));
        aimLine = CreateLine("AimLine", lineMaterial, new Color(1f, 1f, 1f, 0.74f), 0.08f);
        targetLine = CreateLine("TargetLine", lineMaterial, new Color(1f, 1f, 1f, 0.42f), 0.06f);

        cueVisual = CreateSpriteObject("Cue", boardRoot, SoloBilliardsTheme.GetRoundedSprite(), Vector3.zero, Vector3.one, 10);
        var cueRenderer = cueVisual.GetComponent<SpriteRenderer>();
        cueRenderer.color = new Color(0.72f, 0.5f, 0.2f, 1f);
        cueRenderer.drawMode = SpriteDrawMode.Sliced;
        cueRenderer.size = new Vector2(4f, 0.12f);
        baseViewZoom = boardCamera != null ? boardCamera.orthographicSize : baseViewZoom;
        viewZoom = baseViewZoom;
    }

    private void CreateCushion(string name, Vector3 localPosition, Vector2 size)
    {
        var cushion = CreateSpriteObject(name, boardRoot, SoloBilliardsTheme.GetRoundedSprite(), localPosition, new Vector3(size.x, size.y, 1f), 6);
        var renderer = cushion.GetComponent<SpriteRenderer>();
        renderer.color = new Color(0.03f, 0.33f, 0.17f, 1f);
        renderer.drawMode = SpriteDrawMode.Sliced;
        renderer.size = size;
    }

    private void CreateRailDiamonds()
    {
        for (int index = 0; index < 6; index++)
        {
            float x = Mathf.Lerp(-TableWidth * 0.35f, TableWidth * 0.35f, index / 5f);
            CreateDiamond("DiamondTop" + index, new Vector3(x, TableHeight * 0.5f + 0.28f, -0.03f));
            CreateDiamond("DiamondBottom" + index, new Vector3(x, -TableHeight * 0.5f - 0.28f, -0.03f));
        }

        for (int index = 0; index < 3; index++)
        {
            float y = Mathf.Lerp(-TableHeight * 0.25f, TableHeight * 0.25f, index / 2f);
            CreateDiamond("DiamondLeft" + index, new Vector3(-TableWidth * 0.5f - 0.28f, y, -0.03f));
            CreateDiamond("DiamondRight" + index, new Vector3(TableWidth * 0.5f + 0.28f, y, -0.03f));
        }
    }

    private void CreateDiamond(string name, Vector3 localPosition)
    {
        var diamond = CreateSpriteObject(name, boardRoot, SoloBilliardsTheme.GetRoundedSprite(), localPosition, new Vector3(0.16f, 0.16f, 1f), 8);
        diamond.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        diamond.GetComponent<SpriteRenderer>().color = new Color(0.92f, 0.86f, 0.72f, 0.82f);
    }

    private void ClearBalls()
    {
        foreach (var ball in balls)
        {
            if (ball.root != null)
            {
                Destroy(ball.root);
            }
        }

        balls.Clear();
        cueBall = null;
    }

    private void CreateRack()
    {
        cueBall = CreateBall(0, new Vector2(-4.5f, 0f));
        cueBall.isCue = true;

        if (currentMode == SoloBilliardsMode.NineBall)
        {
            CreateNineBallRack();
            return;
        }

        int[] rack =
        {
            1,
            9, 2,
            10, 8, 3,
            4, 11, 12, 5,
            13, 6, 14, 7, 15,
        };

        var start = new Vector2(3.8f, 0f);
        int ballIndex = 0;
        for (int row = 0; row < 5; row++)
        {
            for (int column = 0; column <= row; column++)
            {
                float x = start.x + row * BallRadius * 1.82f;
                float y = start.y + (column - row * 0.5f) * BallRadius * 2.1f;
                CreateBall(rack[ballIndex], new Vector2(x, y));
                ballIndex++;
            }
        }
    }

    private void CreateNineBallRack()
    {
        var positions = new[]
        {
            new Vector2(3.35f, 0f),
            new Vector2(3.78f, 0.25f),
            new Vector2(3.78f, -0.25f),
            new Vector2(4.21f, 0.5f),
            new Vector2(4.21f, 0f),
            new Vector2(4.21f, -0.5f),
            new Vector2(4.64f, 0.25f),
            new Vector2(4.64f, -0.25f),
            new Vector2(5.07f, 0f),
        };

        int[] numbers = { 1, 2, 3, 4, 9, 5, 6, 7, 8 };
        for (int index = 0; index < numbers.Length; index++)
        {
            CreateBall(numbers[index], positions[index]);
        }
    }

    private BallState CreateBall(int number, Vector2 position)
    {
        var root = CreateSpriteObject(number == 0 ? "CueBall" : "Ball" + number, ballRoot, SoloBilliardsTheme.GetBallSprite(number), new Vector3(position.x, position.y, 0f), Vector3.one * 0.46f, 12);
        var renderer = root.GetComponent<SpriteRenderer>();
        renderer.sprite = SoloBilliardsTheme.GetBallSprite(number);

        var state = new BallState
        {
            number = number,
            position = position,
            root = root,
            renderer = renderer,
            velocity = Vector2.zero,
        };

        if (number != 0)
        {
            var highlightRoot = CreateSpriteObject("TargetHighlight", root.transform, SoloBilliardsTheme.GetCircleSprite(), Vector3.zero, Vector3.one * 1.32f, 11);
            var highlightRenderer = highlightRoot.GetComponent<SpriteRenderer>();
            highlightRenderer.color = new Color(1f, 0.86f, 0.24f, 0.0f);
            state.highlight = highlightRenderer;

            var labelRoot = new GameObject("Label");
            labelRoot.transform.SetParent(root.transform, false);
            labelRoot.transform.localPosition = new Vector3(0f, -0.02f, 0f);
            var textMesh = labelRoot.AddComponent<TextMesh>();
            textMesh.text = number.ToString();
            textMesh.font = SoloBilliardsTheme.GetFont();
            textMesh.color = number == 8 ? SoloBilliardsTheme.Text : new Color(0.1f, 0.1f, 0.1f, 1f);
            textMesh.fontSize = 60;
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.alignment = TextAlignment.Center;
            textMesh.characterSize = 0.04f;
            var meshRenderer = labelRoot.GetComponent<MeshRenderer>();
            meshRenderer.sortingOrder = 14;
            state.label = textMesh;
        }

        balls.Add(state);
        return state;
    }

    private void SimulateBalls(float deltaTime)
    {
        if (!ballsMoving)
        {
            return;
        }

        bool moving = false;
        for (int index = 0; index < balls.Count; index++)
        {
            var ball = balls[index];
            if (ball.potted)
            {
                continue;
            }

            ball.position += ball.velocity * deltaTime;
            ball.velocity *= 0.992f;
            if (ball.velocity.magnitude < StopThreshold)
            {
                ball.velocity = Vector2.zero;
            }
            else
            {
                moving = true;
            }

            CheckRails(ball);
            CheckPockets(ball);
        }

        ResolveCollisions();

        if (!moving)
        {
            ballsMoving = false;
            if (shotInProgress)
            {
                shotInProgress = false;
                ResolveTurn();
            }
        }
    }

    private void CheckRails(BallState ball)
    {
        if (ball.potted)
        {
            return;
        }

        float maxX = TableWidth * 0.5f - BallRadius;
        float maxY = TableHeight * 0.5f - BallRadius;

        if (ball.position.x < -maxX)
        {
            ball.position.x = -maxX;
            ball.velocity.x = Mathf.Abs(ball.velocity.x) * 0.92f;
            anyRailAfterHit |= shotInProgress && firstHitNumber > 0;
        }
        else if (ball.position.x > maxX)
        {
            ball.position.x = maxX;
            ball.velocity.x = -Mathf.Abs(ball.velocity.x) * 0.92f;
            anyRailAfterHit |= shotInProgress && firstHitNumber > 0;
        }

        if (ball.position.y < -maxY)
        {
            ball.position.y = -maxY;
            ball.velocity.y = Mathf.Abs(ball.velocity.y) * 0.92f;
            anyRailAfterHit |= shotInProgress && firstHitNumber > 0;
        }
        else if (ball.position.y > maxY)
        {
            ball.position.y = maxY;
            ball.velocity.y = -Mathf.Abs(ball.velocity.y) * 0.92f;
            anyRailAfterHit |= shotInProgress && firstHitNumber > 0;
        }
    }

    private void CheckPockets(BallState ball)
    {
        if (ball.potted)
        {
            return;
        }

        for (int index = 0; index < pockets.Length; index++)
        {
            if (Vector2.Distance(ball.position, pockets[index]) <= PocketRadius)
            {
                ball.potted = true;
                ball.velocity = Vector2.zero;
                ball.root.SetActive(false);
                anyPotThisShot = true;
                pottedThisShotNumbers.Add(ball.number);
                if (ball.isCue)
                {
                    cueBallPocketedThisShot = true;
                }
                break;
            }
        }
    }

    private void ResolveCollisions()
    {
        for (int a = 0; a < balls.Count - 1; a++)
        {
            var first = balls[a];
            if (first.potted)
            {
                continue;
            }

            for (int b = a + 1; b < balls.Count; b++)
            {
                var second = balls[b];
                if (second.potted)
                {
                    continue;
                }

                Vector2 delta = second.position - first.position;
                float distance = delta.magnitude;
                float minDistance = BallRadius * 2f;
                if (distance <= 0f || distance >= minDistance)
                {
                    continue;
                }

                Vector2 normal = delta / distance;
                float overlap = minDistance - distance;
                first.position -= normal * overlap * 0.5f;
                second.position += normal * overlap * 0.5f;

                float firstAlong = Vector2.Dot(first.velocity, normal);
                float secondAlong = Vector2.Dot(second.velocity, normal);
                float swap = secondAlong - firstAlong;
                first.velocity += normal * swap;
                second.velocity -= normal * swap;

                if (firstHitNumber < 0)
                {
                    if (first.isCue)
                    {
                        firstHitNumber = second.number;
                    }
                    else if (second.isCue)
                    {
                        firstHitNumber = first.number;
                    }
                }
            }
        }
    }

    private void ResolveTurn()
    {
        if (currentMode == SoloBilliardsMode.Practice)
        {
            ResolvePracticeTurn();
            return;
        }

        if (currentMode == SoloBilliardsMode.NineBall)
        {
            ResolveNineBallTurn();
            return;
        }

        ResolveClassicTurn();
    }

    private void ResolvePracticeTurn()
    {
        var summary = new SoloBilliardsTurnSummary
        {
            nextTurnIsPlayer = true,
            pottedOwnCount = CountPottedThisShot(playerTargets) + CountPottedThisShot(aiTargets),
            pottedNeutralCount = pottedThisShotNumbers.Contains(8) ? 1 : 0,
        };

        playerTurn = true;
        if (cueBallPocketedThisShot)
        {
            summary.foul = true;
            summary.freeBallForPlayer = true;
            summary.foulReason = "白球落袋";
            summary.message = "白球落袋，自由摆球继续练习。";
            EnterFreeBall();
        }
        else if (summary.pottedOwnCount + summary.pottedNeutralCount > 0)
        {
            summary.message = $"进球 {summary.pottedOwnCount + summary.pottedNeutralCount} 个，继续练习。";
        }
        else
        {
            summary.message = firstHitNumber > 0 ? "继续练习下一杆。" : "未碰到球，重新瞄准。";
        }

        TurnEnded?.Invoke(summary);
    }

    private void ResolveNineBallTurn()
    {
        bool firstHitLegal = firstHitNumber > 0 && firstHitNumber == requiredFirstHitNumber;
        bool foul = cueBallPocketedThisShot || !firstHitLegal || (!anyPotThisShot && !anyRailAfterHit);
        bool pottedNine = pottedThisShotNumbers.Contains(9);
        int pottedNumbered = CountPottedThisShot(1, 9);

        var summary = new SoloBilliardsTurnSummary
        {
            foul = foul,
            pottedOwnCount = pottedNumbered,
            pottedNeutralCount = 0,
        };

        if (pottedNine && !foul)
        {
            summary.playerWon = playerTurn;
            summary.aiWon = !playerTurn;
            summary.nextTurnIsPlayer = playerTurn;
            summary.message = playerTurn ? "9号球合法进袋，胜利！" : "AI 打进9号球。";
            TurnEnded?.Invoke(summary);
            return;
        }

        if (pottedNine && foul)
        {
            RespawnBall(9, new Vector2(4.25f, 0f));
            pottedThisShotNumbers.Remove(9);
            pottedNumbered = Mathf.Max(0, pottedNumbered - 1);
            summary.pottedOwnCount = pottedNumbered;
        }

        if (foul)
        {
            ResolveFoul(summary, GetFoulReason(firstHitLegal));
        }
        else if (pottedNumbered > 0)
        {
            summary.nextTurnIsPlayer = playerTurn;
            summary.message = playerTurn ? "合法进球，继续击球。" : "AI 合法进球，继续。";
        }
        else
        {
            SwitchTurn(summary, playerTurn ? "轮到对手。" : "轮到玩家。");
        }

        TurnEnded?.Invoke(summary);
    }

    private void ResolveClassicTurn()
    {
        var ownTargets = playerTurn ? playerTargets : aiTargets;
        var opponentTargets = playerTurn ? aiTargets : playerTargets;
        int pottedOwn = groupsAssigned ? CountPottedThisShot(ownTargets) : CountPottedThisShot(1, 15) - (pottedThisShotNumbers.Contains(8) ? 1 : 0);
        int pottedOpponent = CountPottedThisShot(opponentTargets);
        bool ownClearedBeforeShot = ownRemainingBeforeShot == 0;
        bool firstHitLegal = firstHitNumber > 0 && (!groupsAssigned
            ? firstHitNumber != 8
            : ownTargets.Contains(firstHitNumber) || (firstHitNumber == 8 && ownClearedBeforeShot));
        bool foul = cueBallPocketedThisShot || !firstHitLegal || (!anyPotThisShot && !anyRailAfterHit);
        bool pottedEight = pottedThisShotNumbers.Contains(8);

        var summary = new SoloBilliardsTurnSummary
        {
            foul = foul,
            pottedOwnCount = pottedOwn,
            pottedOpponentCount = pottedOpponent,
            pottedNeutralCount = pottedEight ? 1 : 0,
        };

        if (pottedEight)
        {
            if (!ownClearedBeforeShot || foul)
            {
                summary.playerWon = !playerTurn;
                summary.aiWon = playerTurn;
                summary.message = playerTurn ? "黑8提前进袋，判负。" : "AI 犯规打进黑8。";
            }
            else
            {
                summary.playerWon = playerTurn;
                summary.aiWon = !playerTurn;
                summary.message = playerTurn ? "黑8合法进袋，胜利！" : "AI 清台结束本局。";
            }

            summary.nextTurnIsPlayer = playerTurn;
            TurnEnded?.Invoke(summary);
            return;
        }

        if (foul)
        {
            ResolveFoul(summary, GetFoulReason(firstHitLegal));
        }
        else if (pottedOwn > 0)
        {
            bool assignedThisShot = !groupsAssigned;
            int firstPottedNumber = GetFirstObjectBallPottedThisShot();
            if (assignedThisShot && firstPottedNumber > 0 && firstPottedNumber != 8)
            {
                AssignGroups(playerTurn, firstPottedNumber <= 7);
            }

            summary.nextTurnIsPlayer = playerTurn;
            summary.message = assignedThisShot
                ? "开球进球，花色已分配。"
                : playerTurn ? "连续进球，继续击球。" : "AI 继续进攻。";
        }
        else
        {
            SwitchTurn(summary, playerTurn ? "轮到对手。" : "轮到玩家。");
        }

        TurnEnded?.Invoke(summary);
    }

    private void ResolveFoul(SoloBilliardsTurnSummary summary, string reason)
    {
        playerTurn = !playerTurn;
        summary.foul = true;
        summary.foulReason = reason;
        summary.nextTurnIsPlayer = playerTurn;
        summary.freeBallForPlayer = playerTurn;
        summary.freeBallForAi = !playerTurn;
        summary.message = playerTurn
            ? $"{reason}，玩家获得自由球。"
            : aiEnabled ? $"{reason}，AI 获得自由球。" : $"{reason}，玩家 2 获得自由球。";
        EnterFreeBall();

        if (!playerTurn && aiEnabled)
        {
            aiDelay = 0.85f;
        }
    }

    private void SwitchTurn(SoloBilliardsTurnSummary summary, string message)
    {
        playerTurn = !playerTurn;
        summary.nextTurnIsPlayer = playerTurn;
        summary.message = message;

        if (!playerTurn && aiEnabled)
        {
            aiDelay = 0.8f;
        }
    }

    private string GetFoulReason(bool firstHitLegal)
    {
        if (cueBallPocketedThisShot)
        {
            return "白球落袋";
        }

        if (firstHitNumber <= 0)
        {
            return "未碰到目标球";
        }

        if (!firstHitLegal)
        {
            return currentMode == SoloBilliardsMode.NineBall
                ? $"应先碰 {requiredFirstHitNumber} 号球"
                : "首碰非目标球";
        }

        return "击球后未进球且未碰库";
    }

    private void EnterFreeBall()
    {
        freeBallPlacement = true;
        if (cueBall == null)
        {
            return;
        }

        cueBall.potted = false;
        cueBall.root.SetActive(true);
        cueBall.position = new Vector2(playerTurn ? -4.2f : 4.2f, 0f);
        cueBall.velocity = Vector2.zero;
        cueBall.position = FindNearestLegalCuePlacement(cueBall.position);
        freeBallPlacementLegal = IsCueBallPlacementLegal(cueBall.position);
        UpdateVisuals();
    }

    private void PerformAiFreeBallPlacement()
    {
        if (cueBall == null)
        {
            return;
        }

        BallState target = FindBestAiTarget();
        Vector2 desired = target != null ? target.position + new Vector2(-1.8f, 0f) : new Vector2(4.2f, 0f);
        cueBall.position = FindNearestLegalCuePlacement(desired);
        cueBall.velocity = Vector2.zero;
        cueBall.potted = false;
        cueBall.root.SetActive(true);
        freeBallPlacementLegal = true;
        freeBallPlacement = false;
        UpdateVisuals();
    }

    private void PerformAiShot()
    {
        var targetBall = FindBestAiTarget();

        if (targetBall == null)
        {
            return;
        }

        Vector2 direction = (targetBall.position - cueBall.position).normalized;
        float noise = currentDifficulty switch
        {
            SoloBilliardsDifficulty.Easy => 13f,
            SoloBilliardsDifficulty.Normal => 6f,
            _ => 2.5f,
        };

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        angle += UnityEngine.Random.Range(-noise, noise);
        aimAngle = angle;
        chargeValue = currentDifficulty switch
        {
            SoloBilliardsDifficulty.Easy => 0.44f,
            SoloBilliardsDifficulty.Normal => 0.58f,
            _ => 0.7f,
        };

        ReleaseShot(true);
    }

    private BallState FindBestAiTarget()
    {
        HashSet<int> targetSet;
        if (currentMode == SoloBilliardsMode.NineBall)
        {
            int targetNumber = GetCurrentLegalTargetNumber();
            targetSet = targetNumber > 0 ? new HashSet<int> { targetNumber } : new HashSet<int> { 9 };
        }
        else
        {
            targetSet = RemainingCount(aiTargets) == 0 ? new HashSet<int> { 8 } : aiTargets;
        }

        BallState targetBall = null;
        float nearestDistance = float.MaxValue;

        foreach (var ball in balls)
        {
            if (ball.potted || !targetSet.Contains(ball.number))
            {
                continue;
            }

            float distance = Vector2.Distance(cueBall.position, ball.position);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                targetBall = ball;
            }
        }

        return targetBall ?? FindBall(8);
    }

    private void UpdateVisuals()
    {
        foreach (var ball in balls)
        {
            if (ball.root == null)
            {
                continue;
            }

            if (!ball.potted)
            {
                ball.root.transform.localPosition = new Vector3(ball.position.x, ball.position.y, 0f);
            }

            if (ball.highlight != null)
            {
                ball.highlight.color = IsLegalTarget(ball.number) && !ballsMoving && !freeBallPlacement
                    ? new Color(1f, 0.86f, 0.24f, 0.42f)
                    : new Color(1f, 0.86f, 0.24f, 0f);
            }
        }

        if (cueBall == null || cueBall.potted || paused)
        {
            aimLine.enabled = false;
            targetLine.enabled = false;
            cueVisual.SetActive(false);
            return;
        }

        if (cueBall.renderer != null)
        {
            cueBall.renderer.color = freeBallPlacement && !freeBallPlacementLegal
                ? new Color(1f, 0.46f, 0.42f, 1f)
                : Color.white;
        }

        cueVisual.SetActive(!ballsMoving && !freeBallPlacement);
        aimLine.enabled = aimAssistEnabled && !ballsMoving && !freeBallPlacement;
        targetLine.enabled = aimAssistEnabled && !ballsMoving && !freeBallPlacement;

        Vector2 direction = AngleToDirection(aimAngle);
        Vector2 start = cueBall.position;
        Vector2 end = cueBall.position + direction * GetAimAssistLength();
        BallState targetBall = FindClosestTargetAlongRay(start, direction);

        if (targetBall != null)
        {
            end = cueBall.position + direction * Vector2.Distance(start, targetBall.position);
            Vector2 reflected = (targetBall.position - start).normalized;
            targetLine.SetPosition(0, new Vector3(targetBall.position.x, targetBall.position.y, -0.1f));
            targetLine.SetPosition(1, new Vector3(targetBall.position.x + reflected.x * 1.8f, targetBall.position.y + reflected.y * 1.8f, -0.1f));
        }
        else
        {
            targetLine.SetPosition(0, new Vector3(end.x, end.y, -0.1f));
            targetLine.SetPosition(1, new Vector3(end.x + direction.x * 0.8f, end.y + direction.y * 0.8f, -0.1f));
        }

        aimLine.SetPosition(0, new Vector3(start.x, start.y, -0.1f));
        aimLine.SetPosition(1, new Vector3(end.x, end.y, -0.1f));

        float cueDistance = 2.15f + chargeValue * 0.5f;
        cueVisual.transform.localPosition = new Vector3(start.x - direction.x * cueDistance, start.y - direction.y * cueDistance, 0f);
        cueVisual.transform.localRotation = Quaternion.Euler(0f, 0f, aimAngle);
        cueVisual.transform.localScale = new Vector3(1f, 1f, 1f);
    }

    private BallState FindClosestTargetAlongRay(Vector2 start, Vector2 direction)
    {
        BallState found = null;
        float closest = float.MaxValue;
        foreach (var ball in balls)
        {
            if (ball.potted || ball.isCue)
            {
                continue;
            }

            Vector2 toBall = ball.position - start;
            float along = Vector2.Dot(toBall, direction);
            if (along < 0f || along > closest)
            {
                continue;
            }

            float perpendicular = Vector2.Dot(toBall, new Vector2(-direction.y, direction.x));
            if (Mathf.Abs(perpendicular) <= BallRadius * 1.15f)
            {
                closest = along;
                found = ball;
            }
        }

        return found;
    }

    private bool IsLegalTarget(int number)
    {
        if (number <= 0)
        {
            return false;
        }

        if (currentMode == SoloBilliardsMode.NineBall)
        {
            return number == GetCurrentLegalTargetNumber();
        }

        if (currentMode == SoloBilliardsMode.Practice)
        {
            return true;
        }

        if (currentMode != SoloBilliardsMode.NineBall && !groupsAssigned)
        {
            return number != 8;
        }

        var targetSet = playerTurn ? playerTargets : aiTargets;
        if (RemainingCount(targetSet) == 0)
        {
            return number == 8;
        }

        return targetSet.Contains(number);
    }

    private float GetAimAssistLength()
    {
        if (currentMode == SoloBilliardsMode.Practice)
        {
            return 5.8f * aimAssistLengthScale;
        }

        return currentDifficulty switch
        {
            SoloBilliardsDifficulty.Easy => 5.4f * aimAssistLengthScale,
            SoloBilliardsDifficulty.Normal => 4.7f * aimAssistLengthScale,
            _ => 3.8f * aimAssistLengthScale,
        };
    }

    private bool ScreenToBoard(Vector2 screenPoint, out Vector2 boardPoint)
    {
        boardPoint = Vector2.zero;
        if (boardCamera == null)
        {
            return false;
        }

        var world = boardCamera.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, Mathf.Abs(boardCamera.transform.position.z)));
        boardPoint = new Vector2(world.x, world.y);
        return true;
    }

    private void UpdateViewZoom()
    {
        if (boardCamera == null)
        {
            return;
        }

        float target = precisionAim ? Mathf.Max(3.8f, viewZoom - 0.62f) : viewZoom;
        boardCamera.orthographicSize = Mathf.Lerp(boardCamera.orthographicSize, target, Time.unscaledDeltaTime * 8f);
    }

    private Vector2 ClampInsideTable(Vector2 point)
    {
        float minX = -TableWidth * 0.5f + BallRadius;
        float maxX = TableWidth * 0.5f - BallRadius;
        float minY = -TableHeight * 0.5f + BallRadius;
        float maxY = TableHeight * 0.5f - BallRadius;
        return new Vector2(Mathf.Clamp(point.x, minX, maxX), Mathf.Clamp(point.y, minY, maxY));
    }

    private int CountPotted(HashSet<int> numbers)
    {
        int count = 0;
        foreach (var ball in balls)
        {
            if (ball.potted && numbers.Contains(ball.number))
            {
                count++;
            }
        }

        return count;
    }

    private int CountPottedThisShot(HashSet<int> numbers)
    {
        int count = 0;
        for (int index = 0; index < pottedThisShotNumbers.Count; index++)
        {
            if (numbers.Contains(pottedThisShotNumbers[index]))
            {
                count++;
            }
        }

        return count;
    }

    private int CountPottedThisShot(int minNumber, int maxNumber)
    {
        int count = 0;
        for (int index = 0; index < pottedThisShotNumbers.Count; index++)
        {
            int number = pottedThisShotNumbers[index];
            if (number >= minNumber && number <= maxNumber)
            {
                count++;
            }
        }

        return count;
    }

    private int GetFirstObjectBallPottedThisShot()
    {
        for (int index = 0; index < pottedThisShotNumbers.Count; index++)
        {
            int number = pottedThisShotNumbers[index];
            if (number >= 1 && number <= 15 && number != 8)
            {
                return number;
            }
        }

        return -1;
    }

    private int RemainingCount(HashSet<int> numbers)
    {
        int count = 0;
        foreach (var ball in balls)
        {
            if (!ball.potted && numbers.Contains(ball.number))
            {
                count++;
            }
        }

        return count;
    }

    private ShotSnapshot CaptureSnapshot()
    {
        var snapshot = new ShotSnapshot
        {
            playerTurn = playerTurn,
            groupsAssigned = groupsAssigned,
            freeBallPlacement = freeBallPlacement,
            freeBallPlacementLegal = freeBallPlacementLegal,
            requiredFirstHitNumber = requiredFirstHitNumber,
            ownRemainingBeforeShot = ownRemainingBeforeShot,
            chargeValue = chargeValue,
            aimAngle = aimAngle,
            verticalSpin = verticalSpin,
            spinMode = spinMode,
        };

        foreach (var ball in balls)
        {
            snapshot.balls.Add(new BallSnapshot
            {
                number = ball.number,
                potted = ball.potted,
                position = ball.position,
                velocity = ball.velocity,
            });
        }

        return snapshot;
    }

    private BallState FindBall(int number)
    {
        for (int index = 0; index < balls.Count; index++)
        {
            if (balls[index].number == number)
            {
                return balls[index];
            }
        }

        return null;
    }

    private void RespawnBall(int number, Vector2 preferredPosition)
    {
        var ball = FindBall(number);
        if (ball == null)
        {
            return;
        }

        ball.potted = false;
        ball.position = FindNearestLegalBallPlacement(preferredPosition, ball);
        ball.velocity = Vector2.zero;
        ball.root.SetActive(true);
    }

    private Vector2 FindNearestLegalCuePlacement(Vector2 preferred)
    {
        preferred = ClampInsideTable(preferred);
        if (IsCueBallPlacementLegal(preferred))
        {
            return preferred;
        }

        for (int radiusStep = 1; radiusStep <= 16; radiusStep++)
        {
            float radius = radiusStep * BallRadius * 0.75f;
            for (int angleStep = 0; angleStep < 16; angleStep++)
            {
                float angle = angleStep / 16f * Mathf.PI * 2f;
                var candidate = ClampInsideTable(preferred + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
                if (IsCueBallPlacementLegal(candidate))
                {
                    return candidate;
                }
            }
        }

        return new Vector2(playerTurn ? -4.2f : 4.2f, 0f);
    }

    private Vector2 FindNearestLegalBallPlacement(Vector2 preferred, BallState ignored)
    {
        preferred = ClampInsideTable(preferred);
        for (int radiusStep = 0; radiusStep <= 18; radiusStep++)
        {
            float radius = radiusStep * BallRadius * 0.8f;
            for (int angleStep = 0; angleStep < 18; angleStep++)
            {
                float angle = angleStep / 18f * Mathf.PI * 2f;
                var candidate = ClampInsideTable(preferred + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
                if (IsBallPlacementLegal(candidate, ignored))
                {
                    return candidate;
                }
            }
        }

        return preferred;
    }

    private bool IsCueBallPlacementLegal(Vector2 point)
    {
        return IsBallPlacementLegal(point, cueBall);
    }

    private bool IsBallPlacementLegal(Vector2 point, BallState ignored)
    {
        foreach (var ball in balls)
        {
            if (ball == ignored || ball.potted)
            {
                continue;
            }

            if (Vector2.Distance(point, ball.position) < BallRadius * 2.18f)
            {
                return false;
            }
        }

        return true;
    }

    private List<int> GetRemainingBalls(bool forPlayer)
    {
        var result = new List<int>();

        if (currentMode == SoloBilliardsMode.NineBall)
        {
            if (!forPlayer)
            {
                var nine = FindBall(9);
                if (nine != null && !nine.potted)
                {
                    result.Add(9);
                }

                return result;
            }

            foreach (var ball in balls)
            {
                if (!ball.potted && ball.number >= 1 && ball.number <= 9)
                {
                    result.Add(ball.number);
                }
            }

            result.Sort();
            return result;
        }

        var targetSet = forPlayer ? playerTargets : aiTargets;
        foreach (var ball in balls)
        {
            if (!ball.potted && targetSet.Contains(ball.number))
            {
                result.Add(ball.number);
            }
        }

        if (RemainingCount(targetSet) == 0)
        {
            var eight = FindBall(8);
            if (eight != null && !eight.potted)
            {
                result.Add(8);
            }
        }

        return result;
    }

    private int GetCurrentLegalTargetNumber()
    {
        if (currentMode == SoloBilliardsMode.NineBall)
        {
            int lowest = int.MaxValue;
            foreach (var ball in balls)
            {
                if (!ball.potted && ball.number >= 1 && ball.number <= 9 && ball.number < lowest)
                {
                    lowest = ball.number;
                }
            }

            return lowest == int.MaxValue ? -1 : lowest;
        }

        if (currentMode == SoloBilliardsMode.Practice)
        {
            return -1;
        }

        var targetSet = playerTurn ? playerTargets : aiTargets;
        if (RemainingCount(targetSet) == 0)
        {
            return 8;
        }

        int lowestTarget = int.MaxValue;
        foreach (int number in targetSet)
        {
            var ball = FindBall(number);
            if (ball != null && !ball.potted && number < lowestTarget)
            {
                lowestTarget = number;
            }
        }

        return lowestTarget == int.MaxValue ? 8 : lowestTarget;
    }

    private string GetCurrentTargetLabel()
    {
        if (currentMode == SoloBilliardsMode.Practice)
        {
            return "练习：任意目标";
        }

        if (currentMode == SoloBilliardsMode.NineBall)
        {
            int target = GetCurrentLegalTargetNumber();
            return target > 0 ? $"目标：先碰 {target} 号球" : "目标：打进 9 号球";
        }

        if (!groupsAssigned)
        {
            return "目标：开球后确定花色";
        }

        var targetSet = playerTurn ? playerTargets : aiTargets;
        return RemainingCount(targetSet) == 0 ? "目标：黑8" : playerTurn ? "目标：1-7号球" : "目标：9-15号球";
    }

    private void ResetTargetGroups()
    {
        playerTargets.Clear();
        aiTargets.Clear();
        for (int number = 1; number <= 7; number++)
        {
            playerTargets.Add(number);
            aiTargets.Add(number + 8);
        }
    }

    private void AssignGroups(bool playerIsShooter, bool playerShooterGetsSolids)
    {
        groupsAssigned = true;
        bool playerGetsSolids = playerIsShooter ? playerShooterGetsSolids : !playerShooterGetsSolids;
        playerTargets.Clear();
        aiTargets.Clear();

        for (int number = 1; number <= 7; number++)
        {
            if (playerGetsSolids)
            {
                playerTargets.Add(number);
                aiTargets.Add(number + 8);
            }
            else
            {
                playerTargets.Add(number + 8);
                aiTargets.Add(number);
            }
        }
    }

    private static Vector2 AngleToDirection(float angle)
    {
        float radians = angle * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)).normalized;
    }

    private Transform CreateWoodRail(string name, Vector3 localPosition, Vector2 size)
    {
        var rail = CreateSpriteObject(name, null, SoloBilliardsTheme.GetRoundedSprite(), localPosition, new Vector3(size.x, size.y, 1f), 5);
        var renderer = rail.GetComponent<SpriteRenderer>();
        renderer.sprite = Sprite.Create(SoloBilliardsTheme.GetWoodTexture(), new Rect(0f, 0f, SoloBilliardsTheme.GetWoodTexture().width, SoloBilliardsTheme.GetWoodTexture().height), new Vector2(0.5f, 0.5f), 64f);
        renderer.drawMode = SpriteDrawMode.Sliced;
        renderer.size = size;
        return rail.transform;
    }

    private static GameObject CreateSpriteObject(string name, Transform parent, Sprite sprite, Vector3 localPosition, Vector3 localScale, int sortingOrder)
    {
        var go = new GameObject(name);
        if (parent != null)
        {
            go.transform.SetParent(parent, false);
        }

        go.transform.localPosition = localPosition;
        go.transform.localScale = localScale;
        var renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = sortingOrder;
        return go;
    }

    private LineRenderer CreateLine(string name, Material material, Color color, float width)
    {
        var go = new GameObject(name);
        go.transform.SetParent(boardRoot, false);
        var line = go.AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.material = material;
        line.startWidth = width;
        line.endWidth = width;
        line.numCapVertices = 8;
        line.sortingOrder = 20;
        line.startColor = color;
        line.endColor = color;
        line.useWorldSpace = false;
        return line;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using PDTwin.Point;

public class CircuitManager : MonoBehaviour
{
    private const int NavigationStepCount = 4;
    private const int HmiStepIndex = 3;
    private const int WireLayoutSlotCount = 6;
    private const string StartSceneName = "StartScene";
    private const string CompletionCheatCode = "6394";
    private const string NewBoardTextureResource = "NewServoWiringBoard";
    private const string NewWiringResourceRoot = "NewWiring/JackConnector_";
    private const float NewSocketDiameterPixels = 20f;
    private const float SceneAuthoredJackDiameterPixels = 14f;
    private static readonly string[] PracticalNavigationLabels =
    {
        "1. \u0110\u1EA5u n\u1ED1i m\u1EA1ch \u0111i\u1EC1u khi\u1EC3n \u0111\u1ED9ng c\u01A1",
        "2. \u0110\u1EA5u n\u1ED1i encoder",
        "3. \u0110\u1EA5u n\u1ED1i m\u1EA1ch l\u1EF1c",
        "4. V\u1EADn h\u00E0nh"
    };
    private static readonly string[] NavigationStepTitles = { "Bước 1", "Bước 2", "Bước 3", "Bước 4" };
    private static readonly string[] NavigationStepDescriptions =
    {
        "Đấu nối mạch điều khiển động cơ",
        "Đấu nối encoder",
        "Đấu nối mạch lực",
        "Vận hành"
    };

    public static CircuitManager Instance;

    [Header("Ba buoc noi day")]
    public List<GameObject> stepRoots = new List<GameObject>();
    public List<GameObject> guideRoots = new List<GameObject>();
    public int currentStepIndex;

    [Header("Bo tri hai hang wire head")]
    public bool arrangeWireHeadsOnStart = false;
    public Vector3 layoutCenter = new Vector3(256.14f, 0.08f, -47.286f);
    public float columnSpacing = 0.055f;
    public float rowSpacing = 0.07f;
    public float wireDisplayLength = 0.1f;

    [Header("Object legacy khong tham gia gameplay")]
    public List<GameObject> objectsToDisable = new List<GameObject>();

    [Header("Nen trang cho socket label")]
    public bool createSocketLabelBackgrounds = true;
    public Color socketLabelBackgroundColor = new Color(1f, 1f, 1f, 0.92f);
    public Vector2 socketLabelBackgroundPadding = new Vector2(14f, 8f);

    [Header("Popup ket qua tung buoc")]
    public bool createStepResultPopup = true;
    public Vector2 stepResultPopupSize = new Vector2(620f, 440f);

    [Header("Thanh xem lai bon buoc")]
    public bool createStepNavigationBar = true;
    public Vector2 stepNavigationButtonSize = new Vector2(172f, 82f);
    public Vector2 stepNavigationMargin = new Vector2(24f, 24f);

    [Header("Bo cuc thuc hanh dang the")]
    public bool createPracticalWorkspaceLayout = true;
    public float practicalCameraVerticalFov = 68f;
    public Vector2 practicalCameraOffset = new Vector2(0.044f, -0.062f);

    [Header("Chon hai socket de tu dong noi day")]
    public bool connectBySocketClick = true;
    [Tooltip("Model day da noi, sap theo so day tu 1 den 15.")]
    public GameObject[] connectedWirePrefabs = new GameObject[15];

    [Header("Camera responsive khong crop hai ben")]
    public bool preserveWideCameraFraming = true;
    public float cameraDesignAspect = 2.25f;
    public float cameraDesignVerticalFov = 60f;

    [Header("Heading tren bang socket - chi Buoc 1 den 3")]
    public bool createBoardStepHeading = true;

    [Header("HMI chi mo sau khi xong ca ba buoc")]
    public string hmiSceneName = "HMI_scene";
    public GameObject hmiPanel;
    public GameObject cameraStream;

    [Header("Thong tin runtime")]
    public int totalWires = 14;
    public int completedWires;

    private PLCController_v2 plcControllerV2;
    private bool initialized;
    private bool systemUnlocked;
    private bool popupVisible;
    private bool pendingStepCompletion;
    private int popupClosedFrame = -1;
    private int visibleStepIndex;
    private bool stepFourIntroShown;
    private int highestUnlockedStepIndex;
    private bool hmiSceneLoading;
    private string cheatCodeBuffer = string.Empty;
    private GameObject stepResultPopupRoot;
    private GameObject stepNavigationRoot;
    private GameObject guideReturnRoot;
    private GameObject practicalWorkspaceRoot;
    private GameObject practicalWorkspaceMaskRoot;
    private RectTransform stepNavigationPanelRect;
    private RectTransform guideReturnButtonRect;
    private RectTransform previousStepButtonShadow;
    private RectTransform resetStepButtonShadow;
    private Button previousStepButton;
    private Button resetStepButton;
    private int lastPracticalActionFrame = -1;
    private SocketPoint selectedSocket;
    private readonly Dictionary<int, GameObject> replacementWireInstances =
        new Dictionary<int, GameObject>();
    private readonly List<Button> stepNavigationButtons = new List<Button>();
    private readonly List<StepNavigationItem> stepNavigationItems = new List<StepNavigationItem>();
    private readonly List<SocketPoint> focusedStepSockets = new List<SocketPoint>();
    private TextMeshProUGUI popupIconText;
    private TextMeshProUGUI popupStatusText;
    private TextMeshProUGUI popupMessageText;
    private TextMeshProUGUI popupButtonText;
    private TextMeshProUGUI practicalWireGuideText;
    private readonly List<GameObject> practicalWireRows = new List<GameObject>();
    private readonly List<TextMeshProUGUI> practicalWireRowNumbers = new List<TextMeshProUGUI>();
    private readonly List<Image> practicalWireRowBackgrounds = new List<Image>();
    private readonly List<Image> popupCheckGraphics = new List<Image>();
    private Image popupIconBackground;
    private BoardStepHeading boardStepHeading;
    private static Sprite roundedRectangleSprite;
    private static Sprite socketLabelBackgroundSprite;
    private static Sprite circleSprite;
    private static Sprite ringSprite;
    private static Sprite playTriangleSprite;
    private static bool hasSavedProgress;
    private static int savedCurrentStepIndex;
    private static int savedVisibleStepIndex;
    private static int savedHighestUnlockedStepIndex;
    private static int savedCompletedWires;
    private static bool savedSystemUnlocked;
    private Material newBoardMaterial;
    private GameObject newBoardSurface;
    private GameObject newSocketVisualRoot;
    private GameObject motorSocketLabelRoot;
    private readonly List<MotorSocketLabelBinding> motorSocketLabels =
        new List<MotorSocketLabelBinding>();
    private SocketPoint hoveredSocket;
    private SceneAuthoredWiringBoard sceneAuthoredWiringBoard;
    private readonly List<SavedRendererVisibility> legacyRendererStates = new List<SavedRendererVisibility>();
    private readonly List<SavedSocketPose> savedSocketPoses = new List<SavedSocketPose>();
    private static readonly List<SavedWireConnection> savedWireConnections = new List<SavedWireConnection>();

    private sealed class StepNavigationItem
    {
        public Image Background;
        public Image Border;
        public Image Shadow;
        public Image Indicator;
        public TextMeshProUGUI Title;
        public TextMeshProUGUI Description;
        public readonly List<Graphic> IconGraphics = new List<Graphic>();
    }

    private sealed class SavedWireConnection
    {
        public int StepIndex;
        public string WireName;
        public string SocketA;
        public string SocketB;
    }

    private sealed class MotorSocketLabelBinding
    {
        public SocketPoint Socket;
        public RectTransform Rect;
        public Vector2 ScreenOffset;
    }

    private sealed class SavedRendererVisibility
    {
        public Renderer Renderer;
        public bool WasEnabled;
    }

    private sealed class SavedSocketPose
    {
        public SocketPoint Socket;
        public Vector3 OriginalPosition;
        public Quaternion OriginalRotation;
        public Vector3 WiringPosition;
        public Quaternion WiringRotation;
    }

    public bool IsPopupVisible => popupVisible || Time.frameCount == popupClosedFrame;
    public bool IsOperationStepVisible => visibleStepIndex == HmiStepIndex;
    public int VisibleStepNumber => visibleStepIndex + 1;
    public int PracticeStepNumber => Mathf.Clamp(currentStepIndex + 1, 1, NavigationStepCount);
    public string SelectedSocketId => selectedSocket != null ? selectedSocket.socketID : null;

    public IEnumerable<(int Step, string First, string Second, bool Correct)> ReadConnectedWires()
    {
        for (int index = 0; index < stepRoots.Count; index++)
        {
            foreach (WireBody wire in GetStepWires(stepRoots[index]))
            {
                var first = wire.plugA?.connectedSocket;
                var second = wire.plugB?.connectedSocket;
                if (wire.isFullyConnected && first != null && second != null)
                    yield return (index + 1, first.socketID, second.socketID, wire.isCorrect);
            }
        }
    }

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        InitializeGame();
    }

    private void Update()
    {
        HandleCompletionCheatCode();
        UpdateSocketHover();
        HandleSocketClickInput();
        UpdateMotorSocketLabelPositions();
    }

    private void UpdateSocketHover()
    {
        SocketPoint nextHoveredSocket = null;
        bool canHover = connectBySocketClick && initialized && !popupVisible &&
            !systemUnlocked && visibleStepIndex == currentStepIndex;
        if (canHover)
        {
            Vector2 screenPosition = Mouse.current != null
                ? Mouse.current.position.ReadValue()
                : (Vector2)Input.mousePosition;
            if (!IsScreenPointInside(resetStepButton, screenPosition) &&
                !IsScreenPointInside(previousStepButton, screenPosition) &&
                !IsPointerOverStepNavigation(screenPosition))
            {
                nextHoveredSocket = FindSocketAtScreenPosition(screenPosition);
            }
        }

        if (hoveredSocket == nextHoveredSocket)
            return;

        if (hoveredSocket != null)
            hoveredSocket.SetPointerHover(false);
        hoveredSocket = nextHoveredSocket;
        if (hoveredSocket != null)
            hoveredSocket.SetPointerHover(true);
    }

    private void HandleSocketClickInput()
    {
        if (!connectBySocketClick || !initialized || popupVisible || systemUnlocked ||
            visibleStepIndex != currentStepIndex)
        {
            return;
        }

        bool clickStarted = Mouse.current != null
            ? Mouse.current.leftButton.wasPressedThisFrame
            : Input.GetMouseButtonDown(0);
        if (!clickStarted)
            return;

        Vector2 screenPosition = Mouse.current != null
            ? Mouse.current.position.ReadValue()
            : (Vector2)Input.mousePosition;
        if (IsScreenPointInside(resetStepButton, screenPosition))
        {
            InvokePracticalAction(ResetVisibleStep);
            return;
        }

        if (IsScreenPointInside(previousStepButton, screenPosition))
        {
            InvokePracticalAction(ShowPreviousPracticalStep);
            return;
        }

        if (IsPointerOverStepNavigation(screenPosition))
            return;

        SocketPoint clickedSocket = FindSocketAtScreenPosition(screenPosition);
        if (clickedSocket == null)
            return;

        Debug.Log($"[Circuit] Click socket: {clickedSocket.socketID}");
        HandleSocketClicked(clickedSocket);
    }

    private SocketPoint FindSocketAtScreenPosition(Vector2 screenPosition)
    {
        Camera mainCamera = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        if (mainCamera == null)
            return null;

        Ray ray = mainCamera.ScreenPointToRay(screenPosition);
        foreach (RaycastHit hit in Physics.RaycastAll(ray).OrderBy(candidate => candidate.distance))
        {
            SocketPoint socket = hit.collider.GetComponentInParent<SocketPoint>();
            if (socket != null && focusedStepSockets.Contains(socket))
                return socket;
        }

        float maximumScreenDistance = Mathf.Clamp(Screen.height * 0.028f, 24f, 38f);
        SocketPoint nearestSocket = null;
        float nearestDistance = maximumScreenDistance;
        foreach (SocketPoint socket in focusedStepSockets)
        {
            if (socket == null || !socket.gameObject.activeInHierarchy)
                continue;

            Vector3 socketScreenPosition = mainCamera.WorldToScreenPoint(socket.transform.position);
            if (socketScreenPosition.z <= 0f)
                continue;

            float distance = Vector2.Distance(screenPosition, socketScreenPosition);
            if (distance >= nearestDistance)
                continue;

            nearestDistance = distance;
            nearestSocket = socket;
        }

        return nearestSocket;
    }

    private bool IsPointerOverWorkspaceAction(Vector2 screenPosition)
    {
        return IsScreenPointInside(previousStepButton, screenPosition) ||
            IsScreenPointInside(resetStepButton, screenPosition);
    }

    private static bool IsScreenPointInside(Button button, Vector2 screenPosition)
    {
        if (button == null || !button.gameObject.activeInHierarchy)
            return false;

        RectTransform rect = button.transform as RectTransform;
        Canvas canvas = button.GetComponentInParent<Canvas>();
        Camera eventCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;
        return rect != null && RectTransformUtility.RectangleContainsScreenPoint(
            rect, screenPosition, eventCamera);
    }

    public void InitializeGame()
    {
        if (initialized)
            return;

        initialized = true;
        plcControllerV2 = PLCController_v2.Instance != null
            ? PLCController_v2.Instance
            : FindObjectOfType<PLCController_v2>();

        // Finalize the camera first. The replacement board and all socket
        // anchors are then built square to the camera's final pose.
        EnsureResponsiveCameraFraming();

        AutoFindStepRoots();
        AutoFindGuideRoots();
        if (stepRoots.Count != 3)
        {
            Debug.LogError("[Circuit] Khong the bat dau vi chua du ba nhom day.");
            return;
        }

        DisableLegacyObjects();
        MoveCoveredSocketLabelsAwayFromWires();
        EnsureSocketLabelBackgrounds();
        CreateStepResultPopup();
        CreateStepNavigationBar();
        CreateGuideReturnButton();
        CreatePracticalWorkspaceLayout();
        ApplyNewServoBoardLayout();
        CreateMotorSocketLabels(Camera.main);
        EnsureBoardStepHeading();
        ApplyExtraBoldPracticalText();

        if (connectBySocketClick)
            InitializeSocketClickMode();
        else if (arrangeWireHeadsOnStart)
            ArrangeAllSteps();

        totalWires = stepRoots.Sum(root => GetStepWires(root).Count);
        currentStepIndex = 0;
        visibleStepIndex = 0;
        highestUnlockedStepIndex = 0;
        completedWires = 0;
        LockSystem();
        RestoreProgressIfNeeded();
        if (visibleStepIndex == HmiStepIndex && systemUnlocked)
        {
            ShowAllCompletedWires();
            OpenHmiScene();
        }
        else
        {
            ShowOnlyStep(visibleStepIndex);
        }

        UpdateStepNavigationBar();
        UpdateGuideReturnButton();
        UpdatePracticalActionButtons();

        Debug.Log($"[Circuit] Bat dau Buoc 1: {GetStepWires(stepRoots[0]).Count} day. Tong cong {totalWires} day.");
        EvaluateCircuit();
    }

    private void ApplyNewServoBoardLayout()
    {
        sceneAuthoredWiringBoard = FindFirstObjectByType<SceneAuthoredWiringBoard>(
            FindObjectsInactive.Include);
        if (sceneAuthoredWiringBoard != null && sceneAuthoredWiringBoard.boardRenderer != null)
        {
            ApplySceneAuthoredServoBoardLayout();
            return;
        }

        Texture2D boardTexture = Resources.Load<Texture2D>(NewBoardTextureResource);
        GameObject boardObject = GameObject.Find("Board");
        Renderer boardRenderer = boardObject != null ? boardObject.GetComponent<Renderer>() : null;
        Camera mainCamera = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        if (boardTexture == null || boardRenderer == null || mainCamera == null)
        {
            Debug.LogWarning("[Circuit] Khong the tao bang noi day moi: thieu texture, Board hoac camera.");
            return;
        }

        Bounds boardBounds = boardRenderer.bounds;
        Vector3 center = boardBounds.center;
        Vector3 right = mainCamera.transform.right.normalized;
        Vector3 up = mainCamera.transform.up.normalized;
        Vector3 surfaceNormal = -mainCamera.transform.forward.normalized;
        float availableWidth = ProjectedBoundsSize(boardBounds, right);
        float availableHeight = ProjectedBoundsSize(boardBounds, up);
        float textureAspect = boardTexture.width / (float)boardTexture.height;
        float width = availableWidth;
        float height = width / textureAspect;
        if (height > availableHeight)
        {
            height = availableHeight;
            width = height * textureAspect;
        }

        // Leave a clean margin and lower the board slightly so the navigation
        // bar never clips the faculty/title line at the top.
        width *= 0.92f;
        height *= 0.92f;
        Vector3 layoutCenter = center -
            up * (availableHeight * 0.07f) +
            surfaceNormal * 0.025f;
        TryFitBoardInsideModelPanel(
            mainCamera,
            center,
            textureAspect,
            ref layoutCenter,
            ref width,
            ref height);

        GameObject existingSurfaceObject = GameObject.Find("NewServoWiringBoardSurface");
        Transform existingSurface = existingSurfaceObject != null ? existingSurfaceObject.transform : null;
        GameObject surface;
        if (existingSurface != null)
        {
            surface = existingSurface.gameObject;
        }
        else
        {
            surface = GameObject.CreatePrimitive(PrimitiveType.Quad);
            surface.name = "NewServoWiringBoardSurface";
            Collider surfaceCollider = surface.GetComponent<Collider>();
            if (surfaceCollider != null)
                Destroy(surfaceCollider);
        }

        surface.transform.SetParent(null, true);
        // Keep a visible depth gap from every legacy board plane. A tiny
        // coplanar offset still produced large triangular z-fighting artifacts
        // on some GPUs/camera angles.
        surface.transform.position = layoutCenter;
        // Unity's built-in Quad faces local -Z.  Point -Z toward the camera so
        // the uploaded board stays upright and parallel to the camera plane.
        surface.transform.rotation = mainCamera.transform.rotation;
        surface.transform.localScale = new Vector3(width, height, 1f);
        newBoardSurface = surface;

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture");
        if (shader == null)
        {
            Debug.LogWarning("[Circuit] Khong tim thay shader de hien bang noi day moi.");
            return;
        }

        newBoardMaterial = new Material(shader) { name = "Runtime_NewServoWiringBoard" };
        if (newBoardMaterial.HasProperty("_BaseMap"))
            newBoardMaterial.SetTexture("_BaseMap", boardTexture);
        if (newBoardMaterial.HasProperty("_MainTex"))
            newBoardMaterial.SetTexture("_MainTex", boardTexture);
        if (newBoardMaterial.HasProperty("_BaseColor"))
            newBoardMaterial.SetColor("_BaseColor", Color.white);
        if (newBoardMaterial.HasProperty("_Color"))
            newBoardMaterial.SetColor("_Color", Color.white);
        if (newBoardMaterial.HasProperty("_Cull"))
            newBoardMaterial.SetFloat("_Cull", 0f);

        MeshRenderer surfaceRenderer = surface.GetComponent<MeshRenderer>();
        surfaceRenderer.sharedMaterial = newBoardMaterial;
        HideLegacyBoardModels(boardObject.transform.root, surfaceRenderer);
        HideLegacyBoardOverlays();

        Dictionary<string, Vector2> socketPixels = new Dictionary<string, Vector2>(StringComparer.OrdinalIgnoreCase)
        {
            { "24VDC", new Vector2(116f, 228f) },
            { "GND_24V", new Vector2(246f, 228f) },
            { "5VDC", new Vector2(396f, 228f) },
            { "GND_5V", new Vector2(523f, 228f) },
            { "X4", new Vector2(137f, 410.5f) },
            { "X3", new Vector2(137f, 473.5f) },
            { "X2", new Vector2(137f, 537.5f) },
            { "X1", new Vector2(137f, 600.5f) },
            { "X0", new Vector2(137f, 665.5f) },
            { "SS", new Vector2(137f, 730.5f) },
            { "Y4", new Vector2(409f, 418.5f) },
            { "Y3", new Vector2(409f, 486f) },
            { "Y2", new Vector2(408.5f, 554f) },
            { "Y1", new Vector2(408.65f, 624.13f) },
            { "Y0", new Vector2(408.51f, 689.15f) },
            { "+V4", new Vector2(537.5f, 427f) },
            { "+V3", new Vector2(537.5f, 502f) },
            { "+V2", new Vector2(537.5f, 578.5f) },
            { "+V1", new Vector2(539.2f, 656.6f) },
            { "+V0", new Vector2(538.6f, 731.8f) },
            { "Pin11", new Vector2(678f, 338f) },
            { "Pin12", new Vector2(678f, 400f) },
            { "Pin9", new Vector2(678f, 460f) },
            { "Pin10", new Vector2(678f, 524.5f) },
            { "Pin15", new Vector2(678f, 611f) },
            { "Pin16", new Vector2(678f, 672f) },
            { "Pin13", new Vector2(678.85f, 724.9f) },
            { "Pin14", new Vector2(678.75f, 782.2f) },
            { "oA", new Vector2(863.5f, 377f) },
            { "oB", new Vector2(865.5f, 458.5f) },
            { "oC", new Vector2(865.5f, 535f) },
            { "Motor_A", new Vector2(1071.3f, 562.1f) },
            { "Motor_B", new Vector2(1070.5f, 619.5f) },
            { "Motor_C", new Vector2(1071f, 676.7f) },
            { "Enc_A", new Vector2(1130f, 802f) },
            { "Enc_B", new Vector2(1130.5f, 885.5f) }
        };

        foreach (SocketPoint socket in FindObjectsByType<SocketPoint>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (socket == null || !socketPixels.TryGetValue(socket.socketID, out Vector2 pixel))
                continue;

            SavedSocketPose socketPose = GetOrCreateSocketPose(socket);
            float horizontal = pixel.x / boardTexture.width - 0.5f;
            float vertical = 0.5f - pixel.y / boardTexture.height;
            socket.transform.position = surface.transform.TransformPoint(
                new Vector3(horizontal, vertical, 0f)) + surfaceNormal * 0.01f;
            socket.transform.rotation = surface.transform.rotation;
            socketPose.WiringPosition = socket.transform.position;
            socketPose.WiringRotation = socket.transform.rotation;
        }

        CreateNewSocketVisuals(mainCamera);
        Debug.Log($"[Circuit] Da thay bang moi va can lai {socketPixels.Count} vi tri socket.");
    }

    private void ApplySceneAuthoredServoBoardLayout()
    {
        newBoardSurface = sceneAuthoredWiringBoard.boardRenderer.gameObject;
        newSocketVisualRoot = sceneAuthoredWiringBoard.jackVisualRoot;

        EnsureNonInteractiveSocketObstacles();
        FitSceneAuthoredBoardToWorkspace();

        GameObject legacyBoard = GameObject.Find("Board");
        if (legacyBoard != null)
            HideLegacyBoardModels(legacyBoard.transform.root, sceneAuthoredWiringBoard.boardRenderer);
        HideLegacyBoardOverlays();

        foreach (SocketPoint socket in sceneAuthoredWiringBoard.sockets)
        {
            if (socket == null || !sceneAuthoredWiringBoard.TryGetPoses(
                    socket,
                    out Vector3 operationPosition,
                    out Quaternion operationRotation,
                    out Vector3 wiringPosition,
                    out Quaternion wiringRotation))
                continue;

            savedSocketPoses.Add(new SavedSocketPose
            {
                Socket = socket,
                OriginalPosition = operationPosition,
                OriginalRotation = operationRotation,
                WiringPosition = wiringPosition,
                WiringRotation = wiringRotation
            });
            socket.transform.SetPositionAndRotation(wiringPosition, wiringRotation);
        }

        newBoardSurface.SetActive(true);
        if (newSocketVisualRoot != null)
            newSocketVisualRoot.SetActive(true);
        Debug.Log($"[Circuit] Su dung bang noi day 2D da duoc cau hinh trong scene ({sceneAuthoredWiringBoard.sockets.Count} socket).");
    }

    private void EnsureNonInteractiveSocketObstacles()
    {
        if (newBoardSurface == null)
            return;
        if (newBoardSurface.GetComponentsInChildren<WireRoutingObstacle>(true).Length > 0)
            return;

        Camera mainCamera = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        if (mainCamera == null)
            return;
        Bounds bounds = sceneAuthoredWiringBoard.boardRenderer.bounds;
        Vector3 right = mainCamera.transform.right.normalized;
        Vector3 up = mainCamera.transform.up.normalized;
        Vector3 normal = -mainCamera.transform.forward.normalized;
        float width = ProjectedBoundsSize(bounds, right);
        float height = ProjectedBoundsSize(bounds, up);
        Dictionary<string, Vector2> normalizedPositions = new Dictionary<string, Vector2>
        {
            { "X2", new Vector2(137f / 1448f - 0.5f, 0.5f - 537.5f / 1086f) },
            { "Y2", new Vector2(408.5f / 1448f - 0.5f, 0.5f - 554f / 1086f) },
            { "Y3", new Vector2(409f / 1448f - 0.5f, 0.5f - 486f / 1086f) },
            { "Y4", new Vector2(409f / 1448f - 0.5f, 0.5f - 418.5f / 1086f) },
            { "+V2", new Vector2(537.5f / 1448f - 0.5f, 0.5f - 578.5f / 1086f) },
            { "+V3", new Vector2(537.5f / 1448f - 0.5f, 0.5f - 502f / 1086f) },
            { "+V4", new Vector2(537.5f / 1448f - 0.5f, 0.5f - 427f / 1086f) },
            { "Pin16", new Vector2(678f / 1448f - 0.5f, 0.5f - 672f / 1086f) }
        };

        GameObject root = new GameObject("NonInteractiveSocketObstacles_Runtime");
        root.transform.SetParent(newBoardSurface.transform, false);
        foreach (KeyValuePair<string, Vector2> entry in normalizedPositions)
        {
            GameObject obstacle = new GameObject("AvoidSocket_" + entry.Key);
            obstacle.transform.SetParent(root.transform, true);
            obstacle.transform.position = bounds.center +
                right * (entry.Value.x * width) +
                up * (entry.Value.y * height) +
                normal * 0.012f;
            obstacle.AddComponent<WireRoutingObstacle>();
        }
    }

    private void FitSceneAuthoredBoardToWorkspace()
    {
        Camera mainCamera = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        Transform surface = sceneAuthoredWiringBoard.boardRenderer.transform;
        if (mainCamera == null || surface == null)
            return;

        Vector3 right = mainCamera.transform.right.normalized;
        Vector3 up = mainCamera.transform.up.normalized;
        Vector3 normal = -mainCamera.transform.forward.normalized;
        Bounds oldBounds = sceneAuthoredWiringBoard.boardRenderer.bounds;
        Vector3 oldCenter = oldBounds.center;
        float oldWidth = ProjectedBoundsSize(oldBounds, right);
        float oldHeight = ProjectedBoundsSize(oldBounds, up);
        if (oldWidth <= 0.000001f || oldHeight <= 0.000001f)
            return;

        float textureAspect = oldWidth / oldHeight;
        Material material = sceneAuthoredWiringBoard.boardRenderer.sharedMaterial;
        Texture texture = material != null
            ? (material.HasProperty("_BaseMap") ? material.GetTexture("_BaseMap") : material.mainTexture)
            : null;
        if (texture != null && texture.height > 0)
            textureAspect = texture.width / (float)texture.height;

        Vector3 newCenter = oldCenter;
        float newWidth = oldWidth;
        float newHeight = oldHeight;
        if (!TryFitBoardInsideModelPanel(
                mainCamera,
                oldCenter,
                textureAspect,
                ref newCenter,
                ref newWidth,
                ref newHeight))
            return;

        float scaleX = newWidth / oldWidth;
        float scaleY = newHeight / oldHeight;
        surface.position = newCenter;
        surface.localScale = new Vector3(
            surface.localScale.x * scaleX,
            surface.localScale.y * scaleY,
            surface.localScale.z);

        for (int i = 0; i < sceneAuthoredWiringBoard.sockets.Count; i++)
        {
            SocketPoint socket = sceneAuthoredWiringBoard.sockets[i];
            if (socket == null || i >= sceneAuthoredWiringBoard.wiringPositions.Count)
                continue;

            Vector3 authoredPosition = sceneAuthoredWiringBoard.wiringPositions[i];
            float normalizedX = Vector3.Dot(authoredPosition - oldCenter, right) / oldWidth;
            float normalizedY = Vector3.Dot(authoredPosition - oldCenter, up) / oldHeight;
            bool hasExactMotorPixel = false;
            if (texture != null && texture.width > 0 && texture.height > 0 &&
                TryGetScreenCalibratedSocketPixel(socket.socketID, out Vector2 calibratedPixel))
            {
                normalizedX = calibratedPixel.x / texture.width - 0.5f;
                normalizedY = 0.5f - calibratedPixel.y / texture.height;
                hasExactMotorPixel = true;
            }
            Vector3 fittedPosition = hasExactMotorPixel
                ? surface.TransformPoint(new Vector3(normalizedX, normalizedY, 0f)) + normal * 0.01f
                : newCenter +
                  right * (normalizedX * newWidth) +
                  up * (normalizedY * newHeight) +
                  normal * 0.01f;
            sceneAuthoredWiringBoard.wiringPositions[i] = fittedPosition;
            socket.transform.SetPositionAndRotation(fittedPosition, surface.rotation);

            if (newSocketVisualRoot == null)
                continue;
            Transform jack = newSocketVisualRoot.transform.Cast<Transform>()
                .FirstOrDefault(candidate => candidate.name.StartsWith(
                    $"Jack_{socket.socketID}_",
                    StringComparison.OrdinalIgnoreCase));
            if (jack == null)
                continue;
            jack.position = fittedPosition;
            jack.rotation = Quaternion.LookRotation(
                (mainCamera.transform.position - fittedPosition).normalized,
                mainCamera.transform.up);
            if (TryGetRendererBounds(jack.gameObject, out Bounds jackBounds))
            {
                float currentDiameter = Mathf.Max(
                    ProjectedBoundsSize(jackBounds, right),
                    ProjectedBoundsSize(jackBounds, up));
                float targetDiameter = ScreenPixelsToWorldSize(
                    mainCamera,
                    fittedPosition,
                    SceneAuthoredJackDiameterPixels);
                if (currentDiameter > 0.000001f && targetDiameter > 0f)
                    jack.localScale *= targetDiameter / currentDiameter;
            }

            CenterJackVisual(jack, fittedPosition, mainCamera);
        }
    }

    private void CreateNewSocketVisuals(Camera mainCamera)
    {
        if (mainCamera == null)
            return;

        if (newSocketVisualRoot != null)
            Destroy(newSocketVisualRoot);

        newSocketVisualRoot = new GameObject("NewWiringSocketVisuals");
        int createdCount = 0;
        HashSet<string> missingResources = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (SocketPoint socket in FindObjectsByType<SocketPoint>(
                     FindObjectsInactive.Include,
                     FindObjectsSortMode.None))
        {
            if (socket == null || string.IsNullOrWhiteSpace(socket.socketID))
                continue;

            string colorName = GetJackColorName(socket);
            string resourcePath = NewWiringResourceRoot + colorName;
            GameObject jackPrefab = Resources.Load<GameObject>(resourcePath);
            if (jackPrefab == null)
            {
                missingResources.Add(resourcePath);
                continue;
            }

            GameObject visual = Instantiate(jackPrefab, newSocketVisualRoot.transform, false);
            visual.name = $"Jack_{socket.socketID}_{colorName}";
            visual.transform.position = socket.transform.position;
            // Point local +Z at the perspective camera so the jack's depth
            // remains concentric instead of projecting sideways.
            visual.transform.rotation = Quaternion.LookRotation(
                (mainCamera.transform.position - socket.transform.position).normalized,
                mainCamera.transform.up);
            visual.transform.localScale = Vector3.one;

            if (TryGetRendererBounds(visual, out Bounds bounds))
            {
                float currentDiameter = Mathf.Max(
                    ProjectedBoundsSize(bounds, mainCamera.transform.right),
                    ProjectedBoundsSize(bounds, mainCamera.transform.up));
                float targetDiameter = ScreenPixelsToWorldSize(
                    mainCamera,
                    socket.transform.position,
                    NewSocketDiameterPixels);
                if (currentDiameter > 0.000001f && targetDiameter > 0f)
                    visual.transform.localScale *= targetDiameter / currentDiameter;
            }


            CenterJackVisual(
                visual.transform,
                socket.transform.position,
                mainCamera);

            foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                renderer.enabled = true;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }

            createdCount++;
        }

        foreach (string missingResource in missingResources)
            Debug.LogWarning($"[Circuit] Khong tim thay model giac moi Resources/{missingResource}.");

        Debug.Log($"[Circuit] Da nhan ban {createdCount} giac moi cho bang noi day.");
    }

    private static string GetJackColorName(SocketPoint socket)
    {
        switch (socket.acceptColor)
        {
            case WireColor.Red: return "Red";
            case WireColor.Black: return "Black";
            case WireColor.Yellow: return "Yellow";
            case WireColor.Green: return "Green";
            case WireColor.Blue: return "Blue";
        }

        string id = socket.socketID ?? string.Empty;
        if (id.IndexOf("GND", StringComparison.OrdinalIgnoreCase) >= 0 ||
            string.Equals(id, "Pin10", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(id, "Pin12", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(id, "Pin14", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(id, "oA", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(id, "Motor_A", StringComparison.OrdinalIgnoreCase))
        {
            return "Black";
        }

        if (string.Equals(id, "24VDC", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(id, "5VDC", StringComparison.OrdinalIgnoreCase) ||
            id.StartsWith("+V", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(id, "oB", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(id, "Motor_B", StringComparison.OrdinalIgnoreCase))
        {
            return "Red";
        }

        return "Yellow";
    }

    private static float ScreenPixelsToWorldSize(Camera camera, Vector3 worldPosition, float pixels)
    {
        Vector3 screen = camera.WorldToScreenPoint(worldPosition);
        if (screen.z <= camera.nearClipPlane)
            return 0f;

        Vector3 center = camera.ScreenToWorldPoint(screen);
        Vector3 edge = camera.ScreenToWorldPoint(
            new Vector3(screen.x + pixels, screen.y, screen.z));
        return Vector3.Distance(center, edge);
    }

    private void CreateMotorSocketLabels(Camera camera)
    {
        if (camera == null || newSocketVisualRoot == null)
            return;

        if (motorSocketLabelRoot != null)
            Destroy(motorSocketLabelRoot);

        motorSocketLabels.Clear();
        motorSocketLabelRoot = new GameObject(
            "MotorSocketLabels",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler));
        motorSocketLabelRoot.transform.SetParent(transform, false);

        Canvas canvas = motorSocketLabelRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 4700;

        CanvasScaler scaler = motorSocketLabelRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        string[] socketIds = { "Motor_A", "Motor_B", "Motor_C" };
        foreach (string socketId in socketIds)
        {
            SocketPoint socket = FindObjectsByType<SocketPoint>(
                    FindObjectsInactive.Include,
                    FindObjectsSortMode.None)
                .FirstOrDefault(candidate =>
                    candidate != null &&
                    string.Equals(candidate.socketID, socketId, StringComparison.OrdinalIgnoreCase));
            if (socket == null)
                continue;

            GameObject labelBackgroundObject = new GameObject(
                "Label_" + socketId,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            labelBackgroundObject.transform.SetParent(motorSocketLabelRoot.transform, false);

            RectTransform backgroundRect = labelBackgroundObject.GetComponent<RectTransform>();
            backgroundRect.anchorMin = new Vector2(0.5f, 0.5f);
            backgroundRect.anchorMax = new Vector2(0.5f, 0.5f);
            backgroundRect.pivot = new Vector2(0f, 0.5f);
            backgroundRect.sizeDelta = new Vector2(84f, 25f);

            Image background = labelBackgroundObject.GetComponent<Image>();
            background.color = new Color32(255, 255, 255, 248);
            background.sprite = GetSocketLabelBackgroundSprite();
            background.type = Image.Type.Sliced;
            background.raycastTarget = false;

            GameObject labelObject = new GameObject(
                "Text",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(labelBackgroundObject.transform, false);
            TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
            label.text = socketId;
            label.fontSize = 16f;
            label.fontStyle = FontStyles.Bold;
            label.fontWeight = FontWeight.Black;
            label.alignment = TextAlignmentOptions.Center;
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Overflow;
            label.color = GetMotorSocketLabelColor(socket.acceptColor);
            label.outlineColor = new Color32(255, 255, 255, 210);
            label.outlineWidth = 0.14f;
            label.margin = Vector4.zero;
            label.raycastTarget = false;

            Vector2 preferredTextSize = label.GetPreferredValues(label.text);
            backgroundRect.sizeDelta = new Vector2(
                Mathf.Ceil(preferredTextSize.x) + 10f,
                Mathf.Ceil(preferredTextSize.y) + 4f);

            RectTransform textRect = label.rectTransform;
            StretchRect(textRect);
            motorSocketLabels.Add(new MotorSocketLabelBinding
            {
                Socket = socket,
                Rect = backgroundRect,
                ScreenOffset = new Vector2(14f, 0f)
            });
        }

        SocketPoint ground5VSocket = FindObjectsByType<SocketPoint>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None)
            .FirstOrDefault(candidate =>
                candidate != null &&
                string.Equals(candidate.socketID, "GND_5V", StringComparison.OrdinalIgnoreCase));
        if (ground5VSocket != null)
        {
            GameObject labelObject = new GameObject(
                "Label_GND_5V",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            labelObject.transform.SetParent(motorSocketLabelRoot.transform, false);

            TextMeshProUGUI label = labelObject.GetComponent<TextMeshProUGUI>();
            label.text = "GND_5V";
            // Match the large red "5VDC" heading baked into the board artwork.
            label.fontSize = 24f;
            label.fontStyle = FontStyles.Bold;
            label.fontWeight = FontWeight.Black;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.enableWordWrapping = false;
            label.overflowMode = TextOverflowModes.Overflow;
            label.color = Color.black;
            label.outlineColor = new Color32(255, 255, 255, 220);
            label.outlineWidth = 0.1f;
            label.raycastTarget = false;

            RectTransform rect = label.rectTransform;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.sizeDelta = new Vector2(150f, 34f);
            motorSocketLabels.Add(new MotorSocketLabelBinding
            {
                Socket = ground5VSocket,
                Rect = rect,
                ScreenOffset = new Vector2(19f, 24f)
            });
        }

        UpdateMotorSocketLabelPositions();
    }

    private static Color GetMotorSocketLabelColor(WireColor wireColor)
    {
        switch (wireColor)
        {
            case WireColor.Red:
                return new Color(1f, 0.018f, 0.035f, 1f);
            case WireColor.Yellow:
                return new Color32(180, 83, 9, 255);
            case WireColor.Black:
                return new Color(0.075f, 0.085f, 0.11f, 1f);
            case WireColor.Green:
                return new Color(0.015f, 0.9f, 0.12f, 1f);
            case WireColor.Blue:
                return new Color(0.015f, 0.38f, 1f, 1f);
            default:
                return new Color32(24, 52, 94, 255);
        }
    }

    private void UpdateMotorSocketLabelPositions()
    {
        if (motorSocketLabelRoot == null)
            return;

        bool boardVisible = newSocketVisualRoot != null &&
            newSocketVisualRoot.activeInHierarchy &&
            (newBoardSurface == null || newBoardSurface.activeInHierarchy);
        if (motorSocketLabelRoot.activeSelf != boardVisible)
            motorSocketLabelRoot.SetActive(boardVisible);
        if (!boardVisible)
            return;

        Camera camera = Camera.main;
        RectTransform canvasRect = motorSocketLabelRoot.transform as RectTransform;
        if (camera == null || canvasRect == null)
            return;

        foreach (MotorSocketLabelBinding binding in motorSocketLabels)
        {
            if (binding.Socket == null || binding.Rect == null)
                continue;

            Vector3 screen = camera.WorldToScreenPoint(binding.Socket.transform.position);
            if (screen.z <= camera.nearClipPlane)
            {
                binding.Rect.gameObject.SetActive(false);
                continue;
            }

            binding.Rect.gameObject.SetActive(true);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    canvasRect,
                    screen,
                    null,
                    out Vector2 canvasPoint))
            {
                binding.Rect.anchoredPosition = canvasPoint + binding.ScreenOffset;
            }
        }
    }

    private static bool TryGetRendererBounds(GameObject root, out Bounds bounds)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            bounds = default;
            return false;
        }

        bounds = default;
        bool initialized = false;
        foreach (Renderer renderer in renderers)
        {
            Bounds local = renderer.localBounds;
            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 corner = local.center + Vector3.Scale(
                    local.extents,
                    new Vector3(x, y, z));
                Vector3 worldCorner = renderer.transform.TransformPoint(corner);
                if (!initialized)
                {
                    bounds = new Bounds(worldCorner, Vector3.zero);
                    initialized = true;
                }
                else
                {
                    bounds.Encapsulate(worldCorner);
                }
            }
        }

        return initialized;
    }

    private static void CenterJackVisual(
        Transform jack,
        Vector3 socketPosition,
        Camera camera)
    {
        if (jack == null || camera == null ||
            !TryGetRendererBounds(jack.gameObject, out Bounds bounds))
            return;

        Vector3 socketScreen = camera.WorldToScreenPoint(socketPosition);
        Vector3 visualScreen = camera.WorldToScreenPoint(bounds.center);
        Vector3 alignedCenter = camera.ScreenToWorldPoint(
            new Vector3(socketScreen.x, socketScreen.y, visualScreen.z));
        jack.position += alignedCenter - bounds.center;
    }

    private static bool TryGetScreenCalibratedSocketPixel(string socketId, out Vector2 pixel)
    {
        switch (socketId)
        {
            // Screen-calibrated coordinates for the angled perspective board.
            case "24VDC": pixel = new Vector2(121.86f, 234.59f); return true;
            case "GND_24V": pixel = new Vector2(249.03f, 234.59f); return true;
            case "5VDC": pixel = new Vector2(395.73f, 234.59f); return true;
            case "GND_5V": pixel = new Vector2(520.04f, 234.59f); return true;
            case "X4": pixel = new Vector2(142.39f, 413.17f); return true;
            case "X3": pixel = new Vector2(142.43f, 474.81f); return true;
            case "X2": pixel = new Vector2(142.32f, 537.44f); return true;
            case "X1": pixel = new Vector2(142.36f, 599.08f); return true;
            case "X0": pixel = new Vector2(142.38f, 662.69f); return true;
            case "SS": pixel = new Vector2(142.40f, 726.29f); return true;
            case "Pin11": pixel = new Vector2(671.75f, 342.22f); return true;
            case "Pin12": pixel = new Vector2(671.69f, 402.89f); return true;
            case "Pin9": pixel = new Vector2(671.77f, 461.60f); return true;
            case "Pin10": pixel = new Vector2(671.79f, 524.72f); return true;
            case "Pin15": pixel = new Vector2(671.74f, 609.36f); return true;
            case "Pin16": pixel = new Vector2(671.79f, 669.05f); return true;
            case "Pin13": pixel = new Vector2(672.61f, 720.81f); return true;
            case "Pin14": pixel = new Vector2(672.50f, 776.88f); return true;
            case "+V1": pixel = new Vector2(535.87f, 653.98f); return true;
            case "+V0": pixel = new Vector2(535.25f, 727.56f); return true;
            case "Y1": pixel = new Vector2(408.20f, 622.20f); return true;
            case "Y0": pixel = new Vector2(408.02f, 685.83f); return true;
            case "Motor_A": pixel = new Vector2(1071.3f, 562.1f); return true;
            case "Motor_B": pixel = new Vector2(1070.5f, 619.5f); return true;
            case "Motor_C": pixel = new Vector2(1071f, 676.7f); return true;
            case "oA": pixel = new Vector2(853.18f, 380.39f); return true;
            case "oB": pixel = new Vector2(855.26f, 460.13f); return true;
            case "oC": pixel = new Vector2(855.23f, 534.99f); return true;
            case "Enc_A": pixel = new Vector2(1114.05f, 796.25f); return true;
            case "Enc_B": pixel = new Vector2(1114.45f, 877.96f); return true;
            default: pixel = default; return false;
        }
    }

    private bool TryFitBoardInsideModelPanel(
        Camera mainCamera,
        Vector3 fallbackBoardCenter,
        float textureAspect,
        ref Vector3 boardCenter,
        ref float boardWidth,
        ref float boardHeight)
    {
        if (practicalWorkspaceRoot == null || mainCamera == null)
            return false;

        RectTransform modelPanel = practicalWorkspaceRoot.transform.Find("ModelPanel") as RectTransform;
        if (modelPanel == null)
            return false;

        Canvas.ForceUpdateCanvases();
        Vector3[] panelCorners = new Vector3[4];
        modelPanel.GetWorldCorners(panelCorners);
        Vector2 bottomLeft = RectTransformUtility.WorldToScreenPoint(mainCamera, panelCorners[0]);
        Vector2 topRight = RectTransformUtility.WorldToScreenPoint(mainCamera, panelCorners[2]);
        float panelWidth = Mathf.Abs(topRight.x - bottomLeft.x);
        float panelHeight = Mathf.Abs(topRight.y - bottomLeft.y);
        if (panelWidth < 1f || panelHeight < 1f)
            return false;

        const float panelFill = 0.96f;
        float targetPixelWidth = panelWidth * panelFill;
        float targetPixelHeight = panelHeight * panelFill;
        if (targetPixelWidth / targetPixelHeight > textureAspect)
            targetPixelWidth = targetPixelHeight * textureAspect;
        else
            targetPixelHeight = targetPixelWidth / textureAspect;

        Vector2 panelCenter = (bottomLeft + topRight) * 0.5f;
        float boardDepth = mainCamera.WorldToScreenPoint(fallbackBoardCenter).z - 0.025f;
        if (boardDepth <= mainCamera.nearClipPlane)
            return false;

        Vector3 centerWorld = mainCamera.ScreenToWorldPoint(
            new Vector3(panelCenter.x, panelCenter.y, boardDepth));
        Vector3 leftWorld = mainCamera.ScreenToWorldPoint(
            new Vector3(panelCenter.x - targetPixelWidth * 0.5f, panelCenter.y, boardDepth));
        Vector3 rightWorld = mainCamera.ScreenToWorldPoint(
            new Vector3(panelCenter.x + targetPixelWidth * 0.5f, panelCenter.y, boardDepth));
        Vector3 bottomWorld = mainCamera.ScreenToWorldPoint(
            new Vector3(panelCenter.x, panelCenter.y - targetPixelHeight * 0.5f, boardDepth));
        Vector3 topWorld = mainCamera.ScreenToWorldPoint(
            new Vector3(panelCenter.x, panelCenter.y + targetPixelHeight * 0.5f, boardDepth));

        boardCenter = centerWorld;
        boardWidth = Vector3.Distance(leftWorld, rightWorld);
        boardHeight = Vector3.Distance(bottomWorld, topWorld);
        return true;
    }

    private void HideLegacyBoardModels(
        Transform modelRoot,
        Renderer surfaceRenderer)
    {
        foreach (Renderer renderer in modelRoot.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer == null || renderer == surfaceRenderer)
                continue;

            RememberLegacyRenderer(renderer);
            // The new board texture already contains the PLC, HMI, driver,
            // motor and encoder.  Disable every old model renderer so none of
            // those meshes can cover or z-fight with the replacement surface.
            renderer.enabled = false;
        }
    }

    private void HideLegacyBoardOverlays()
    {
        string[] legacyRootNames =
        {
            "bd-Photoroom",
            "bhd (1)",
            "HMI_Runtime_Canvas"
        };

        foreach (Transform candidate in FindObjectsByType<Transform>(
                     FindObjectsInactive.Include,
                     FindObjectsSortMode.None))
        {
            if (candidate == null || candidate.parent != null ||
                !legacyRootNames.Contains(candidate.name))
                continue;

            foreach (Renderer renderer in candidate.GetComponentsInChildren<Renderer>(true))
            {
                RememberLegacyRenderer(renderer);
                renderer.enabled = false;
            }

            if (candidate.name == "HMI_Runtime_Canvas")
                candidate.gameObject.SetActive(false);
        }
    }

    private void RememberLegacyRenderer(Renderer renderer)
    {
        if (renderer == null || legacyRendererStates.Any(state => state.Renderer == renderer))
            return;

        legacyRendererStates.Add(new SavedRendererVisibility
        {
            Renderer = renderer,
            WasEnabled = renderer.enabled
        });
    }

    private SavedSocketPose GetOrCreateSocketPose(SocketPoint socket)
    {
        SavedSocketPose existing = savedSocketPoses.FirstOrDefault(state => state.Socket == socket);
        if (existing != null)
            return existing;

        SavedSocketPose created = new SavedSocketPose
        {
            Socket = socket,
            OriginalPosition = socket.transform.position,
            OriginalRotation = socket.transform.rotation,
            WiringPosition = socket.transform.position,
            WiringRotation = socket.transform.rotation
        };
        savedSocketPoses.Add(created);
        return created;
    }

    private void SetOriginalOperationScreenVisible(bool visible)
    {
        if (newBoardSurface != null)
            newBoardSurface.SetActive(!visible);
        if (newSocketVisualRoot != null)
            newSocketVisualRoot.SetActive(!visible);

        foreach (SavedRendererVisibility state in legacyRendererStates)
        {
            if (state.Renderer != null)
                state.Renderer.enabled = visible ? state.WasEnabled : false;
        }

        foreach (SavedSocketPose state in savedSocketPoses)
        {
            if (state.Socket == null)
                continue;

            state.Socket.transform.SetPositionAndRotation(
                visible ? state.OriginalPosition : state.WiringPosition,
                visible ? state.OriginalRotation : state.WiringRotation);
        }

        if (visible)
        {
            foreach (GameObject replacementWire in replacementWireInstances.Values)
            {
                if (replacementWire != null)
                    replacementWire.SetActive(false);
            }
        }
    }

    private static float ProjectedBoundsSize(Bounds bounds, Vector3 axis)
    {
        Vector3 size = bounds.size;
        return Mathf.Abs(axis.x) * size.x + Mathf.Abs(axis.y) * size.y + Mathf.Abs(axis.z) * size.z;
    }

    private void OnDestroy()
    {
        if (newBoardMaterial != null && sceneAuthoredWiringBoard == null)
            Destroy(newBoardMaterial);
        if (newBoardSurface != null && sceneAuthoredWiringBoard == null)
            Destroy(newBoardSurface);
        if (newSocketVisualRoot != null && sceneAuthoredWiringBoard == null)
            Destroy(newSocketVisualRoot);
    }

    private void EnsureResponsiveCameraFraming()
    {
        if (!preserveWideCameraFraming)
            return;

        Camera mainCamera = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        if (mainCamera == null)
        {
            Debug.LogWarning("[Circuit] Khong tim thay camera de chong crop ngang.");
            return;
        }

        ResponsiveCameraFraming framing = mainCamera.GetComponent<ResponsiveCameraFraming>();
        if (framing == null)
            framing = mainCamera.gameObject.AddComponent<ResponsiveCameraFraming>();

        framing.designAspect = createPracticalWorkspaceLayout
            ? 16f / 9f
            : cameraDesignAspect;
        framing.designVerticalFov = createPracticalWorkspaceLayout
            ? practicalCameraVerticalFov
            : cameraDesignVerticalFov;

        if (createPracticalWorkspaceLayout)
        {
            mainCamera.transform.position +=
                mainCamera.transform.right * practicalCameraOffset.x +
                mainCamera.transform.up * practicalCameraOffset.y;
        }

        framing.ApplyFraming();
    }

    private void EnsureBoardStepHeading()
    {
        if (createPracticalWorkspaceLayout)
        {
            BoardStepHeading existingHeading = FindFirstObjectByType<BoardStepHeading>(FindObjectsInactive.Include);
            if (existingHeading != null)
                existingHeading.gameObject.SetActive(false);
            return;
        }

        if (!createBoardStepHeading)
            return;

        boardStepHeading = FindFirstObjectByType<BoardStepHeading>(FindObjectsInactive.Include);
        if (boardStepHeading == null)
        {
            GameObject headingObject = new GameObject("BoardStepHeading");
            boardStepHeading = headingObject.AddComponent<BoardStepHeading>();
        }
    }

    public void OnWireConnectedCorrectly(WireBody wire)
    {
        EvaluateCircuit();
    }

    public void EvaluateCircuit()
    {
        if (!initialized || systemUnlocked || popupVisible ||
            currentStepIndex < 0 || currentStepIndex >= stepRoots.Count)
            return;

        List<WireBody> currentWires = GetStepWires(stepRoots[currentStepIndex]);
        foreach (WireBody wire in currentWires)
            wire.RefreshConnectionState();

        int correctInCurrentStep = currentWires.Count(wire => wire.isCorrect);
        completedWires = CountCompletedPreviousSteps() + correctInCurrentStep;

        Debug.Log($"[Circuit] Buoc {currentStepIndex + 1}: {correctInCurrentStep}/{currentWires.Count} day dung. Tong: {completedWires}/{totalWires}.");

        List<WireBody> wrongWires = currentWires
            .Where(wire => wire.isFullyConnected && !wire.isCorrect)
            .ToList();
        if (wrongWires.Count > 0)
        {
            ShowWrongWiresPopup(wrongWires);
            return;
        }

        bool allConnected = currentWires.Count > 0 && currentWires.All(wire => wire.isFullyConnected);
        if (!allConnected)
            return;

        ShowStepCompletedPopup();
    }

    private void HandleCompletionCheatCode()
    {
        if (!initialized || string.IsNullOrEmpty(Input.inputString))
            return;

        foreach (char inputChar in Input.inputString)
        {
            if (!char.IsDigit(inputChar))
                continue;

            cheatCodeBuffer += inputChar;
            if (cheatCodeBuffer.Length > CompletionCheatCode.Length)
                cheatCodeBuffer = cheatCodeBuffer.Substring(cheatCodeBuffer.Length - CompletionCheatCode.Length);

            if (cheatCodeBuffer == CompletionCheatCode)
            {
                CompleteAllWiringStepsWithCheat();
                cheatCodeBuffer = string.Empty;
                return;
            }
        }
    }

    private void CompleteAllWiringStepsWithCheat()
    {
        pendingStepCompletion = false;
        popupVisible = false;

        if (stepResultPopupRoot != null)
            stepResultPopupRoot.SetActive(false);

        Dictionary<string, SocketPoint> socketsById = FindSocketsById();
        int connectedWires = 0;

        foreach (GameObject stepRoot in stepRoots)
        {
            if (stepRoot == null)
                continue;

            foreach (WireBody wire in GetStepWires(stepRoot))
            {
                if (wire == null)
                    continue;

                RestorePlugConnection(wire.plugA, wire.correctSocketA, socketsById);
                RestorePlugConnection(wire.plugB, wire.correctSocketB, socketsById);
                wire.RefreshConnectionState();
                if (wire.isFullyConnected && wire.isCorrect)
                    connectedWires++;
            }
        }

        completedWires = connectedWires;
        if (connectedWires != totalWires)
        {
            Debug.LogError($"[Circuit] Cheat code: chỉ nối đúng {connectedWires}/{totalWires} dây; kiểm tra socket còn thiếu.");
            return;
        }

        currentStepIndex = stepRoots.Count;
        visibleStepIndex = HmiStepIndex;
        highestUnlockedStepIndex = HmiStepIndex;

        SaveWireConnections();
        ShowAllCompletedWires();
        UnlockSystem();
        UpdateStepNavigationBar();
        UpdateGuideReturnButton();

        Debug.Log("[Circuit] Cheat code 6394: da hoan thien 3 buoc noi day va mo Buoc 4.");
    }

    private void CompleteCurrentStep()
    {
        int completedStepNumber = currentStepIndex + 1;
        stepRoots[currentStepIndex].SetActive(false);
        if (currentStepIndex < guideRoots.Count && guideRoots[currentStepIndex] != null)
            guideRoots[currentStepIndex].SetActive(false);
        Debug.Log($"<color=green>✓ HOAN THANH BUOC {completedStepNumber}</color>");

        highestUnlockedStepIndex = Mathf.Min(completedStepNumber, HmiStepIndex);
        currentStepIndex++;
        if (currentStepIndex >= stepRoots.Count)
        {
            completedWires = totalWires;
            visibleStepIndex = HmiStepIndex;
            SaveWireConnections();
            ShowAllCompletedWires();
            UnlockSystem();
            UpdateStepNavigationBar();
            return;
        }

        visibleStepIndex = currentStepIndex;
        ShowOnlyStep(currentStepIndex);
        UpdateStepNavigationBar();
        Debug.Log($"[Circuit] Chuyen sang Buoc {currentStepIndex + 1}: {GetStepWires(stepRoots[currentStepIndex]).Count} day.");
    }

    private void ShowOnlyStep(int visibleStepIndex)
    {
        SetOriginalOperationScreenVisible(false);
        ClearSelectedSocket();
        for (int i = 0; i < stepRoots.Count; i++)
        {
            if (stepRoots[i] != null)
            {
                stepRoots[i].SetActive(i == visibleStepIndex);
                SetStepInteractionEnabled(
                    stepRoots[i],
                    i == currentStepIndex && currentStepIndex < stepRoots.Count && !systemUnlocked);
            }

            // The supplied board image is now the wiring reference.  Keeping
            // the legacy guide layer active would draw its lines and labels
            // over the new board.
            if (i < guideRoots.Count && guideRoots[i] != null)
                guideRoots[i].SetActive(false);
        }

        if (boardStepHeading != null)
            boardStepHeading.ShowStep(visibleStepIndex);

        UpdateStepSocketFocus(visibleStepIndex);
        UpdateGuideReturnButton();
        UpdatePracticalWorkspaceLayout();
        RefreshClickToConnectPresentation();
    }

    private void ShowAllCompletedWires()
    {
        foreach (GameObject stepRoot in stepRoots)
        {
            if (stepRoot == null)
                continue;

            stepRoot.SetActive(true);
            SetStepInteractionEnabled(stepRoot, false);
            HideStepPresentationObjects(stepRoot);
        }

        foreach (GameObject guideRoot in guideRoots)
        {
            if (guideRoot != null)
                guideRoot.SetActive(false);
        }

        if (boardStepHeading != null)
            boardStepHeading.Hide();

        ClearStepSocketFocus();
        UpdateGuideReturnButton();
        UpdatePracticalWorkspaceLayout();
        RefreshClickToConnectPresentation();

        Debug.Log("[Circuit] Da hien lai day ket noi cua ca ba buoc.");
    }

    private void UpdateStepSocketFocus(int stepIndex)
    {
        ClearStepSocketFocus();
        if (stepIndex < 0 || stepIndex >= stepRoots.Count)
            return;

        HashSet<string> socketIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (WireBody wire in GetStepWires(stepRoots[stepIndex]))
        {
            if (!string.IsNullOrWhiteSpace(wire.correctSocketA))
                socketIds.Add(wire.correctSocketA.Trim());
            if (!string.IsNullOrWhiteSpace(wire.correctSocketB))
                socketIds.Add(wire.correctSocketB.Trim());
        }

        if (socketIds.Count == 0)
            return;

        foreach (SocketPoint socket in Resources.FindObjectsOfTypeAll<SocketPoint>())
        {
            if (socket == null ||
                !socket.gameObject.scene.IsValid() ||
                string.IsNullOrWhiteSpace(socket.socketID) ||
                !socketIds.Contains(socket.socketID.Trim()))
            {
                continue;
            }

            socket.SetGuideFocus(true);
            focusedStepSockets.Add(socket);
        }
    }

    private void ClearStepSocketFocus()
    {
        foreach (SocketPoint socket in focusedStepSockets)
        {
            if (socket != null)
                socket.SetGuideFocus(false);
        }

        focusedStepSockets.Clear();
    }

    public void HandleSocketClicked(SocketPoint socket)
    {
        if (!connectBySocketClick || !initialized || socket == null || popupVisible || systemUnlocked ||
            currentStepIndex < 0 || currentStepIndex >= stepRoots.Count ||
            visibleStepIndex != currentStepIndex)
        {
            return;
        }

        List<WireBody> wires = GetStepWires(stepRoots[currentStepIndex]);
        if (selectedSocket == null)
        {
            if (!wires.Any(wire => !wire.isCorrect && WireUsesSocket(wire, socket.socketID)))
            {
                ShowClickInstruction(
                    $"\u0110\u1EA7u c\u1EAFm <b>{socket.socketID}</b> kh\u00F4ng thu\u1ED9c c\u1EB7p d\u00E2y \u0111ang ch\u1EDD.");
                return;
            }

            selectedSocket = socket;
            selectedSocket.SetClickSelection(true);
            ShowClickInstruction(
                $"\u0110\u00E3 ch\u1ECDn <b>{socket.socketID}</b>. H\u00E3y ch\u1ECDn \u0111\u1EA7u c\u1EAFm c\u00F2n l\u1EA1i.");
            return;
        }

        if (selectedSocket == socket)
        {
            ClearSelectedSocket();
            UpdatePracticalWorkspaceLayout();
            return;
        }

        SocketPoint firstSocket = selectedSocket;
        ClearSelectedSocket();
        WireBody matchingWire = wires.FirstOrDefault(wire =>
            !wire.isCorrect && PairMatchesWire(wire, firstSocket.socketID, socket.socketID));
        if (matchingWire == null)
        {
            ShowWrongSocketPairPopup(firstSocket, socket, wires);
            return;
        }

        ConnectWireToSockets(matchingWire, firstSocket, socket);
        RefreshClickToConnectPresentation();
        UpdatePracticalWorkspaceLayout();
        ShowClickInstruction(
            $"\u0110\u00E3 n\u1ED1i <b>{matchingWire.correctSocketA} - {matchingWire.correctSocketB}</b>.");
        EvaluateCircuit();
    }

    private void InitializeSocketClickMode()
    {
        foreach (GameObject stepRoot in stepRoots)
        {
            SetStepInteractionEnabled(stepRoot, false);
            foreach (WireBody wire in GetStepWires(stepRoot))
                SetLegacyWirePresentation(wire, false);
        }

        CreateReplacementWireInstances();
    }

    private void CreateReplacementWireInstances()
    {
        replacementWireInstances.Clear();
        Transform modelRoot = GameObject.Find("3D_Thay_Tien_1")?.transform;
        if (modelRoot == null)
        {
            Debug.LogWarning("[Circuit] Khong tim thay model root de gan day moi.");
            return;
        }

        foreach (GameObject stepRoot in stepRoots)
        {
            foreach (WireBody wire in GetStepWires(stepRoot))
            {
                int wireNumber = GetWireNumber(wire);
                // Build each connected cable from its live socket anchors so
                // both ends and its length follow the replacement board.
                CreateProceduralWireInstance(wireNumber, wire, modelRoot);
            }
        }
    }

    private GameObject GetConnectedWirePrefab(int wireNumber)
    {
        int index = wireNumber - 1;
        return connectedWirePrefabs != null && index >= 0 && index < connectedWirePrefabs.Length
            ? connectedWirePrefabs[index]
            : null;
    }

    private void CreateReplacementWireInstance(int key, GameObject prefab, Transform parent)
    {
        if (prefab == null || parent == null)
            return;

        GameObject instance = Instantiate(prefab, parent, false);
        instance.name = key + "_ConnectedWire";
        instance.transform.localPosition = Vector3.zero;
        instance.transform.localRotation = Quaternion.identity;
        instance.transform.localScale = Vector3.one;
        foreach (Collider collider in instance.GetComponentsInChildren<Collider>(true))
            collider.enabled = false;
        instance.SetActive(false);
        replacementWireInstances[key] = instance;
    }

    private void CreateProceduralWireInstance(
        int key,
        WireBody wire,
        Transform parent)
    {
        if (wire == null || parent == null)
            return;

        GameObject instance = new GameObject(key + "_ConnectedWire");
        instance.transform.SetParent(parent, false);
        ProceduralConnectedWire proceduralWire = instance.AddComponent<ProceduralConnectedWire>();
        proceduralWire.Configure(wire, GetProceduralWireColor(wire));
        instance.SetActive(false);
        replacementWireInstances[key] = instance;
    }

    private void RefreshClickToConnectPresentation()
    {
        if (!connectBySocketClick)
            return;

        for (int stepIndex = 0; stepIndex < stepRoots.Count; stepIndex++)
        {
            GameObject stepRoot = stepRoots[stepIndex];
            bool stepVisible = stepRoot != null && stepRoot.activeInHierarchy;
            foreach (WireBody wire in GetStepWires(stepRoot))
            {
                int wireNumber = GetWireNumber(wire);
                bool shouldShow = stepVisible && wire.isCorrect;
                bool replacementVisible = SetReplacementActive(wireNumber, shouldShow);
                SetLegacyWirePresentation(wire, shouldShow && !replacementVisible);
            }
        }
    }

    private bool SetReplacementActive(int key, bool active)
    {
        if (!replacementWireInstances.TryGetValue(key, out GameObject instance) || instance == null)
            return false;

        if (!active)
        {
            instance.SetActive(false);
            return false;
        }

        ProceduralConnectedWire proceduralWire = instance.GetComponent<ProceduralConnectedWire>();
        if (proceduralWire != null && !proceduralWire.Rebuild())
        {
            instance.SetActive(false);
            return false;
        }

        instance.SetActive(true);
        return true;
    }

    private static Color GetProceduralWireColor(WireBody wire)
    {
        switch (wire != null ? wire.wireColor : WireColor.Any)
        {
            case WireColor.Red: return new Color(1f, 0.018f, 0.035f, 1f);
            case WireColor.Black: return new Color(0.075f, 0.085f, 0.11f, 1f);
            case WireColor.Yellow: return new Color(1f, 0.84f, 0.015f, 1f);
            case WireColor.Green: return new Color(0.015f, 0.9f, 0.12f, 1f);
            case WireColor.Blue: return new Color(0.015f, 0.38f, 1f, 1f);
            default: return Color.white;
        }
    }

    private void SetLegacyWirePresentation(WireBody wire, bool visible)
    {
        if (wire == null)
            return;

        wire.SetPresentationVisible(visible);
        SetPlugPresentation(wire.plugA, visible);
        SetPlugPresentation(wire.plugB, visible);
    }

    private void SetPlugPresentation(WirePlug plug, bool visible)
    {
        if (plug == null)
            return;

        foreach (Renderer renderer in plug.GetComponentsInChildren<Renderer>(true))
            renderer.enabled = visible;
        foreach (Collider collider in plug.GetComponentsInChildren<Collider>(true))
            collider.enabled = !connectBySocketClick && visible;
        plug.enabled = !connectBySocketClick && visible;
    }

    private static bool WireUsesSocket(WireBody wire, string socketId)
    {
        return wire != null &&
            (string.Equals(wire.correctSocketA, socketId, StringComparison.OrdinalIgnoreCase) ||
             string.Equals(wire.correctSocketB, socketId, StringComparison.OrdinalIgnoreCase));
    }

    private static bool PairMatchesWire(WireBody wire, string firstId, string secondId)
    {
        return wire != null &&
            ((string.Equals(wire.correctSocketA, firstId, StringComparison.OrdinalIgnoreCase) &&
              string.Equals(wire.correctSocketB, secondId, StringComparison.OrdinalIgnoreCase)) ||
             (string.Equals(wire.correctSocketA, secondId, StringComparison.OrdinalIgnoreCase) &&
              string.Equals(wire.correctSocketB, firstId, StringComparison.OrdinalIgnoreCase)));
    }

    private static void ConnectWireToSockets(WireBody wire, SocketPoint first, SocketPoint second)
    {
        SocketPoint socketA = string.Equals(
            wire.correctSocketA, first.socketID, StringComparison.OrdinalIgnoreCase)
            ? first
            : second;
        SocketPoint socketB = socketA == first ? second : first;
        AttachPlugToSocket(wire.plugA, socketA, wire);
        AttachPlugToSocket(wire.plugB, socketB, wire);
        wire.RefreshConnectionState(true);
    }

    private static void AttachPlugToSocket(WirePlug plug, SocketPoint socket, WireBody wire)
    {
        if (plug == null || socket == null)
            return;

        plug.parentWire = wire;
        plug.connectedSocket = socket;
        plug.isSnapped = true;
        plug.transform.position = socket.transform.position;
        plug.transform.rotation = socket.transform.rotation;
        socket.isOccupied = true;
    }

    private void ClearSelectedSocket()
    {
        if (selectedSocket != null)
            selectedSocket.SetClickSelection(false);
        selectedSocket = null;
    }

    private void ShowClickInstruction(string message)
    {
        // Phan thao tac chi hien danh sach cap socket; huong dan chi tiet nam o trang rieng.
    }

    private void SetStepInteractionEnabled(GameObject stepRoot, bool enabled)
    {
        if (stepRoot == null)
            return;

        foreach (WirePlug plug in stepRoot.GetComponentsInChildren<WirePlug>(true))
        {
            if (plug == null)
                continue;

            plug.enabled = enabled && !connectBySocketClick;
            if (connectBySocketClick)
            {
                foreach (Collider collider in plug.GetComponentsInChildren<Collider>(true))
                    collider.enabled = false;
            }
        }
    }

    private void ShowStepFromNavigation(int stepIndex)
    {
        if (popupVisible ||
            stepIndex < 0 ||
            stepIndex >= NavigationStepCount ||
            stepIndex > highestUnlockedStepIndex)
        {
            return;
        }

        if (stepIndex == HmiStepIndex)
        {
            if (!systemUnlocked)
                return;

            SaveWireConnections();
            visibleStepIndex = HmiStepIndex;
            ShowAllCompletedWires();
            OpenHmiScene();
            UpdateStepNavigationBar();
            UpdateGuideReturnButton();
            Debug.Log("[Circuit] Dang xem Buoc 4: HMI.");
            return;
        }

        bool returningFromHmi = visibleStepIndex == HmiStepIndex;
        CloseHmiScene();
        visibleStepIndex = stepIndex;
        if (returningFromHmi)
            RestoreWireConnections();
        ShowOnlyStep(visibleStepIndex);
        UpdateStepNavigationBar();
        UpdateGuideReturnButton();
        Debug.Log($"[Circuit] Dang xem lai Buoc {stepIndex + 1}.");
    }

    private void OpenHmiScene()
    {
        SetOriginalOperationScreenVisible(true);

        if (plcControllerV2 == null)
        {
            plcControllerV2 = PLCController_v2.Instance != null
                ? PLCController_v2.Instance
                : FindObjectOfType<PLCController_v2>();
        }

        if (plcControllerV2 != null)
            plcControllerV2.SetRuntimeHmiVisible(true);

        if (!stepFourIntroShown)
            StartCoroutine(ShowStepFourIntroWhenReady());

        Scene hmiScene = SceneManager.GetSceneByName(hmiSceneName);
        if (hmiScene.isLoaded || hmiSceneLoading)
            return;

        // The runtime dashboard is self-contained. Only load the optional legacy
        // HMI scene when it is actually available in the active build profile.
        if (string.IsNullOrWhiteSpace(hmiSceneName) ||
            !Application.CanStreamedLevelBeLoaded(hmiSceneName))
        {
            return;
        }

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(
            hmiSceneName,
            LoadSceneMode.Additive);
        if (loadOperation == null)
        {
            Debug.LogError($"[Circuit] Khong the mo scene HMI: {hmiSceneName}.");
            return;
        }

        hmiSceneLoading = true;
        loadOperation.completed += _ =>
        {
            hmiSceneLoading = false;
            if (visibleStepIndex != HmiStepIndex)
                CloseHmiScene();
        };
    }

    private System.Collections.IEnumerator ShowStepFourIntroWhenReady()
    {
        float deadline = Time.unscaledTime + 5f;
        while (Time.unscaledTime < deadline && visibleStepIndex == HmiStepIndex)
        {
            PointRuntimePanel panel = FindFirstObjectByType<PointRuntimePanel>();
            if (panel != null)
            {
                stepFourIntroShown = true;
                panel.ShowStepFourIntro();
                yield break;
            }
            yield return null;
        }
    }

    private void CloseHmiScene()
    {
        if (plcControllerV2 != null)
            plcControllerV2.SetRuntimeHmiVisible(false);

        SetOriginalOperationScreenVisible(false);

        Scene hmiScene = SceneManager.GetSceneByName(hmiSceneName);
        if (hmiScene.isLoaded)
            SceneManager.UnloadSceneAsync(hmiScene);

        hmiSceneLoading = false;
    }

    public bool IsPointerOverStepNavigation(Vector2 screenPosition)
    {
        bool overStepNavigation = stepNavigationRoot != null &&
            stepNavigationRoot.activeInHierarchy &&
            stepNavigationPanelRect != null &&
            RectTransformUtility.RectangleContainsScreenPoint(
                stepNavigationPanelRect,
                screenPosition,
                null);

        bool overGuideReturn = guideReturnRoot != null &&
            guideReturnRoot.activeInHierarchy &&
            guideReturnButtonRect != null &&
            RectTransformUtility.RectangleContainsScreenPoint(
                guideReturnButtonRect,
                screenPosition,
                null);

        return overStepNavigation || overGuideReturn;
    }

    private static void HideStepPresentationObjects(GameObject stepRoot)
    {
        HashSet<GameObject> presentationObjects = new HashSet<GameObject>();

        foreach (Transform child in stepRoot.GetComponentsInChildren<Transform>(true))
        {
            if (child != null && child.name.Equals("StepUI", StringComparison.OrdinalIgnoreCase))
                presentationObjects.Add(child.gameObject);
        }

        foreach (Canvas canvas in stepRoot.GetComponentsInChildren<Canvas>(true))
            presentationObjects.Add(canvas.gameObject);

        foreach (TextMeshProUGUI text in stepRoot.GetComponentsInChildren<TextMeshProUGUI>(true))
            presentationObjects.Add(text.gameObject);

        foreach (SpriteRenderer background in stepRoot.GetComponentsInChildren<SpriteRenderer>(true))
            presentationObjects.Add(background.gameObject);

        foreach (GameObject presentationObject in presentationObjects)
        {
            if (presentationObject != null && presentationObject != stepRoot)
                presentationObject.SetActive(false);
        }
    }

    private void ArrangeAllSteps()
    {
        foreach (GameObject root in stepRoots)
            ArrangeStep(root);
    }

    private void ArrangeStep(GameObject root)
    {
        List<WireBody> wires = GetStepWires(root);
        if (wires.Count == 0)
            return;

        if (createPracticalWorkspaceLayout && ArrangeStepInWireCard(wires))
            return;

        int slotCount = Mathf.Max(WireLayoutSlotCount, wires.Count);
        float firstY = layoutCenter.y + rowSpacing * (slotCount - 1) * 0.5f;
        float leftX = layoutCenter.x - wireDisplayLength * 0.5f;
        float rightX = layoutCenter.x + wireDisplayLength * 0.5f;

        for (int i = 0; i < wires.Count; i++)
        {
            WireBody wire = wires[i];
            float y = firstY - i * rowSpacing;

            PreparePlugForLayout(wire.plugA, new Vector3(leftX, y, layoutCenter.z), wire);
            PreparePlugForLayout(wire.plugB, new Vector3(rightX, y, layoutCenter.z), wire);
        }
    }

    private bool ArrangeStepInWireCard(List<WireBody> wires)
    {
        Camera mainCamera = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        if (mainCamera == null || Screen.width <= 0 || Screen.height <= 0)
            return false;

        Plane wirePlane = new Plane(Vector3.forward, new Vector3(0f, 0f, layoutCenter.z));
        const float rowCenterX = 0.892f;
        const float plugHalfSpacing = 0.033f;
        const float firstRowFromTop = 0.288f;
        const float rowSpacingFromTop = 0.103f;

        for (int i = 0; i < wires.Count; i++)
        {
            float rowY = 1f - firstRowFromTop - i * rowSpacingFromTop;
            Vector3 leftScreen = new Vector3(
                Screen.width * (rowCenterX - plugHalfSpacing),
                Screen.height * rowY,
                0f);
            Vector3 rightScreen = new Vector3(
                Screen.width * (rowCenterX + plugHalfSpacing),
                Screen.height * rowY,
                0f);

            if (!TryScreenPointOnWirePlane(mainCamera, wirePlane, leftScreen, out Vector3 leftPosition) ||
                !TryScreenPointOnWirePlane(mainCamera, wirePlane, rightScreen, out Vector3 rightPosition))
            {
                return false;
            }

            PreparePlugForLayout(wires[i].plugA, leftPosition, wires[i]);
            PreparePlugForLayout(wires[i].plugB, rightPosition, wires[i]);
        }

        return true;
    }

    private static bool TryScreenPointOnWirePlane(
        Camera camera,
        Plane plane,
        Vector3 screenPoint,
        out Vector3 worldPoint)
    {
        Ray ray = camera.ScreenPointToRay(screenPoint);
        if (plane.Raycast(ray, out float distance))
        {
            worldPoint = ray.GetPoint(distance);
            return true;
        }

        worldPoint = Vector3.zero;
        return false;
    }

    private static void PreparePlugForLayout(WirePlug plug, Vector3 position, WireBody parentWire)
    {
        if (plug == null)
            return;

        if (plug.connectedSocket != null)
            plug.connectedSocket.isOccupied = false;

        plug.connectedSocket = null;
        plug.isSnapped = false;
        plug.parentWire = parentWire;
        plug.transform.position = position;
    }

    private List<WireBody> GetStepWires(GameObject root)
    {
        if (root == null)
            return new List<WireBody>();

        return root.GetComponentsInChildren<WireBody>(true)
            .Where(wire => wire != null &&
                !string.IsNullOrWhiteSpace(wire.correctSocketA) &&
                !string.IsNullOrWhiteSpace(wire.correctSocketB))
            .OrderBy(wire => wire.name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private int CountCompletedPreviousSteps()
    {
        int count = 0;
        for (int i = 0; i < currentStepIndex && i < stepRoots.Count; i++)
            count += GetStepWires(stepRoots[i]).Count;
        return count;
    }

    private void ShowWrongWiresPopup(List<WireBody> wrongWires)
    {
        if (stepResultPopupRoot == null)
        {
            Debug.LogWarning($"[Circuit] Cac day sai: {string.Join(", ", wrongWires.Select(GetWireDisplayName))}.");
            return;
        }

        pendingStepCompletion = false;
        string wireNumbers = string.Join(", ", wrongWires.Select(GetWireDisplayName));
        string wireInstructions = string.Join("\n", wrongWires.Select(GetWrongWireInstruction));

        Color errorColor = new Color(0.78f, 0.08f, 0.1f, 1f);
        popupIconBackground.color = errorColor;
        popupIconText.text = "!";
        popupIconText.color = errorColor;
        popupIconText.gameObject.SetActive(true);
        foreach (Image checkGraphic in popupCheckGraphics)
            checkGraphic.gameObject.SetActive(false);
        popupStatusText.color = new Color(0.24f, 0.27f, 0.34f, 1f);
        popupStatusText.fontStyle = FontStyles.Normal;
        popupStatusText.text =
            "Gi\u1EAFc c\u1EAFm ch\u01B0a \u0111\u00FAng. Vui l\u00F2ng c\u1EAFm l\u1EA1i theo h\u01B0\u1EDBng d\u1EABn.";
        popupMessageText.color = new Color(0.12f, 0.14f, 0.18f, 1f);
        popupMessageText.text = wireInstructions;
        popupButtonText.text = "Th\u1EED l\u1EA1i";

        ShowPopup();
        Debug.LogWarning($"[Circuit] Buoc {currentStepIndex + 1} co day sai: {wireNumbers}.");
    }

    private void ShowWrongSocketPairPopup(
        SocketPoint firstSocket,
        SocketPoint secondSocket,
        List<WireBody> currentWires)
    {
        string firstId = firstSocket != null ? firstSocket.socketID : "?";
        string secondId = secondSocket != null ? secondSocket.socketID : "?";
        if (stepResultPopupRoot == null)
        {
            Debug.LogWarning($"[Circuit] Cap socket sai: {firstId} - {secondId}.");
            return;
        }

        List<WireBody> expectedWires = currentWires
            .Where(wire => !wire.isCorrect && WireUsesSocket(wire, firstId))
            .ToList();
        string instructions = expectedWires.Count > 0
            ? string.Join("\n", expectedWires.Select(GetWrongWireInstruction))
            : "H\u00E3y xem l\u1EA1i c\u1EB7p socket trong ph\u1EA7n h\u01B0\u1EDBng d\u1EABn.";

        pendingStepCompletion = false;
        Color errorColor = new Color(0.78f, 0.08f, 0.1f, 1f);
        popupIconBackground.color = errorColor;
        popupIconText.text = "!";
        popupIconText.color = errorColor;
        popupIconText.gameObject.SetActive(true);
        foreach (Image checkGraphic in popupCheckGraphics)
            checkGraphic.gameObject.SetActive(false);

        popupStatusText.color = new Color(0.24f, 0.27f, 0.34f, 1f);
        popupStatusText.fontStyle = FontStyles.Normal;
        popupStatusText.text =
            $"C\u1EB7p <b>{firstId} - {secondId}</b> ch\u01B0a \u0111\u00FAng. Vui l\u00F2ng n\u1ED1i l\u1EA1i.";
        popupMessageText.color = new Color(0.12f, 0.14f, 0.18f, 1f);
        popupMessageText.text = instructions;
        popupButtonText.text = "Th\u1EED l\u1EA1i";

        ShowPopup();
        Debug.LogWarning(
            $"[Circuit] Buoc {currentStepIndex + 1}: cap socket sai {firstId} - {secondId}.");
    }

    private void ShowStepCompletedPopup()
    {
        if (stepResultPopupRoot == null)
        {
            CompleteCurrentStep();
            return;
        }

        pendingStepCompletion = true;
        ShowPopup();
    }

    private void ShowPopup()
    {
        if (pendingStepCompletion)
        {
            Color successColor = new Color(0.08f, 0.67f, 0.04f, 1f);
            popupIconBackground.color = successColor;
            popupIconText.gameObject.SetActive(false);
            foreach (Image checkGraphic in popupCheckGraphics)
            {
                checkGraphic.color = successColor;
                checkGraphic.gameObject.SetActive(true);
            }
            popupStatusText.color = new Color(0.24f, 0.27f, 0.34f, 1f);
            popupStatusText.fontStyle = FontStyles.Normal;
            popupStatusText.text =
                $"B\u1EA1n \u0111\u00E3 ho\u00E0n th\u00E0nh b\u01B0\u1EDBc {currentStepIndex + 1}.";
            popupMessageText.text = string.Empty;
            popupButtonText.text = "Ti\u1EBFp t\u1EE5c";
        }

        popupVisible = true;
        stepResultPopupRoot.SetActive(true);
    }

    private void HandlePopupOk()
    {
        bool shouldCompleteStep = pendingStepCompletion;
        pendingStepCompletion = false;
        popupVisible = false;
        popupClosedFrame = Time.frameCount;

        if (stepResultPopupRoot != null)
            stepResultPopupRoot.SetActive(false);

        if (shouldCompleteStep)
            CompleteCurrentStep();
    }

    private static string GetWireDisplayName(WireBody wire)
    {
        if (wire == null)
            return "Dây ?";

        string source = wire.name;
        int markerIndex = source.IndexOf("Wire_", StringComparison.OrdinalIgnoreCase);
        int digitIndex = markerIndex >= 0 ? markerIndex + 5 : 0;
        int digitEnd = digitIndex;

        while (digitEnd < source.Length && char.IsDigit(source[digitEnd]))
            digitEnd++;

        if (digitEnd > digitIndex &&
            int.TryParse(source.Substring(digitIndex, digitEnd - digitIndex), out int wireNumber))
        {
            return $"Dây {wireNumber}";
        }

        return $"Dây {source}";
    }

    private static string GetWrongWireInstruction(WireBody wire)
    {
        string socketA = GetExpectedSocketName(wire != null ? wire.correctSocketA : null);
        string socketB = GetExpectedSocketName(wire != null ? wire.correctSocketB : null);
        string color = GetWireTextColor(wire != null ? wire.wireColor : WireColor.Any);

        return $"<color={color}><b>{GetWireDisplayName(wire)}:</b> {socketA} - {socketB}</color>";
    }

    private static string GetExpectedSocketName(string socketName)
    {
        return string.IsNullOrWhiteSpace(socketName) ? "?" : socketName.Trim();
    }

    private static string GetWireTextColor(WireColor wireColor)
    {
        switch (wireColor)
        {
            case WireColor.Red: return "#C5161D";
            case WireColor.Yellow: return "#8B5A00";
            case WireColor.Black: return "#202124";
            case WireColor.Green: return "#15803D";
            case WireColor.Blue: return "#1D5FBF";
            default: return "#C5161D";
        }
    }

    private void AutoFindStepRoots()
    {
        stepRoots.RemoveAll(root => root == null);
        if (stepRoots.Count >= 3)
            return;

        Transform storage = GameObject.Find("WireHeads_Storage")?.transform;
        if (storage == null)
        {
            Debug.LogError("[Circuit] Khong tim thay WireHeads_Storage.");
            return;
        }

        string[] expectedNames = { "Buoc1_MachDieuKhien", "Buoc_2", "Buoc_3" };
        stepRoots.Clear();
        foreach (string expectedName in expectedNames)
        {
            Transform child = storage.Find(expectedName);
            if (child != null)
                stepRoots.Add(child.gameObject);
        }

        if (stepRoots.Count != 3)
            Debug.LogError($"[Circuit] Can 3 step root, hien tim thay {stepRoots.Count}.");
    }

    private void AutoFindGuideRoots()
    {
        guideRoots.RemoveAll(root => root == null);
        if (guideRoots.Count >= 3)
            return;

        Transform storage = GameObject.Find("WiringGuides_Storage")?.transform;
        if (storage == null)
        {
            Debug.LogWarning("[Circuit] Khong tim thay WiringGuides_Storage.");
            return;
        }

        string[] expectedNames = { "Buoc_1", "Buoc_2", "Buoc_3" };
        guideRoots.Clear();
        foreach (string expectedName in expectedNames)
        {
            Transform child = storage.Find(expectedName);
            if (child != null)
                guideRoots.Add(child.gameObject);
        }
    }

    private void DisableLegacyObjects()
    {
        foreach (GameObject legacyObject in objectsToDisable)
        {
            if (legacyObject != null)
                legacyObject.SetActive(false);
        }
    }

    private void MoveCoveredSocketLabelsAwayFromWires()
    {
        Dictionary<string, SocketPoint> socketsById = new Dictionary<string, SocketPoint>(StringComparer.OrdinalIgnoreCase);
        foreach (SocketPoint socket in Resources.FindObjectsOfTypeAll<SocketPoint>())
        {
            if (socket == null ||
                !socket.gameObject.scene.IsValid() ||
                string.IsNullOrWhiteSpace(socket.socketID) ||
                socketsById.ContainsKey(socket.socketID.Trim()))
            {
                continue;
            }

            socketsById.Add(socket.socketID.Trim(), socket);
        }

        int movedCount = 0;
        int stepCount = Mathf.Min(stepRoots.Count, guideRoots.Count);
        for (int stepIndex = 0; stepIndex < stepCount; stepIndex++)
        {
            GameObject stepRoot = stepRoots[stepIndex];
            GameObject guideRoot = guideRoots[stepIndex];
            if (stepRoot == null || guideRoot == null)
                continue;

            TextMeshProUGUI[] labels = guideRoot.GetComponentsInChildren<TextMeshProUGUI>(true);
            foreach (WireBody wire in GetStepWires(stepRoot))
            {
                movedCount += MoveCoveredEndpointLabel(
                    labels,
                    socketsById,
                    wire,
                    "A",
                    wire.correctSocketA,
                    wire.correctSocketB);
                movedCount += MoveCoveredEndpointLabel(
                    labels,
                    socketsById,
                    wire,
                    "B",
                    wire.correctSocketB,
                    wire.correctSocketA);
            }
        }

        Debug.Log($"[Circuit] Da doi ben {movedCount} nhan socket bi day che.");
    }

    private static int MoveCoveredEndpointLabel(
        IEnumerable<TextMeshProUGUI> labels,
        IReadOnlyDictionary<string, SocketPoint> socketsById,
        WireBody wire,
        string endpoint,
        string socketId,
        string otherSocketId)
    {
        if (wire == null ||
            string.IsNullOrWhiteSpace(socketId) ||
            string.IsNullOrWhiteSpace(otherSocketId) ||
            !socketsById.TryGetValue(socketId.Trim(), out SocketPoint socket) ||
            !socketsById.TryGetValue(otherSocketId.Trim(), out SocketPoint otherSocket))
        {
            return 0;
        }

        string labelPrefix = $"Label_{wire.name}_{endpoint}_";
        TextMeshProUGUI label = labels.FirstOrDefault(candidate =>
            candidate != null && candidate.name.StartsWith(labelPrefix, StringComparison.Ordinal));
        if (label == null)
            return 0;

        Vector2 socketPosition = socket.transform.position;
        Vector2 labelOffset = (Vector2)label.transform.position - socketPosition;
        Vector2 connectionDirection = (Vector2)otherSocket.transform.position - socketPosition;
        float magnitudes = labelOffset.magnitude * connectionDirection.magnitude;
        if (magnitudes <= Mathf.Epsilon || Vector2.Dot(labelOffset, connectionDirection) / magnitudes <= 0.2f)
            return 0;

        Vector2 oppositePosition = socketPosition - labelOffset;
        Vector3 currentPosition = label.transform.position;
        label.transform.position = new Vector3(oppositePosition.x, oppositePosition.y, currentPosition.z);
        return 1;
    }

    private void EnsureSocketLabelBackgrounds()
    {
        if (!createSocketLabelBackgrounds)
            return;

        int createdCount = 0;
        foreach (GameObject guideRoot in guideRoots)
        {
            if (guideRoot == null)
                continue;

            TextMeshProUGUI[] labels = guideRoot.GetComponentsInChildren<TextMeshProUGUI>(true)
                .Where(label => label.name.StartsWith("Label_", StringComparison.Ordinal))
                .ToArray();

            foreach (TextMeshProUGUI label in labels)
            {
                Transform parent = label.transform.parent;
                string backgroundName = "Background_" + label.name;
                if (parent == null)
                    continue;

                Transform existingBackground = parent.Find(backgroundName);
                if (existingBackground != null)
                {
                    Image existingImage = existingBackground.GetComponent<Image>();
                    if (existingImage != null)
                        ApplySocketLabelBackgroundStyle(existingImage);
                    continue;
                }

                CreateSocketLabelBackground(label, parent, backgroundName);
                createdCount++;
            }
        }

        Debug.Log($"[Circuit] Da tao {createdCount} nen trang cho socket label. Vi tri label duoc giu nguyen.");
    }

    private void CreateSocketLabelBackground(TextMeshProUGUI label, Transform parent, string backgroundName)
    {
        GameObject background = new GameObject(
            backgroundName,
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasRenderer),
            typeof(Image));

        RectTransform source = label.rectTransform;
        RectTransform rect = background.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.SetSiblingIndex(label.transform.GetSiblingIndex());
        rect.anchorMin = source.anchorMin;
        rect.anchorMax = source.anchorMax;
        rect.pivot = source.pivot;
        rect.anchoredPosition3D = source.anchoredPosition3D;
        rect.localRotation = source.localRotation;
        rect.localScale = source.localScale;

        Vector2 preferredSize = label.GetPreferredValues(label.text);
        rect.sizeDelta = preferredSize + socketLabelBackgroundPadding;

        Canvas labelCanvas = label.GetComponent<Canvas>();
        Canvas backgroundCanvas = background.GetComponent<Canvas>();
        backgroundCanvas.renderMode = RenderMode.WorldSpace;
        backgroundCanvas.overrideSorting = true;
        backgroundCanvas.sortingOrder = labelCanvas != null ? labelCanvas.sortingOrder - 1 : 99;

        Image image = background.GetComponent<Image>();
        ApplySocketLabelBackgroundStyle(image);
    }

    private void ApplySocketLabelBackgroundStyle(Image image)
    {
        image.color = socketLabelBackgroundColor;
        image.sprite = GetSocketLabelBackgroundSprite();
        image.type = Image.Type.Sliced;
        image.raycastTarget = false;
    }

    private void CreateStepResultPopup()
    {
        if (!createStepResultPopup || stepResultPopupRoot != null)
            return;

        Vector2 compactPopupSize = createPracticalWorkspaceLayout
            ? new Vector2(900f, 320f)
            : stepResultPopupSize;

        stepResultPopupRoot = new GameObject(
            "StepResultPopup_Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        Canvas canvas = stepResultPopupRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 5000;

        CanvasScaler scaler = stepResultPopupRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject dimBackground = CreatePopupImage(
            stepResultPopupRoot.transform,
            "DimBackground",
            new Color(0.02f, 0.03f, 0.05f, 0.32f));
        StretchRect(dimBackground.GetComponent<RectTransform>());

        GameObject shadow = CreatePopupImage(
            stepResultPopupRoot.transform,
            "CardShadow",
            new Color(0f, 0f, 0f, 0.18f));
        Image shadowImage = shadow.GetComponent<Image>();
        shadowImage.sprite = GetRoundedRectangleSprite();
        shadowImage.type = Image.Type.Sliced;
        SetCenteredRect(shadow.GetComponent<RectTransform>(), compactPopupSize, new Vector2(7f, -8f));

        GameObject card = CreatePopupImage(
            stepResultPopupRoot.transform,
            "Card",
            Color.white);
        Image cardImage = card.GetComponent<Image>();
        cardImage.sprite = GetRoundedRectangleSprite();
        cardImage.type = Image.Type.Sliced;
        SetCenteredRect(card.GetComponent<RectTransform>(), compactPopupSize, Vector2.zero);

        GameObject accentObject = CreatePopupImage(
            card.transform,
            "TopAccent",
            new Color(1f, 0.69f, 0.08f, 1f));
        accentObject.SetActive(false);
        RectTransform accentRect = accentObject.GetComponent<RectTransform>();
        accentRect.anchorMin = new Vector2(0f, 1f);
        accentRect.anchorMax = new Vector2(1f, 1f);
        accentRect.pivot = new Vector2(0.5f, 1f);
        accentRect.anchoredPosition = Vector2.zero;
        accentRect.sizeDelta = new Vector2(0f, 8f);

        GameObject iconObject = CreatePopupImage(
            card.transform,
            "StatusIcon",
            new Color(0.78f, 0.08f, 0.1f, 1f));
        popupIconBackground = iconObject.GetComponent<Image>();
        popupIconBackground.sprite = GetRingSprite();
        popupIconBackground.type = Image.Type.Simple;
        popupIconBackground.raycastTarget = false;
        SetCenteredRect(iconObject.GetComponent<RectTransform>(), new Vector2(70f, 70f), new Vector2(0f, 92f));
        popupIconText = CreatePopupText(
            iconObject.transform,
            "IconText",
            "!",
            42f,
            FontStyles.Bold,
            new Color(0.78f, 0.08f, 0.1f, 1f),
            TextAlignmentOptions.Center);
        StretchRect(popupIconText.rectTransform);

        popupCheckGraphics.Clear();
        popupCheckGraphics.Add(CreateIconImage(
            iconObject.transform,
            "CheckShort",
            new Vector2(24f, 7f),
            new Vector2(-10f, -3f),
            -45f,
            GetRoundedRectangleSprite()));
        popupCheckGraphics.Add(CreateIconImage(
            iconObject.transform,
            "CheckLong",
            new Vector2(39f, 7f),
            new Vector2(8f, 1f),
            45f,
            GetRoundedRectangleSprite()));
        foreach (Image checkGraphic in popupCheckGraphics)
        {
            checkGraphic.color = new Color(0.08f, 0.67f, 0.04f, 1f);
            checkGraphic.gameObject.SetActive(false);
        }

        TextMeshProUGUI title = CreatePopupText(
            card.transform,
            "Title",
            "THÔNG BÁO KẾT QUẢ",
            27f,
            FontStyles.Bold,
            new Color(0.09f, 0.13f, 0.21f, 1f),
            TextAlignmentOptions.Left);
        SetCenteredRect(title.rectTransform, new Vector2(460f, 54f), new Vector2(55f, 160f));
        title.gameObject.SetActive(false);

        GameObject divider = CreatePopupImage(
            card.transform,
            "Divider",
            new Color(0.84f, 0.87f, 0.92f, 1f));
        SetCenteredRect(divider.GetComponent<RectTransform>(), new Vector2(540f, 2f), new Vector2(0f, 120f));
        divider.SetActive(false);

        popupStatusText = CreatePopupText(
            card.transform,
            "Status",
            string.Empty,
            27f,
            FontStyles.Normal,
            new Color(0.24f, 0.27f, 0.34f, 1f),
            TextAlignmentOptions.Center);
        popupStatusText.enableAutoSizing = true;
        popupStatusText.fontSizeMin = 20f;
        popupStatusText.fontSizeMax = 27f;
        popupStatusText.enableWordWrapping = false;
        SetCenteredRect(popupStatusText.rectTransform, new Vector2(820f, 52f), new Vector2(0f, 22f));

        popupMessageText = CreatePopupText(
            card.transform,
            "Message",
            string.Empty,
            24f,
            FontStyles.Normal,
            new Color(0.78f, 0.08f, 0.1f, 1f),
            TextAlignmentOptions.Center);
        popupMessageText.enableAutoSizing = true;
        popupMessageText.fontSizeMin = 15f;
        popupMessageText.fontSizeMax = 23f;
        popupMessageText.richText = true;
        popupMessageText.enableWordWrapping = false;
        popupMessageText.overflowMode = TextOverflowModes.Overflow;
        popupMessageText.lineSpacing = -8f;
        SetCenteredRect(popupMessageText.rectTransform, new Vector2(800f, 104f), new Vector2(0f, -44f));

        GameObject buttonObject = CreatePopupImage(
            card.transform,
            "OK_Button",
            new Color(0.74f, 0.07f, 0.09f, 1f));
        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.sprite = GetRoundedRectangleSprite();
        buttonImage.type = Image.Type.Sliced;
        SetCenteredRect(buttonObject.GetComponent<RectTransform>(), new Vector2(160f, 58f), new Vector2(0f, -128f));

        Button okButton = buttonObject.AddComponent<Button>();
        ColorBlock buttonColors = okButton.colors;
        buttonColors.normalColor = new Color(0.74f, 0.07f, 0.09f, 1f);
        buttonColors.highlightedColor = new Color(0.84f, 0.1f, 0.12f, 1f);
        buttonColors.pressedColor = new Color(0.62f, 0.04f, 0.06f, 1f);
        buttonColors.selectedColor = buttonColors.normalColor;
        okButton.colors = buttonColors;
        okButton.onClick.AddListener(HandlePopupOk);

        popupButtonText = CreatePopupText(
            buttonObject.transform,
            "Text",
            "Th\u1EED l\u1EA1i",
            23f,
            FontStyles.Bold,
            Color.white,
            TextAlignmentOptions.Center);
        StretchRect(popupButtonText.rectTransform);

        stepResultPopupRoot.SetActive(false);
    }

    private void CreatePracticalWorkspaceLayout()
    {
        if (!createPracticalWorkspaceLayout || practicalWorkspaceRoot != null)
            return;

        Camera mainCamera = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
        if (mainCamera == null)
            return;

        HideLegacyPracticalPanels();

        practicalWorkspaceRoot = new GameObject(
            "PracticalWorkspace_Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        Canvas workspaceCanvas = practicalWorkspaceRoot.GetComponent<Canvas>();
        workspaceCanvas.renderMode = RenderMode.ScreenSpaceCamera;
        workspaceCanvas.worldCamera = mainCamera;
        workspaceCanvas.planeDistance = Mathf.Max(mainCamera.nearClipPlane + 0.45f, 0.75f);
        workspaceCanvas.sortingOrder = 100;

        CanvasScaler workspaceScaler = practicalWorkspaceRoot.GetComponent<CanvasScaler>();
        workspaceScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        workspaceScaler.referenceResolution = new Vector2(1920f, 1080f);
        workspaceScaler.matchWidthOrHeight = 0.5f;

        Color pageBackground = Color.white;
        Color cardBorder = new Color(0.84f, 0.85f, 0.87f, 1f);
        Color cardShadow = new Color(0.12f, 0.14f, 0.17f, 0.12f);
        Color textColor = new Color(0.25f, 0.28f, 0.33f, 1f);
        Color red = new Color(0.82f, 0.12f, 0.15f, 1f);

        GameObject page = CreatePopupImage(
            practicalWorkspaceRoot.transform,
            "PageBackground",
            pageBackground);
        page.GetComponent<Image>().raycastTarget = false;
        StretchRect(page.GetComponent<RectTransform>());

        CreateWorkspaceCard(
            practicalWorkspaceRoot.transform,
            "ModelPanel",
            new Vector2(525f, 245f),
            new Vector2(1348f, 804f),
            cardBorder,
            cardShadow);

        GameObject guideCard = CreateWorkspaceCard(
            practicalWorkspaceRoot.transform,
            "GuideCard",
            new Vector2(52f, 245f),
            new Vector2(442f, 544f),
            cardBorder,
            cardShadow);

        CreateDocumentIcon(guideCard.transform, new Vector2(44f, 43f), red);
        TextMeshProUGUI guideHeading = CreatePopupText(
            guideCard.transform,
            "Heading",
            "H\u01B0\u1EDBng d\u1EABn",
            36f,
            FontStyles.Bold,
            new Color(0.16f, 0.17f, 0.19f, 1f),
            TextAlignmentOptions.MidlineLeft);
        SetTopLeftRect(guideHeading.rectTransform, new Vector2(300f, 58f), new Vector2(86f, 31f));

        GameObject guideDivider = CreatePopupImage(
            guideCard.transform,
            "Divider",
            new Color(0.87f, 0.88f, 0.9f, 1f));
        guideDivider.GetComponent<Image>().raycastTarget = false;
        SetTopLeftRect(guideDivider.GetComponent<RectTransform>(), new Vector2(354f, 2f), new Vector2(44f, 94f));

        practicalWireGuideText = CreatePopupText(
            guideCard.transform,
            "WireGuide",
            string.Empty,
            27f,
            FontStyles.Normal,
            textColor,
            TextAlignmentOptions.TopLeft);
        practicalWireGuideText.enableWordWrapping = false;
        practicalWireGuideText.overflowMode = TextOverflowModes.Overflow;
        practicalWireGuideText.lineSpacing = 10f;
        SetTopLeftRect(
            practicalWireGuideText.rectTransform,
            new Vector2(342f, 390f),
            new Vector2(58f, 122f));

        practicalWireRows.Clear();
        practicalWireRowNumbers.Clear();
        practicalWireRowBackgrounds.Clear();

        previousStepButton = CreatePracticalActionButton(
            practicalWorkspaceRoot.transform,
            "PreviousStepButton",
            "\u2190  B\u01B0\u1EDBc tr\u01B0\u1EDBc",
            new Vector2(52f, 814f),
            new Vector2(210f, 70f),
            ShowPreviousPracticalStep);
        previousStepButtonShadow = practicalWorkspaceRoot.transform
            .Find("PreviousStepButton_Shadow") as RectTransform;
        resetStepButton = CreatePracticalActionButton(
            practicalWorkspaceRoot.transform,
            "ResetStepButton",
            "L\u00E0m l\u1EA1i",
            new Vector2(282f, 814f),
            new Vector2(210f, 70f),
            ResetVisibleStep);
        resetStepButtonShadow = practicalWorkspaceRoot.transform
            .Find("ResetStepButton_Shadow") as RectTransform;

        CreatePracticalWorkspaceMasks(pageBackground);
        UpdatePracticalWorkspaceLayout();
    }

    private GameObject CreateWorkspaceCard(
        Transform parent,
        string objectName,
        Vector2 position,
        Vector2 size,
        Color borderColor,
        Color shadowColor)
    {
        GameObject shadow = CreatePopupImage(parent, objectName + "_Shadow", shadowColor);
        Image shadowImage = shadow.GetComponent<Image>();
        shadowImage.sprite = GetRoundedRectangleSprite();
        shadowImage.type = Image.Type.Sliced;
        shadowImage.raycastTarget = false;
        SetTopLeftRect(shadow.GetComponent<RectTransform>(), size, position + new Vector2(4f, 5f));

        GameObject border = CreatePopupImage(parent, objectName + "_Border", borderColor);
        Image borderImage = border.GetComponent<Image>();
        borderImage.sprite = GetRoundedRectangleSprite();
        borderImage.type = Image.Type.Sliced;
        borderImage.raycastTarget = false;
        SetTopLeftRect(border.GetComponent<RectTransform>(), size + new Vector2(4f, 4f), position - new Vector2(2f, 2f));

        GameObject card = CreatePopupImage(parent, objectName, Color.white);
        Image cardImage = card.GetComponent<Image>();
        cardImage.sprite = GetRoundedRectangleSprite();
        cardImage.type = Image.Type.Sliced;
        cardImage.raycastTarget = false;
        SetTopLeftRect(card.GetComponent<RectTransform>(), size, position);
        return card;
    }

    private Button CreatePracticalActionButton(
        Transform parent,
        string objectName,
        string label,
        Vector2 position,
        Vector2 size,
        Action callback)
    {
        GameObject shadow = CreatePopupImage(parent, objectName + "_Shadow", new Color(0.1f, 0.12f, 0.16f, 0.12f));
        Image shadowImage = shadow.GetComponent<Image>();
        shadowImage.sprite = GetRoundedRectangleSprite();
        shadowImage.type = Image.Type.Sliced;
        shadowImage.raycastTarget = false;
        SetTopLeftRect(shadow.GetComponent<RectTransform>(), size, position + new Vector2(0f, 4f));

        GameObject buttonObject = CreatePopupImage(parent, objectName, Color.white);
        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.sprite = GetRoundedRectangleSprite();
        buttonImage.type = Image.Type.Sliced;
        SetTopLeftRect(buttonObject.GetComponent<RectTransform>(), size, position);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        button.onClick.AddListener(() => InvokePracticalAction(callback));
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.95f, 0.97f, 1f, 1f);
        colors.pressedColor = new Color(0.88f, 0.92f, 0.98f, 1f);
        colors.selectedColor = colors.normalColor;
        colors.disabledColor = new Color(0.92f, 0.92f, 0.92f, 0.65f);
        button.colors = colors;

        TextMeshProUGUI text = CreatePopupText(
            buttonObject.transform,
            "Label",
            label,
            24f,
            FontStyles.Normal,
            new Color(0.25f, 0.28f, 0.32f, 1f),
            TextAlignmentOptions.Center);
        StretchRect(text.rectTransform);
        return button;
    }

    private void InvokePracticalAction(Action callback)
    {
        if (callback == null || lastPracticalActionFrame == Time.frameCount)
            return;

        lastPracticalActionFrame = Time.frameCount;
        callback.Invoke();
    }

    private void CreatePracticalWorkspaceMasks(Color backgroundColor)
    {
        practicalWorkspaceMaskRoot = new GameObject(
            "PracticalWorkspaceMasks_Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler));

        Canvas maskCanvas = practicalWorkspaceMaskRoot.GetComponent<Canvas>();
        maskCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        maskCanvas.sortingOrder = 4800;

        CanvasScaler scaler = practicalWorkspaceMaskRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject topMask = CreatePopupImage(practicalWorkspaceMaskRoot.transform, "TopMask", backgroundColor);
        topMask.GetComponent<Image>().raycastTarget = false;
        SetTopLeftRect(topMask.GetComponent<RectTransform>(), new Vector2(1920f, 144f), Vector2.zero);

        GameObject bottomMask = CreatePopupImage(practicalWorkspaceMaskRoot.transform, "BottomMask", backgroundColor);
        bottomMask.GetComponent<Image>().raycastTarget = false;
        SetTopLeftRect(bottomMask.GetComponent<RectTransform>(), new Vector2(1920f, 30f), new Vector2(0f, 1050f));
    }

    private void HideLegacyPracticalPanels()
    {
        foreach (string panelName in new[] { "bd-Photoroom", "bhd (1)" })
        {
            GameObject panel = GameObject.Find(panelName);
            if (panel != null)
                panel.SetActive(false);
        }

        foreach (GameObject guideRoot in guideRoots)
        {
            if (guideRoot == null)
                continue;

            Transform instructionPanel = guideRoot.transform.Find("InstructionPanel");
            if (instructionPanel != null)
                instructionPanel.gameObject.SetActive(false);
        }

        foreach (GameObject stepRoot in stepRoots)
        {
            if (stepRoot == null)
                continue;

            foreach (Transform child in stepRoot.GetComponentsInChildren<Transform>(true))
            {
                if (child.name.Equals("StepUI", StringComparison.OrdinalIgnoreCase))
                    child.gameObject.SetActive(false);
            }

            foreach (TextMeshProUGUI label in stepRoot.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (label.name.StartsWith("D\u00E2y ", StringComparison.OrdinalIgnoreCase))
                    label.gameObject.SetActive(false);
            }
        }
    }

    private static void CreateDocumentIcon(Transform parent, Vector2 position, Color color)
    {
        GameObject outline = CreatePopupImage(parent, "GuideIcon", color);
        outline.GetComponent<Image>().raycastTarget = false;
        SetTopLeftRect(outline.GetComponent<RectTransform>(), new Vector2(25f, 31f), position);

        GameObject paper = CreatePopupImage(outline.transform, "Paper", Color.white);
        paper.GetComponent<Image>().raycastTarget = false;
        SetTopLeftRect(paper.GetComponent<RectTransform>(), new Vector2(19f, 25f), new Vector2(3f, 3f));

        for (int i = 0; i < 2; i++)
        {
            GameObject line = CreatePopupImage(outline.transform, $"Line_{i + 1}", color);
            line.GetComponent<Image>().raycastTarget = false;
            SetTopLeftRect(line.GetComponent<RectTransform>(), new Vector2(11f, 2f), new Vector2(7f, 11f + i * 6f));
        }
    }

    private static void CreateWireIcon(Transform parent, Vector2 position, Color color)
    {
        GameObject line = CreatePopupImage(parent, "WireIcon_Line", color);
        line.GetComponent<Image>().raycastTarget = false;
        SetTopLeftRect(line.GetComponent<RectTransform>(), new Vector2(27f, 3f), position + new Vector2(0f, 12f));

        for (int i = 0; i < 2; i++)
        {
            GameObject plug = CreatePopupImage(parent, $"WireIcon_Plug_{i + 1}", color);
            plug.GetComponent<Image>().raycastTarget = false;
            SetTopLeftRect(
                plug.GetComponent<RectTransform>(),
                new Vector2(7f, 11f),
                position + new Vector2(i == 0 ? -2f : 22f, 8f));
        }
    }

    private void UpdatePracticalWorkspaceLayout()
    {
        bool showWorkspace = visibleStepIndex >= 0 && visibleStepIndex < HmiStepIndex;
        if (practicalWorkspaceRoot != null)
            practicalWorkspaceRoot.SetActive(showWorkspace);
        if (practicalWorkspaceMaskRoot != null)
            practicalWorkspaceMaskRoot.SetActive(showWorkspace);

        if (!showWorkspace || practicalWireGuideText == null)
        {
            UpdatePracticalActionButtons();
            return;
        }

        List<WireBody> wires = visibleStepIndex < stepRoots.Count
            ? GetStepWires(stepRoots[visibleStepIndex])
            : new List<WireBody>();

        practicalWireGuideText.text = string.Join(
            "\n",
            wires.Select(wire =>
                $"<color=#{ColorUtility.ToHtmlStringRGB(GetPracticalGuideTextColor(wire))}>" +
                $"\u2022 {GetWireDisplayName(wire)}: {wire.correctSocketA} \u2192 {wire.correctSocketB}</color>"));

        for (int i = 0; i < practicalWireRows.Count; i++)
        {
            bool hasWire = i < wires.Count;
            practicalWireRows[i].SetActive(hasWire);
            if (!hasWire)
                continue;

            practicalWireRowNumbers[i].text = GetWireNumber(wires[i]).ToString();
            practicalWireRowBackgrounds[i].color = GetWireRowColor(wires[i]);
        }

        UpdatePracticalActionButtons();
    }

    private void ShowPreviousPracticalStep()
    {
        if (visibleStepIndex <= 0 || popupVisible)
            return;

        ShowStepFromNavigation(visibleStepIndex - 1);
    }

    private void ResetVisibleStep()
    {
        if (!connectBySocketClick || popupVisible || visibleStepIndex != currentStepIndex ||
            currentStepIndex < 0 || currentStepIndex >= stepRoots.Count)
        {
            return;
        }

        ClearSelectedSocket();
        foreach (WireBody wire in GetStepWires(stepRoots[currentStepIndex]))
        {
            DisconnectPlug(wire.plugA);
            DisconnectPlug(wire.plugB);
            wire.isFullyConnected = false;
            wire.isCorrect = false;
            SetLegacyWirePresentation(wire, false);
        }

        RecalculateSocketOccupancy();
        completedWires = CountCompletedPreviousSteps();
        RefreshClickToConnectPresentation();
        UpdatePracticalWorkspaceLayout();
        Debug.Log($"[Circuit] Da lam lai Buoc {currentStepIndex + 1}.");
    }

    private static void DisconnectPlug(WirePlug plug)
    {
        if (plug == null)
            return;

        plug.connectedSocket = null;
        plug.isSnapped = false;
    }

    private void RecalculateSocketOccupancy()
    {
        foreach (SocketPoint socket in Resources.FindObjectsOfTypeAll<SocketPoint>())
        {
            if (socket != null && socket.gameObject.scene.IsValid())
                socket.isOccupied = false;
        }

        foreach (GameObject stepRoot in stepRoots)
        {
            foreach (WireBody wire in GetStepWires(stepRoot))
            {
                if (wire.plugA != null && wire.plugA.isSnapped && wire.plugA.connectedSocket != null)
                    wire.plugA.connectedSocket.isOccupied = true;
                if (wire.plugB != null && wire.plugB.isSnapped && wire.plugB.connectedSocket != null)
                    wire.plugB.connectedSocket.isOccupied = true;
            }
        }
    }

    private void UpdatePracticalActionButtons()
    {
        bool showPrevious = visibleStepIndex > 0 && visibleStepIndex < HmiStepIndex;
        if (previousStepButton != null)
        {
            previousStepButton.gameObject.SetActive(showPrevious);
            previousStepButton.interactable = !popupVisible && visibleStepIndex > 0;
        }
        if (previousStepButtonShadow != null)
            previousStepButtonShadow.gameObject.SetActive(showPrevious);

        if (resetStepButton != null)
        {
            RectTransform resetRect = resetStepButton.transform as RectTransform;
            if (resetRect != null)
                resetRect.anchoredPosition = new Vector2(showPrevious ? 282f : 52f, -814f);
            resetStepButton.interactable = !popupVisible && !systemUnlocked &&
                visibleStepIndex == currentStepIndex && currentStepIndex < stepRoots.Count;
        }
        if (resetStepButtonShadow != null)
            resetStepButtonShadow.anchoredPosition = new Vector2(showPrevious ? 282f : 52f, -818f);
    }

    private void ApplyExtraBoldPracticalText()
    {
        List<GameObject> textRoots = new List<GameObject>
        {
            practicalWorkspaceRoot,
            practicalWorkspaceMaskRoot,
            stepNavigationRoot,
            guideReturnRoot,
            stepResultPopupRoot
        };
        textRoots.AddRange(guideRoots.Where(root => root != null));

        foreach (GameObject root in textRoots)
        {
            if (root == null)
                continue;

            foreach (TextMeshProUGUI text in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                text.fontStyle = FontStyles.Bold;
                text.fontWeight = FontWeight.Black;
            }
        }
    }

    private static int GetWireNumber(WireBody wire)
    {
        if (wire == null)
            return 0;

        string source = wire.name;
        int markerIndex = source.IndexOf("Wire_", StringComparison.OrdinalIgnoreCase);
        int start = markerIndex >= 0 ? markerIndex + 5 : 0;
        int end = start;
        while (end < source.Length && char.IsDigit(source[end]))
            end++;

        return end > start && int.TryParse(source.Substring(start, end - start), out int number)
            ? number
            : 0;
    }

    private static Color GetWireTextColor(WireBody wire)
    {
        WireColor color = wire != null && wire.plugA != null ? wire.plugA.wireColor : WireColor.Any;
        switch (color)
        {
            case WireColor.Red:
                return new Color(0.82f, 0.12f, 0.15f, 1f);
            case WireColor.Yellow:
                return new Color(0.62f, 0.40f, 0.0f, 1f);
            case WireColor.Green:
                return new Color(0.13f, 0.55f, 0.32f, 1f);
            case WireColor.Blue:
                return new Color(0.12f, 0.38f, 0.72f, 1f);
            default:
                return new Color(0.2f, 0.23f, 0.28f, 1f);
        }
    }

    private Color GetPracticalGuideTextColor(WireBody wire)
    {
        int wireNumber = GetWireNumber(wire);
        if (visibleStepIndex == 0 && wireNumber >= 1 && wireNumber <= 2)
            return new Color(0.82f, 0.12f, 0.15f, 1f);

        return GetWireTextColor(wire);
    }

    private static Color GetWireRowColor(WireBody wire)
    {
        WireColor color = wire != null && wire.plugA != null ? wire.plugA.wireColor : WireColor.Any;
        switch (color)
        {
            case WireColor.Red:
                return new Color(1f, 0.965f, 0.97f, 0.94f);
            case WireColor.Yellow:
                return new Color(1f, 0.99f, 0.94f, 0.94f);
            case WireColor.Green:
                return new Color(0.95f, 0.99f, 0.96f, 0.94f);
            case WireColor.Blue:
                return new Color(0.95f, 0.98f, 1f, 0.94f);
            default:
                return new Color(0.97f, 0.975f, 0.98f, 0.94f);
        }
    }

    private void CreateStepNavigationBar()
    {
        if (!createStepNavigationBar || stepNavigationRoot != null)
            return;

        stepNavigationRoot = new GameObject(
            "StepNavigation_Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        Canvas canvas = stepNavigationRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 4900;

        CanvasScaler scaler = stepNavigationRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject panel = CreatePopupImage(
            stepNavigationRoot.transform,
            "StepNavigationBar",
            Color.clear);
        panel.GetComponent<Image>().raycastTarget = false;
        stepNavigationPanelRect = panel.GetComponent<RectTransform>();
        SetTopLeftRect(
            stepNavigationPanelRect,
            new Vector2(1823f, 69f),
            new Vector2(50f, 52f));

        GameObject connector = CreatePopupImage(
            panel.transform,
            "StepConnector",
            new Color(0.72f, 0.76f, 0.81f, 1f));
        connector.GetComponent<Image>().raycastTarget = false;
        SetTopLeftRect(
            connector.GetComponent<RectTransform>(),
            new Vector2(1133f, 3f),
            new Vector2(475f, 33f));

        stepNavigationButtons.Clear();
        stepNavigationItems.Clear();

        float[] buttonX = { 0f, 662f, 1142f, 1608f };
        float[] buttonWidth = { 475f, 293f, 279f, 215f };

        for (int i = 0; i < NavigationStepCount; i++)
        {
            int stepIndex = i;
            Vector2 buttonSize = new Vector2(buttonWidth[i], 69f);
            Vector2 buttonPosition = new Vector2(buttonX[i], 0f);

            GameObject shadowObject = CreatePopupImage(
                panel.transform,
                $"Step_{i + 1}_Shadow",
                new Color(0.12f, 0.15f, 0.2f, 0.12f));
            Image shadowImage = shadowObject.GetComponent<Image>();
            shadowImage.sprite = GetRoundedRectangleSprite();
            shadowImage.type = Image.Type.Sliced;
            shadowImage.raycastTarget = false;
            SetTopLeftRect(
                shadowObject.GetComponent<RectTransform>(),
                buttonSize,
                buttonPosition + new Vector2(0f, 4f));

            GameObject borderObject = CreatePopupImage(
                panel.transform,
                $"Step_{i + 1}_Border",
                new Color(0.84f, 0.87f, 0.92f, 1f));
            Image borderImage = borderObject.GetComponent<Image>();
            borderImage.sprite = GetRoundedRectangleSprite();
            borderImage.type = Image.Type.Sliced;
            borderImage.raycastTarget = false;
            SetTopLeftRect(
                borderObject.GetComponent<RectTransform>(),
                buttonSize + new Vector2(4f, 4f),
                buttonPosition + new Vector2(-2f, -2f));

            GameObject buttonObject = CreatePopupImage(
                panel.transform,
                $"Step_{i + 1}_Button",
                Color.white);
            Image buttonImage = buttonObject.GetComponent<Image>();
            buttonImage.sprite = GetRoundedRectangleSprite();
            buttonImage.type = Image.Type.Sliced;

            RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
            SetTopLeftRect(buttonRect, buttonSize, buttonPosition);

            Button button = buttonObject.AddComponent<Button>();
            button.targetGraphic = buttonImage;
            button.transition = Selectable.Transition.ColorTint;
            button.onClick.AddListener(() => ShowStepFromNavigation(stepIndex));
            stepNavigationButtons.Add(button);

            StepNavigationItem item = new StepNavigationItem
            {
                Background = buttonImage,
                Border = borderImage,
                Shadow = shadowImage
            };

            TextMeshProUGUI title = CreatePopupText(
                buttonObject.transform,
                "Label",
                PracticalNavigationLabels[i],
                25f,
                FontStyles.Normal,
                new Color(0.37f, 0.43f, 0.52f, 1f),
                TextAlignmentOptions.Center);
            title.enableAutoSizing = true;
            title.fontSizeMin = 18f;
            title.fontSizeMax = 25f;
            title.enableWordWrapping = false;
            SetTopLeftRect(
                title.rectTransform,
                new Vector2(buttonSize.x - 24f, buttonSize.y),
                new Vector2(12f, 0f));
            item.Title = title;

            EventTrigger hoverTrigger = buttonObject.AddComponent<EventTrigger>();
            EventTrigger.Entry pointerEnter = new EventTrigger.Entry
            {
                eventID = EventTriggerType.PointerEnter
            };
            pointerEnter.callback.AddListener(_ =>
            {
                if (!button.interactable)
                    return;

                borderImage.color = new Color(0.92f, 0.16f, 0.19f, 1f);
                shadowImage.color = new Color(0.5f, 0.08f, 0.1f, 0.22f);
                title.color = new Color(0.82f, 0.12f, 0.15f, 1f);
            });
            hoverTrigger.triggers.Add(pointerEnter);

            EventTrigger.Entry pointerExit = new EventTrigger.Entry
            {
                eventID = EventTriggerType.PointerExit
            };
            pointerExit.callback.AddListener(_ => UpdateStepNavigationBar());
            hoverTrigger.triggers.Add(pointerExit);

            stepNavigationItems.Add(item);
        }
    }

    private void CreateGuideReturnButton()
    {
        if (guideReturnRoot != null)
            return;

        guideReturnRoot = new GameObject(
            "GuideReturn_Canvas",
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        Canvas canvas = guideReturnRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 4950;

        CanvasScaler scaler = guideReturnRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject buttonObject = CreatePopupImage(
            guideReturnRoot.transform,
            "GuideReturnButton",
            new Color32(202, 20, 23, 255));
        Image buttonImage = buttonObject.GetComponent<Image>();
        buttonImage.sprite = GetRoundedRectangleSprite();
        buttonImage.type = Image.Type.Sliced;

        RectTransform buttonRect = buttonObject.GetComponent<RectTransform>();
        guideReturnButtonRect = buttonRect;
        buttonRect.anchorMin = new Vector2(0f, 1f);
        buttonRect.anchorMax = new Vector2(0f, 1f);
        buttonRect.pivot = new Vector2(0f, 1f);
        buttonRect.anchoredPosition = new Vector2(48f, -992f);
        buttonRect.sizeDelta = new Vector2(184f, 72f);
        Shadow buttonShadow = buttonObject.AddComponent<Shadow>();
        buttonShadow.effectColor = new Color32(32, 20, 20, 30);
        buttonShadow.effectDistance = new Vector2(0f, -4f);
        buttonShadow.useGraphicAlpha = true;

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        button.transition = Selectable.Transition.None;
        button.onClick.AddListener(ReturnToGuidePage);

        ColorBlock colors = button.colors;
        colors.normalColor = new Color32(202, 20, 23, 255);
        colors.highlightedColor = Color.white;
        colors.pressedColor = new Color32(250, 246, 246, 255);
        colors.selectedColor = colors.normalColor;
        button.colors = colors;

        TextMeshProUGUI buttonText = CreatePopupText(
            buttonObject.transform,
            "Label",
            "Quay l\u1EA1i",
            27f,
            FontStyles.Normal,
            Color.white,
            TextAlignmentOptions.Center);
        buttonText.textWrappingMode = TextWrappingModes.NoWrap;
        buttonText.overflowMode = TextOverflowModes.Overflow;
        SetCenteredRect(buttonText.rectTransform, new Vector2(130f, 72f), new Vector2(20f, 0f));

        GameObject arrow = new GameObject("PillArrow", typeof(RectTransform));
        arrow.transform.SetParent(buttonObject.transform, false);
        RectTransform arrowRect = arrow.GetComponent<RectTransform>();
        SetCenteredRect(arrowRect, new Vector2(40f, 40f), new Vector2(-66f, 0f));
        arrowRect.localRotation = Quaternion.Euler(0f, 0f, 180f);
        CreateGuideReturnArrowStroke(arrowRect, "Shaft", new Vector2(-2f, 0f), new Vector2(25f, 3f), 0f);
        CreateGuideReturnArrowStroke(arrowRect, "UpperHead", new Vector2(6f, 5f), new Vector2(14f, 3f), -45f);
        CreateGuideReturnArrowStroke(arrowRect, "LowerHead", new Vector2(6f, -5f), new Vector2(14f, 3f), 45f);

        EventTrigger hover = buttonObject.AddComponent<EventTrigger>();
        EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => SetGuideReturnHover(buttonImage, buttonText, arrowRect, buttonShadow, true));
        hover.triggers.Add(enter);
        EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
        exit.callback.AddListener(_ => SetGuideReturnHover(buttonImage, buttonText, arrowRect, buttonShadow, false));
        hover.triggers.Add(exit);

        UpdateGuideReturnButton();
    }

    private static void CreateGuideReturnArrowStroke(RectTransform parent, string name, Vector2 position, Vector2 size, float angle)
    {
        GameObject stroke = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        stroke.transform.SetParent(parent, false);
        RectTransform rect = stroke.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localRotation = Quaternion.Euler(0f, 0f, angle);
        Image image = stroke.GetComponent<Image>();
        image.color = Color.white;
        image.raycastTarget = false;
    }

    private static void SetGuideReturnHover(Image background, TextMeshProUGUI label, RectTransform arrow, Shadow shadow, bool hovered)
    {
        Color foreground = hovered ? new Color32(202, 20, 23, 255) : Color.white;
        background.color = hovered ? Color.white : new Color32(202, 20, 23, 255);
        label.color = foreground;
        foreach (Image stroke in arrow.GetComponentsInChildren<Image>()) stroke.color = foreground;
        shadow.enabled = !hovered;
    }

    private void UpdateGuideReturnButton()
    {
        if (guideReturnRoot == null)
            return;

        guideReturnRoot.SetActive(visibleStepIndex >= 0 && visibleStepIndex < HmiStepIndex);
    }

    public void ReturnToGuidePage()
    {
        SaveProgressForGuideReturn();
        StartScreenController.OpenGuidePageOnStart = true;
        StartScreenController.ContinuePracticeFromGuide = false;
        SceneManager.LoadScene(StartSceneName);
    }

    private void SaveProgressForGuideReturn()
    {
        hasSavedProgress = true;
        savedCurrentStepIndex = currentStepIndex;
        savedVisibleStepIndex = visibleStepIndex;
        savedHighestUnlockedStepIndex = highestUnlockedStepIndex;
        savedCompletedWires = completedWires;
        savedSystemUnlocked = systemUnlocked;
        SaveWireConnections();
    }

    private void RestoreProgressIfNeeded()
    {
        if (!StartScreenController.ContinuePracticeFromGuide)
            return;

        StartScreenController.ContinuePracticeFromGuide = false;

        if (!hasSavedProgress)
            return;

        currentStepIndex = Mathf.Clamp(savedCurrentStepIndex, 0, stepRoots.Count);
        visibleStepIndex = Mathf.Clamp(savedVisibleStepIndex, 0, HmiStepIndex);
        highestUnlockedStepIndex = Mathf.Clamp(savedHighestUnlockedStepIndex, 0, HmiStepIndex);
        completedWires = savedCompletedWires;
        RestoreWireConnections();

        if (savedSystemUnlocked)
        {
            systemUnlocked = true;
            SetObjectAndParentsActive(hmiPanel, true);

            if (cameraStream != null)
                cameraStream.SetActive(true);

            if (plcControllerV2 != null)
                plcControllerV2.SetRuntimeHmiVisible(true);
        }

        Debug.Log($"[Circuit] Tiep tuc tu huong dan: Buoc dang lam {currentStepIndex + 1}, dang xem Buoc {visibleStepIndex + 1}.");
    }

    private void SaveWireConnections()
    {
        savedWireConnections.Clear();

        for (int stepIndex = 0; stepIndex < stepRoots.Count; stepIndex++)
        {
            GameObject stepRoot = stepRoots[stepIndex];
            if (stepRoot == null)
                continue;

            foreach (WireBody wire in GetStepWires(stepRoot))
            {
                if (wire == null)
                    continue;

                savedWireConnections.Add(new SavedWireConnection
                {
                    StepIndex = stepIndex,
                    WireName = wire.name,
                    SocketA = GetConnectedSocketId(wire.plugA),
                    SocketB = GetConnectedSocketId(wire.plugB)
                });
            }
        }
    }

    private void RestoreWireConnections()
    {
        if (savedWireConnections.Count == 0)
            return;

        Dictionary<string, SocketPoint> socketsById = FindSocketsById();
        for (int stepIndex = 0; stepIndex < stepRoots.Count; stepIndex++)
        {
            GameObject stepRoot = stepRoots[stepIndex];
            if (stepRoot == null)
                continue;

            Dictionary<string, SavedWireConnection> savedByWireName = savedWireConnections
                .Where(saved => saved.StepIndex == stepIndex)
                .GroupBy(saved => saved.WireName)
                .ToDictionary(group => group.Key, group => group.First());

            foreach (WireBody wire in GetStepWires(stepRoot))
            {
                if (wire == null || !savedByWireName.TryGetValue(wire.name, out SavedWireConnection saved))
                    continue;

                RestorePlugConnection(wire.plugA, saved.SocketA, socketsById);
                RestorePlugConnection(wire.plugB, saved.SocketB, socketsById);
                wire.RefreshConnectionState();
            }
        }
    }

    private static Dictionary<string, SocketPoint> FindSocketsById()
    {
        Dictionary<string, SocketPoint> socketsById = new Dictionary<string, SocketPoint>(StringComparer.OrdinalIgnoreCase);
        foreach (SocketPoint socket in Resources.FindObjectsOfTypeAll<SocketPoint>())
        {
            if (socket == null ||
                !socket.gameObject.scene.IsValid() ||
                string.IsNullOrWhiteSpace(socket.socketID))
            {
                continue;
            }

            if (!socketsById.ContainsKey(socket.socketID))
                socketsById.Add(socket.socketID, socket);
        }

        return socketsById;
    }

    private static void RestorePlugConnection(
        WirePlug plug,
        string socketId,
        Dictionary<string, SocketPoint> socketsById)
    {
        if (plug == null)
            return;

        if (plug.connectedSocket != null)
            plug.connectedSocket.isOccupied = false;

        plug.connectedSocket = null;
        plug.isSnapped = false;

        if (string.IsNullOrWhiteSpace(socketId) || !socketsById.TryGetValue(socketId, out SocketPoint socket))
            return;

        plug.connectedSocket = socket;
        plug.isSnapped = true;
        socket.isOccupied = true;
        plug.transform.position = socket.transform.position;
        plug.transform.rotation = socket.transform.rotation;
    }

    private static string GetConnectedSocketId(WirePlug plug)
    {
        if (plug == null || !plug.isSnapped || plug.connectedSocket == null)
            return string.Empty;

        return plug.connectedSocket.socketID;
    }

    private void UpdateStepNavigationBar()
    {
        if (stepNavigationButtons.Count != NavigationStepCount ||
            stepNavigationItems.Count != NavigationStepCount)
            return;

        Color selectedBackground = new Color(0.93f, 0.95f, 1f, 1f);
        Color normalBackground = new Color(1f, 1f, 1f, 1f);
        Color lockedBackground = new Color(0.99f, 0.99f, 0.99f, 1f);
        Color selectedText = new Color(0.08f, 0.24f, 0.59f, 1f);
        Color normalTitle = new Color(0.38f, 0.41f, 0.46f, 1f);
        Color normalDescription = new Color(0.5f, 0.57f, 0.66f, 1f);
        Color lockedText = new Color(0.48f, 0.51f, 0.56f, 1f);
        Color normalBorder = new Color(0.84f, 0.86f, 0.89f, 1f);
        Color selectedBorder = new Color(0.78f, 0.84f, 0.96f, 1f);
        Color lockedBorder = new Color(0.88f, 0.89f, 0.91f, 1f);
        Color shadowColor = new Color(0.12f, 0.15f, 0.2f, 0.1f);

        for (int i = 0; i < stepNavigationButtons.Count; i++)
        {
            Button button = stepNavigationButtons[i];
            StepNavigationItem item = stepNavigationItems[i];
            bool isUnlocked = i <= highestUnlockedStepIndex;
            bool isSelected = i == visibleStepIndex;
            Color backgroundColor = !isUnlocked
                ? lockedBackground
                : isSelected
                    ? selectedBackground
                    : normalBackground;

            button.interactable = isUnlocked;
            ColorBlock colors = button.colors;
            colors.normalColor = backgroundColor;
            colors.highlightedColor = isSelected
                ? new Color(1f, 0.91f, 0.92f, 1f)
                : new Color(1f, 0.94f, 0.95f, 1f);
            colors.pressedColor = isSelected
                ? new Color(1f, 0.93f, 0.93f, 1f)
                : new Color(0.93f, 0.95f, 0.97f, 1f);
            colors.selectedColor = backgroundColor;
            colors.disabledColor = lockedBackground;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            if (button.targetGraphic != null)
                button.targetGraphic.color = backgroundColor;

            if (item.Background != null)
                item.Background.color = backgroundColor;

            if (item.Border != null)
                item.Border.color = !isUnlocked
                    ? lockedBorder
                    : isSelected
                        ? selectedBorder
                        : normalBorder;

            if (item.Shadow != null)
                item.Shadow.color = isSelected
                    ? new Color(0.16f, 0.28f, 0.55f, 0.12f)
                    : shadowColor;

            Color titleColor = !isUnlocked
                ? lockedText
                : isSelected
                    ? selectedText
                    : normalTitle;
            Color descriptionColor = !isUnlocked
                ? lockedText
                : isSelected
                    ? selectedText
                    : normalDescription;

            if (item.Title != null)
                item.Title.color = titleColor;

            if (item.Description != null)
                item.Description.color = descriptionColor;

            foreach (Graphic iconGraphic in item.IconGraphics)
            {
                if (iconGraphic != null)
                    iconGraphic.color = titleColor;
            }
        }
    }

    private static Color LightenColor(Color color, float amount)
    {
        return new Color(
            Mathf.Clamp01(color.r + amount),
            Mathf.Clamp01(color.g + amount),
            Mathf.Clamp01(color.b + amount),
            color.a);
    }

    private static Color DarkenColor(Color color, float amount)
    {
        return new Color(
            Mathf.Clamp01(color.r - amount),
            Mathf.Clamp01(color.g - amount),
            Mathf.Clamp01(color.b - amount),
            color.a);
    }

    private static GameObject CreatePopupImage(Transform parent, string objectName, Color color)
    {
        GameObject gameObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(Image));
        gameObject.transform.SetParent(parent, false);

        Image image = gameObject.GetComponent<Image>();
        image.color = color;
        return gameObject;
    }

    private static List<Graphic> CreateStepNavigationIcon(Transform parent, int stepIndex)
    {
        GameObject iconRoot = new GameObject("Icon", typeof(RectTransform));
        iconRoot.transform.SetParent(parent, false);
        SetCenteredRect(iconRoot.GetComponent<RectTransform>(), new Vector2(22f, 22f), new Vector2(-42f, 16f));

        List<Graphic> graphics = new List<Graphic>();
        switch (stepIndex)
        {
            case 0:
                graphics.Add(CreateIconImage(iconRoot.transform, "CableLine", new Vector2(16f, 2.4f), new Vector2(0f, -1f), -28f, GetRoundedRectangleSprite()));
                graphics.Add(CreateIconImage(iconRoot.transform, "PlugA", new Vector2(6.5f, 7f), new Vector2(-6f, 3.2f), -28f, GetRoundedRectangleSprite()));
                graphics.Add(CreateIconImage(iconRoot.transform, "PlugB", new Vector2(6.5f, 7f), new Vector2(6f, -5.2f), -28f, GetRoundedRectangleSprite()));
                break;
            case 1:
                graphics.Add(CreateIconImage(iconRoot.transform, "PowerRing", new Vector2(18f, 18f), Vector2.zero, 0f, GetRingSprite()));
                graphics.Add(CreateIconImage(iconRoot.transform, "PowerLine", new Vector2(3f, 10f), new Vector2(0f, 4.5f), 0f, GetRoundedRectangleSprite()));
                break;
            case 2:
                graphics.Add(CreateIconImage(iconRoot.transform, "SearchRing", new Vector2(14f, 14f), new Vector2(-2f, 2f), 0f, GetRingSprite()));
                graphics.Add(CreateIconImage(iconRoot.transform, "SearchHandle", new Vector2(9f, 3f), new Vector2(5f, -5f), -45f, GetRoundedRectangleSprite()));
                break;
            default:
                graphics.Add(CreateIconImage(iconRoot.transform, "RunRing", new Vector2(18f, 18f), Vector2.zero, 0f, GetRingSprite()));
                graphics.Add(CreateIconImage(iconRoot.transform, "RunPlay", new Vector2(9f, 11f), new Vector2(1.4f, 0f), 0f, GetPlayTriangleSprite()));
                break;
        }

        return graphics;
    }

    private static Image CreateIconImage(
        Transform parent,
        string objectName,
        Vector2 size,
        Vector2 position,
        float rotationZ = 0f,
        Sprite sprite = null)
    {
        GameObject imageObject = CreatePopupImage(parent, objectName, Color.white);
        Image image = imageObject.GetComponent<Image>();
        image.raycastTarget = false;
        if (sprite != null)
        {
            image.sprite = sprite;
            image.type = Image.Type.Simple;
        }

        RectTransform rect = imageObject.GetComponent<RectTransform>();
        SetCenteredRect(rect, size, position);
        rect.localEulerAngles = new Vector3(0f, 0f, rotationZ);
        return image;
    }

    private static TextMeshProUGUI CreatePopupText(
        Transform parent,
        string objectName,
        string value,
        float fontSize,
        FontStyles fontStyle,
        Color color,
        TextAlignmentOptions alignment)
    {
        GameObject gameObject = new GameObject(
            objectName,
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        gameObject.transform.SetParent(parent, false);

        TextMeshProUGUI text = gameObject.GetComponent<TextMeshProUGUI>();
        text.text = value;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.fontWeight = FontWeight.Black;
        text.color = color;
        text.alignment = alignment;
        text.raycastTarget = false;
        return text;
    }

    private static void StretchRect(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = Vector2.zero;
    }

    private static void SetTopLeftRect(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(position.x, -position.y);
        rect.sizeDelta = size;
    }

    private static void SetCenteredRect(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static void SetLeftCenteredRect(RectTransform rect, Vector2 size, Vector2 position)
    {
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    private static Sprite GetRoundedRectangleSprite()
    {
        if (roundedRectangleSprite != null)
            return roundedRectangleSprite;

        roundedRectangleSprite = CreateRoundedSprite("RuntimeRoundedRectangle", 64, 12);
        return roundedRectangleSprite;
    }

    private static Sprite GetSocketLabelBackgroundSprite()
    {
        if (socketLabelBackgroundSprite != null)
            return socketLabelBackgroundSprite;

        socketLabelBackgroundSprite = CreateRoundedSprite("RuntimeSocketLabelBackground", 64, 12);
        return socketLabelBackgroundSprite;
    }

    private static Sprite GetCircleSprite()
    {
        if (circleSprite != null)
            return circleSprite;

        circleSprite = CreateRoundedSprite("RuntimeCircle", 32, 16);
        return circleSprite;
    }

    private static Sprite GetRingSprite()
    {
        if (ringSprite != null)
            return ringSprite;

        ringSprite = CreateRingSprite("RuntimeIconRing", 64, 25f, 18f);
        return ringSprite;
    }

    private static Sprite GetPlayTriangleSprite()
    {
        if (playTriangleSprite != null)
            return playTriangleSprite;

        playTriangleSprite = CreatePlayTriangleSprite("RuntimePlayTriangle", 64);
        return playTriangleSprite;
    }

    private static Sprite CreateRingSprite(string textureName, int size, float outerRadius, float innerRadius)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.ARGB32, false)
        {
            name = textureName,
            hideFlags = HideFlags.HideAndDontSave
        };

        Color[] pixels = new Color[size * size];
        Color clear = new Color(1f, 1f, 1f, 0f);
        float center = size * 0.5f;
        float outerSqr = outerRadius * outerRadius;
        float innerSqr = innerRadius * innerRadius;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - center;
                float dy = y + 0.5f - center;
                float distanceSqr = dx * dx + dy * dy;
                pixels[y * size + x] = distanceSqr <= outerSqr && distanceSqr >= innerSqr
                    ? Color.white
                    : clear;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    private static Sprite CreatePlayTriangleSprite(string textureName, int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.ARGB32, false)
        {
            name = textureName,
            hideFlags = HideFlags.HideAndDontSave
        };

        Color[] pixels = new Color[size * size];
        Color clear = new Color(1f, 1f, 1f, 0f);
        Vector2 leftTop = new Vector2(0.26f, 0.18f);
        Vector2 leftBottom = new Vector2(0.26f, 0.82f);
        Vector2 rightCenter = new Vector2(0.82f, 0.5f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 point = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                pixels[y * size + x] = IsPointInTriangle(point, leftTop, leftBottom, rightCenter)
                    ? Color.white
                    : clear;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    private static bool IsPointInTriangle(Vector2 point, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = TriangleSign(point, a, b);
        float d2 = TriangleSign(point, b, c);
        float d3 = TriangleSign(point, c, a);

        bool hasNegative = d1 < 0f || d2 < 0f || d3 < 0f;
        bool hasPositive = d1 > 0f || d2 > 0f || d3 > 0f;
        return !(hasNegative && hasPositive);
    }

    private static float TriangleSign(Vector2 p1, Vector2 p2, Vector2 p3)
    {
        return (p1.x - p3.x) * (p2.y - p3.y) -
            (p2.x - p3.x) * (p1.y - p3.y);
    }

    private static Sprite CreateRoundedSprite(string textureName, int size, int radius)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.ARGB32, false)
        {
            name = textureName,
            hideFlags = HideFlags.HideAndDontSave
        };

        Color[] pixels = new Color[size * size];
        Color clear = new Color(1f, 1f, 1f, 0f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool inside = IsInsideRoundedRect(x + 0.5f, y + 0.5f, size, radius);
                pixels[y * size + x] = inside ? Color.white : clear;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            new Vector4(radius, radius, radius, radius));
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    private static bool IsInsideRoundedRect(float x, float y, int size, int radius)
    {
        float left = radius;
        float right = size - radius;
        float bottom = radius;
        float top = size - radius;

        if ((x >= left && x <= right) || (y >= bottom && y <= top))
            return true;

        float centerX = x < left ? left : right;
        float centerY = y < bottom ? bottom : top;
        float dx = x - centerX;
        float dy = y - centerY;
        return dx * dx + dy * dy <= radius * radius;
    }

    private void LockSystem()
    {
        systemUnlocked = false;

        if (hmiPanel != null)
            hmiPanel.SetActive(false);

        if (cameraStream != null)
            cameraStream.SetActive(false);

        if (plcControllerV2 != null)
            plcControllerV2.SetRuntimeHmiVisible(false);

        Scene hmiScene = SceneManager.GetSceneByName(hmiSceneName);
        if (hmiScene.isLoaded)
            SceneManager.UnloadSceneAsync(hmiScene);
    }

    private void UnlockSystem()
    {
        if (systemUnlocked)
            return;

        systemUnlocked = true;
        SetObjectAndParentsActive(hmiPanel, true);

        if (cameraStream != null)
            cameraStream.SetActive(true);

        OpenHmiScene();

        Debug.Log($"<color=green>✓ HOAN THANH TOAN BO {totalWires} DAY. DA MO HMI.</color>");
    }

    private static void SetObjectAndParentsActive(GameObject target, bool active)
    {
        if (target == null)
            return;

        Transform current = target.transform;
        while (current != null)
        {
            current.gameObject.SetActive(active);
            current = current.parent;
        }
    }
}

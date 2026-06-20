using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using UnityEngine.UI;

public partial class KeypadLockInspectInteraction : MonoBehaviour, IInteractable
// partial class : class that defined in multiple scrips
{
    public static bool IsAnyInspectViewOpen { get; private set; }
    //{}Porperty form - seperate read/write accessibility, readable public, writable private

    [Header("Interaction")]
    [SerializeField] private Transform interactionPoint;
    [SerializeField] private Transform inspectTarget;
    [SerializeField] private MonoBehaviour unlockTarget;
    // public or [SerializeField] is able to be exposed on inspector, 
    // IUnlockable is interface, functions are not exposed on inspector,
    [SerializeField] private float interactRadius = 1.4f;

    [Header("Password")]
    [SerializeField] private string correctPassword = "12345678";
    [SerializeField] private KeypadPasswordInputDisplay passwordInputPrefab;

    [Header("Inspect Camera")]
    // Camera temporarily generated when Inspecting object
    [SerializeField] private Vector3 localFrontDirection = Vector3.forward;
    [SerializeField] private float cameraDistanceMultiplier = 2.2f;
    [SerializeField] private float cameraFieldOfView = 24f;
    [SerializeField] private Color cameraBackgroundColor = new Color(0.02f, 0.018f, 0.014f, 1f);
    // Color is represented as RGBA 4-vector, empty space is filled with cameraBackgroundColor,
    
    [Header("Preview Object")]
    //Object to zoom in when inspecting
    [SerializeField] private int previewLayer = 30;
    //layer is group to classify objects,
    [SerializeField] private Vector3 previewPosition = new Vector3(10000f, 10000f, 10000f);
    [SerializeField] private Vector3 previewRotationEuler = Vector3.zero;

    [Header("UI")]
    [SerializeField] private int renderTextureSize = 768;
    // resolution of the camera view, 768*768 pixels
    [SerializeField] private Vector2 inspectImageSize = new Vector2(620f, 620f);
    // size of the UI element to display the camera view, 620*620 pixels
    // Why defined by 2-vector?
    [SerializeField] private Color panelColor = new Color(0f, 0f, 0f, 0.82f);
    [SerializeField] private Color frameColor = new Color(0.78f, 0.7f, 0.46f, 1f);

    private Canvas inspectCanvas;
    // dynamic product of the object by code during run.  
    // static product is set on the hierarchy
    // Canvas is like a bowl to contain the UI elements  private RawImage inspectImage;
    private KeypadPasswordInputDisplay passwordInputDisplay;
    private Camera inspectCamera;
    private Light inspectLight;
    private RenderTexture inspectTexture;
    private GameObject previewObject;
    private PlayerMovement activePlayer;
    // Why store player as a new variable? -- To disable player movement when inspecting,
    private Rigidbody activePlayerRigidbody;
    private Renderer[] renderers;
    // squre bracket is used to define array, stores multiple renderes of the object
    private Vector3 originalScale;
    private IUnlockable unlockable;
    private bool isOpen;
    private bool isHighlighted;

    void Awake()
    //Awake is reset
    {
        if (interactionPoint == null)
        {
            interactionPoint = transform;
        }

        if (inspectTarget == null)
        {
            inspectTarget = transform;
        }

        renderers = GetComponentsInChildren<Renderer>();
        originalScale = transform.localScale;
        unlockable = unlockTarget as IUnlockable;
        // type change from MonoBeahaviour to IUnlockable if unlockTarget satisfies IUnlockable's required functions,
        // MonoBehaviour let object be displayed on the inspector, fundamental class of all unity scripts, all scripts could be attached to a game object on inspector, 
        // IUnlockable type objects allows only scripts that include UnLock() function.- Check if there is Unlock() function.
        if (unlockTarget != null && unlockable == null)
        {
            Debug.LogError("Keypad unlock target must implement IUnlockable.", this);
            // this is  game object that this script is attached to, 
        }
    }

    void Update()
    {
        if (!isOpen || !WasClosePressed())
        {
            return;
        }
        // isOpen && WasClosePressed() -> continue
        CloseInspectView();
    }

    public bool CanInteract(Vector3 playerPosition)
    {
        if (isOpen || interactionPoint == null)
        {
            return false;
        }

        return Vector3.Distance(playerPosition, interactionPoint.position) <= interactRadius;
    }

    public bool Interact(PlayerMovement player)
    {
        if (player == null || !CanInteract(player.transform.position))
        // CanInteract() -> Interact()
        {
            return false;
        }

        OpenInspectView(player);
        -> OpenInspectView()
        return true;
    }

    public void SetHighlighted(bool highlighted)
    {
        if (isHighlighted == highlighted)
        {
            return;
        }

        isHighlighted = highlighted;
        ApplyHighlight();
    }

    private void OpenInspectView(PlayerMovement player)
    {
        EnsureUi();
        // Ensure : generate only first time
        EnsurePreviewObject();
        ConfigureInspectCamera();

        activePlayer = player;
        activePlayerRigidbody = player.GetComponent<Rigidbody>();

        if (activePlayerRigidbody != null)
        {
            activePlayerRigidbody.linearVelocity = Vector3.zero;
        }

        activePlayer.enabled = false;
        inspectCanvas.gameObject.SetActive(true);
        inspectCamera.gameObject.SetActive(true);
        previewObject.SetActive(true);
        passwordInputDisplay.ResetInput();
        IsAnyInspectViewOpen = true;
        isOpen = true;
        SetHighlighted(false);
        // OpenInspectView() -> SetHighlighted()
    }

    private void CloseInspectView()
    {
        isOpen = false;
        IsAnyInspectViewOpen = false;

        if (inspectCanvas != null)
        {
            inspectCanvas.gameObject.SetActive(false);
        }

        if (inspectCamera != null)
        {
            inspectCamera.gameObject.SetActive(false);
        }

        if (previewObject != null)
        {
            previewObject.SetActive(false);
        }

        if (activePlayer != null)
        {
            activePlayer.enabled = true;
        }

        activePlayer = null;
        activePlayerRigidbody = null;
    }

    private void UnlockTarget()
    // unlockTarget is object, != UnlockTarget() is function
    {
        if (unlockable == null)
        {
            Debug.LogError("Keypad password accepted, but no unlockable target is assigned.", this);
            return;
        }

        unlockable.Unlock();
    }

    private bool WasClosePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
        // Trigger Closing process
#endif
    }

    private void ApplyHighlight()
    {
        if (renderers == null)
        {
            return;
        }

        float scale = isHighlighted ? 1.06f : 1f;
        transform.localScale = originalScale * scale;
    }

    void OnDestroy()
    {
        if (inspectTexture != null)
        {
            inspectTexture.Release();
        }

        if (previewObject != null)
        {
            Destroy(previewObject);
        }
    }

    void OnDrawGizmosSelected()
    {
        Transform point = interactionPoint != null ? interactionPoint : transform;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(point.position, interactRadius);
    }
}
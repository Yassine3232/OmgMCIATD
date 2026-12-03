using UnityEngine;
using UnityEngine.InputSystem;

// Simple 3rd-person player movement using Unity's CharacterController.
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float vitesse = 5f;
    [SerializeField] private float vitesseVol = 14f;
    [SerializeField] private float hauteurSaut = 1.5f;
    [SerializeField] private float gravite = -20f;
    [SerializeField] private float vitesseRotation = 12f;

    [Header("References")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField] private Animator animator;

    private static readonly int ParamVitesse = Animator.StringToHash("Vitesse");
    private static readonly int ParamAuSol = Animator.StringToHash("IsGrounded");
    private static readonly int ParamSaut = Animator.StringToHash("Jump");

    private CharacterController controller;
    private float vitesseVerticale;
    private MovingPlatform plateformeActuelle;
    private Vector3 dernierePosPlateforme;
    private bool etaitAuSol;
    private float timerPas;
    private bool flyMode;
    private int flyCodeStep;

    public bool EstAuSol => controller != null && controller.isGrounded;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        // Ensure the capsule sits above the feet pivot (y = 0) if using Unity's default center.
        if (controller.center == Vector3.zero)
        {
            controller.height = 2f;
            controller.radius = 0.4f;
            controller.center = new Vector3(0f, 1f, 0f);
        }

        // Prevent an existing Rigidbody/BoxCollider on the prefab from fighting CharacterController.
        if (TryGetComponent<Rigidbody>(out var rb))
        {
            rb.isKinematic = true;
            rb.useGravity = false;
        }
        if (TryGetComponent<BoxCollider>(out var box))
        {
            box.enabled = false;
        }

        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
    }

    private void Start()
    {
        Debug.Log($"[PlayerController] Started on '{name}' | timeScale={Time.timeScale} | cam={(cameraTransform != null ? cameraTransform.name : "NULL")}");
    }

    private void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.JeuEnCours) return;

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        VerifierCodeTricheFly();
        LireEntrees(out float h, out float v, out bool jumpPressed);

        Vector3 forward = cameraTransform != null ? cameraTransform.forward : transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) forward = transform.forward;
        forward.Normalize();

        Vector3 right = Vector3.Cross(Vector3.up, forward);
        Vector3 moveDir = Vector3.ClampMagnitude(forward * v + right * h, 1f);

        if (flyMode)
        {
            float verticalFly = 0f;
            var kb = Keyboard.current;
            bool up = Input.GetKey(KeyCode.Space) || (kb != null && kb.spaceKey.isPressed);
            bool down = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.LeftControl)
                     || (kb != null && (kb.leftShiftKey.isPressed || kb.leftCtrlKey.isPressed));
            if (up) verticalFly += 1f;
            if (down) verticalFly -= 1f;

            Vector3 flyVel = (moveDir + Vector3.up * verticalFly) * vitesseVol;
            plateformeActuelle = null;
            vitesseVerticale = 0f;
            controller.Move(flyVel * Time.deltaTime);

            if (moveDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, vitesseRotation * Time.deltaTime);
            }
            if (animator != null)
            {
                animator.SetFloat(ParamVitesse, moveDir.magnitude * vitesse);
                animator.SetBool(ParamAuSol, false);
            }
            return;
        }

        // Ground check & jump
        if (controller.isGrounded && vitesseVerticale < 0f)
        {
            vitesseVerticale = -2f;
        }

        if (controller.isGrounded && jumpPressed)
        {
            vitesseVerticale = Mathf.Sqrt(hauteurSaut * -2f * gravite);
            if (animator != null) animator.SetTrigger(ParamSaut);
            if (AudioManager.Instance != null) AudioManager.Instance.JouerSaut();
        }

        vitesseVerticale += gravite * Time.deltaTime;

        Vector3 velocity = moveDir * vitesse + Vector3.up * vitesseVerticale;

        // Follow the moving platform the player was standing on last frame.
        if (plateformeActuelle != null)
        {
            Vector3 deltaPlateforme = plateformeActuelle.transform.position - dernierePosPlateforme;
            if (deltaPlateforme.sqrMagnitude > 0f)
            {
                controller.Move(deltaPlateforme);
            }
        }

        plateformeActuelle = null;
        controller.Move(velocity * Time.deltaTime);

        if (plateformeActuelle != null)
        {
            dernierePosPlateforme = plateformeActuelle.transform.position;
        }

        // Landing & footstep sounds
        if (!etaitAuSol && controller.isGrounded && vitesseVerticale < -4f)
        {
            if (AudioManager.Instance != null) AudioManager.Instance.JouerAtterrissage();
        }
        etaitAuSol = controller.isGrounded;

        if (controller.isGrounded && moveDir.sqrMagnitude > 0.1f)
        {
            timerPas -= Time.deltaTime;
            if (timerPas <= 0f)
            {
                if (AudioManager.Instance != null) AudioManager.Instance.JouerPas();
                timerPas = 0.34f;
            }
        }
        else
        {
            timerPas = 0.08f;
        }

        // Rotate toward movement direction
        if (moveDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, vitesseRotation * Time.deltaTime);
        }

        // Animator
        if (animator != null)
        {
            animator.SetFloat(ParamVitesse, moveDir.magnitude * vitesse);
            animator.SetBool(ParamAuSol, controller.isGrounded);
        }
    }

    private void LireEntrees(out float h, out float v, out bool jumpPressed)
    {
        h = Input.GetAxisRaw("Horizontal");
        v = Input.GetAxisRaw("Vertical");
        jumpPressed = Input.GetButtonDown("Jump");

        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h = -1f;
            else if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h = 1f;

            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v = -1f;
            else if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v = 1f;

            if (kb.spaceKey.wasPressedThisFrame) jumpPressed = true;
        }
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (!flyMode && EstObstacleMortel(hit.collider.transform))
        {
            if (GameManager.Instance != null) GameManager.Instance.JoueurToucheObstacle();
            return;
        }

        if (hit.normal.y > 0.5f)
        {
            MovingPlatform platform = hit.collider.GetComponentInParent<MovingPlatform>();
            if (platform != null)
            {
                plateformeActuelle = platform;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!flyMode && EstObstacleMortel(other.transform))
        {
            if (GameManager.Instance != null) GameManager.Instance.JoueurToucheObstacle();
        }
    }

    private static bool EstObstacleMortel(Transform cible)
    {
        while (cible != null)
        {
            string nom = cible.name;
            if (nom.IndexOf("Grass", System.StringComparison.OrdinalIgnoreCase) >= 0
                || nom.IndexOf("SideWalk", System.StringComparison.OrdinalIgnoreCase) >= 0
                || nom.IndexOf("Plane", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            cible = cible.parent;
        }
        return false;
    }

    private void VerifierCodeTricheFly()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        if (kb.fKey.wasPressedThisFrame)
        {
            flyCodeStep = 1;
        }
        else if (kb.lKey.wasPressedThisFrame)
        {
            flyCodeStep = (flyCodeStep == 1) ? 2 : 0;
        }
        else if (kb.yKey.wasPressedThisFrame)
        {
            if (flyCodeStep == 2)
            {
                flyMode = !flyMode;
                vitesseVerticale = 0f;
                Debug.Log($"[Cheat] FLY mode {(flyMode ? "ON" : "OFF")}");
            }
            flyCodeStep = 0;
        }
        else if (kb.anyKey.wasPressedThisFrame)
        {
            flyCodeStep = 0;
        }
    }

    private void OnGUI()
    {
        if (!flyMode) return;
        GUIStyle style = new GUIStyle(GUI.skin.box)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
        style.normal.textColor = new Color(1f, 0.88f, 0.3f);
        GUI.Box(new Rect(Screen.width * 0.5f - 230f, 16f, 460f, 34f),
            "DEV FLY MODE  |  Space: Up  |  Shift/Ctrl: Down  |  Type FLY to exit", style);
    }

    public void Reapparaitre(Vector3 position)
    {
        plateformeActuelle = null;
        if (controller != null) controller.enabled = false;
        transform.position = position;
        vitesseVerticale = 0f;
        if (controller != null) controller.enabled = true;
    }
}

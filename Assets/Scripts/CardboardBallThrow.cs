using UnityEngine;
using UnityEngine.EventSystems;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Collider), typeof(Rigidbody))]
public class CardboardBallThrow : MonoBehaviour, IPointerClickHandler
{
    [Header("Referências")]
    [SerializeField] private Transform holdCamera;
    [SerializeField] private Transform launchPoint;
    [SerializeField] private LayerMask teleportLayerMask = 0;

    [Header("Segurar e lançar")]
    [SerializeField] private float holdDistance = 1.3f;
    [SerializeField] private float verticalOffset = -0.15f;
    [SerializeField] private float followSpeed = 24f;
    [SerializeField] private float launchSpeed = 10f;
    [SerializeField] private float arcLift = 0.32f;
    [SerializeField] private float secondsBetweenThrows = 0.4f;
    [SerializeField] private float minFlightTime = 0.3f;
    [SerializeField] private float regrabCooldown = 0.35f;

    [Header("Tempo / Olhar / Clique")]
    [SerializeField] private bool tapScreenToThrow = true;
    [SerializeField] private float maxPickDistance = 30f;
    [SerializeField] private float actionCooldown = 0.25f;
    [Tooltip("Tempo olhando para a bola para pegar automaticamente (0 = pega na hora ao clicar/tocar).")]
    [SerializeField] private float gazePickDuration = 0f;
    [Tooltip("Se maior que 0, arremessa automaticamente após segurar por esse tempo (0 = arremessa ao clicar/tocar).")]
    [SerializeField] private float autoThrowDelay = 0f;

    [Header("Sons da Bola")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip bounceClip;
    [SerializeField] private AudioClip rimOrBackboardClip;
    [Tooltip("Início do som dentro do clipe em segundos (use se houver silêncio antes da batida).")]
    [SerializeField] private float bounceStartTime = 0f;
    [Tooltip("Velocidade mínima de impacto para tocar o som (evita disparar quando apenas rola devagar).")]
    [SerializeField] private float minImpactSpeed = 0.8f;
    [Tooltip("Velocidade de impacto em que o som atinge o volume máximo.")]
    [SerializeField] private float maxImpactSpeed = 10f;
    [Tooltip("Intervalo mínimo entre sons (use baixo, ex.: 0.03, para não cortar quiques rápidos).")]
    [SerializeField] private float soundCooldown = 0.03f;
    [SerializeField] private Vector2 pitchVariation = new Vector2(0.95f, 1.05f);

    [Header("Diagnóstico")]
    [SerializeField] private bool logDebug = false;

    private Rigidbody rb;
    private Collider col;
    private Camera cam;
    private bool isHeld;
    private bool isInFlight;
    private float nextThrowTime;
    private float nextGrabTime;
    private float cooldownTimer;
    private float flightTimer;
    private float gazePickTimer;
    private float heldTimer;
    private float nextSoundTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    private void Start()
    {
        RefreshCamera();
    }

    private void RefreshCamera()
    {
        if (holdCamera == null && Camera.main != null)
            holdCamera = Camera.main.transform;

        if (holdCamera != null)
            cam = holdCamera.GetComponent<Camera>();

        if (cam == null)
            cam = Camera.main;
    }

    private void Update()
    {
        if (cooldownTimer > 0f)
            cooldownTimer -= Time.deltaTime;

        if (isInFlight)
        {
            flightTimer += Time.deltaTime;
            if (rb != null)
            {
                rb.WakeUp();
                if (rb.isKinematic)
                    rb.isKinematic = false;
                if (!rb.useGravity)
                    rb.useGravity = true;
            }

            if (logDebug)
                Debug.Log($"[VOO] pos={transform.position} | vel={rb.linearVelocity} | kin={rb.isKinematic}");

            if (flightTimer >= minFlightTime && rb != null && rb.linearVelocity.sqrMagnitude < 0.08f && rb.IsSleeping())
            {
                isInFlight = false;
                flightTimer = 0f;
            }
        }

        RefreshCamera();

        if (isHeld)
        {
            heldTimer += Time.deltaTime;

            if (holdCamera != null)
            {
                Vector3 targetPos = holdCamera.position
                    + holdCamera.forward * holdDistance
                    + holdCamera.up * verticalOffset;

                transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * followSpeed);
            }

            if (autoThrowDelay > 0f && heldTimer >= autoThrowDelay && Time.time >= nextThrowTime)
            {
                ThrowBall();
                return;
            }
        }
        else
        {
            heldTimer = 0f;
            CheckGazePick();
        }

        CheckInput();
    }

    private void CheckGazePick()
    {
        if (gazePickDuration <= 0f || Time.time < nextGrabTime || holdCamera == null)
        {
            gazePickTimer = 0f;
            return;
        }

        Ray centerRay = new Ray(holdCamera.position, holdCamera.forward);
        if (Physics.Raycast(centerRay, out RaycastHit hit, maxPickDistance))
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform))
            {
                gazePickTimer += Time.deltaTime;
                if (gazePickTimer >= gazePickDuration)
                {
                    gazePickTimer = 0f;
                    PickUpBall();
                }
                return;
            }
        }

        gazePickTimer = 0f;
    }

    private void CheckInput()
    {
        if (cooldownTimer > 0f) return;

        bool pressed = false;
        Vector2 screenPos = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            pressed = true;
            screenPos = Touchscreen.current.primaryTouch.position.ReadValue();
        }
        if (!pressed && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            pressed = true;
            screenPos = Mouse.current.position.ReadValue();
        }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
        if (!pressed && Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == UnityEngine.TouchPhase.Began)
            {
                pressed = true;
                screenPos = touch.position;
            }
        }
        if (!pressed && Input.GetMouseButtonDown(0))
        {
            pressed = true;
            screenPos = Input.mousePosition;
        }
#endif

        if (!pressed) return;

        if (!isHeld)
        {
            TryPickUp(screenPos);
        }
        else if (tapScreenToThrow && !IsTargetingTeleport(screenPos))
        {
            ThrowBall();
        }
    }

    private bool IsTargetingTeleport(Vector2 screenPos)
    {
        if (cam != null)
        {
            Ray fingerRay = cam.ScreenPointToRay(screenPos);
            if (Physics.Raycast(fingerRay, out RaycastHit hitFinger, maxPickDistance))
            {
                if (hitFinger.collider.GetComponentInParent<TeleportArrow>() != null ||
                    IsInLayerMask(hitFinger.collider.gameObject.layer, teleportLayerMask))
                {
                    return true;
                }
            }
        }

        if (holdCamera != null)
        {
            Ray centerRay = new Ray(holdCamera.position, holdCamera.forward);
            if (Physics.Raycast(centerRay, out RaycastHit hitCenter, maxPickDistance))
            {
                if (hitCenter.collider.GetComponentInParent<TeleportArrow>() != null ||
                    IsInLayerMask(hitCenter.collider.gameObject.layer, teleportLayerMask))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool IsInLayerMask(int layer, LayerMask mask)
    {
        return (mask.value & (1 << layer)) != 0;
    }

    private void TryPickUp(Vector2 screenPos)
    {
        if (Time.time < nextGrabTime) return;
        if (cam == null && holdCamera == null) return;

        if (cam != null)
        {
            Ray fingerRay = cam.ScreenPointToRay(screenPos);
            if (Physics.Raycast(fingerRay, out RaycastHit hitFinger, maxPickDistance))
            {
                if (hitFinger.transform == transform || hitFinger.transform.IsChildOf(transform))
                {
                    PickUpBall();
                    return;
                }
            }
        }

        if (holdCamera != null)
        {
            Ray centerRay = new Ray(holdCamera.position, holdCamera.forward);
            if (Physics.Raycast(centerRay, out RaycastHit hitCenter, maxPickDistance))
            {
                if (hitCenter.transform == transform || hitCenter.transform.IsChildOf(transform))
                    PickUpBall();
            }
        }
    }

    public void OnPointerEnter() { }

    public void OnPointerExit() { }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (cooldownTimer > 0f || Time.time < nextGrabTime) return;
        if (!isHeld)
        {
            if (eventData.pointerCurrentRaycast.gameObject == gameObject)
                PickUpBall();
        }
    }

    public void PickUpBall()
    {
        if (isHeld || Time.time < nextGrabTime) return;
        RefreshCamera();
        if (holdCamera == null) return;

        isHeld = true;
        isInFlight = false;
        flightTimer = 0f;
        heldTimer = 0f;
        gazePickTimer = 0f;
        cooldownTimer = actionCooldown;

        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        rb.isKinematic = true;
        rb.useGravity = false;

        if (col != null) col.enabled = false;
    }

    public void ThrowBall()
    {
        if (!isHeld || Time.time < nextThrowTime) return;

        RefreshCamera();
        if (holdCamera == null) return;

        isHeld = false;
        isInFlight = true;
        flightTimer = 0f;
        heldTimer = 0f;
        cooldownTimer = actionCooldown;
        nextThrowTime = Time.time + secondsBetweenThrows;
        nextGrabTime = Time.time + regrabCooldown;

        Vector3 origin = launchPoint != null
            ? launchPoint.position
            : holdCamera.position + holdCamera.forward * (holdDistance + 0.35f) + holdCamera.up * verticalOffset;

        transform.position = origin;

        if (col != null) col.enabled = true;

        rb.isKinematic = false;
        rb.useGravity = true;
        rb.WakeUp();

        Vector3 direction = holdCamera.forward;
        direction.y += arcLift;
        direction.Normalize();

        rb.linearVelocity = direction * launchSpeed;
        rb.angularVelocity = Vector3.zero;
    }

    private void OnCollisionEnter(Collision collision)
    {
        PlayImpactSound(collision);

        if (isInFlight && logDebug)
            Debug.Log($"[COLISAO] Bateu em: {collision.gameObject.name} | vel={rb.linearVelocity}");
    }

    private void PlayImpactSound(Collision collision)
    {
        if (isHeld || audioSource == null || Time.time < nextSoundTime) return;

        float impactSpeed = collision.relativeVelocity.magnitude;
        if (collision.contactCount > 0)
        {
            Vector3 normal = collision.GetContact(0).normal;
            float normalSpeed = Mathf.Abs(Vector3.Dot(collision.relativeVelocity, normal));
            impactSpeed = Mathf.Max(normalSpeed, impactSpeed * 0.65f);
        }

        if (impactSpeed < minImpactSpeed) return;

        AudioClip clipToPlay = bounceClip;
        string hitName = collision.gameObject.name.ToLowerInvariant();
        if (rimOrBackboardClip != null && (hitName.Contains("ring") || hitName.Contains("rim") || hitName.Contains("board")))
        {
            clipToPlay = rimOrBackboardClip;
        }

        if (clipToPlay == null) return;

        float volume = Mathf.InverseLerp(minImpactSpeed, maxImpactSpeed, impactSpeed);
        volume = Mathf.Clamp(volume, 0.15f, 1f);

        float safeStartTime = Mathf.Clamp(bounceStartTime, 0f, Mathf.Max(0f, clipToPlay.length - 0.02f));

        audioSource.Stop();
        audioSource.clip = clipToPlay;
        audioSource.time = safeStartTime;
        audioSource.pitch = Random.Range(pitchVariation.x, pitchVariation.y);
        audioSource.volume = volume;
        audioSource.Play();

        nextSoundTime = Time.time + soundCooldown;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isInFlight && logDebug)
            Debug.Log($"[TRIGGER] Entrou em: {other.gameObject.name}");
    }
}
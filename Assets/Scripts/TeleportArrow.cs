using UnityEngine;

[RequireComponent(typeof(Collider))]
public class TeleportArrow : MonoBehaviour
{
    [Header("Referências")]
    [Tooltip("Arrasta o objeto Player da Hierarchy para este campo.")]
    public Transform playerTransform;

    [Tooltip("Arrasta o objeto branco que fica em cima do teleporte.")]
    public Transform whiteDotTransform;

    [Header("Posição do Ponto Branco")]
    [Tooltip("Altura que o ponto branco fica acima deste objeto de teleporte.")]
    public float heightAboveTeleport = 1.2f;

    [Tooltip("Mantém o ponto branco posicionado acima do teleporte.")]
    public bool keepDotPositioned = true;

    [Header("Altura do Player ao Teleportar")]
    [Tooltip("Altura Y onde o Player deve ficar na quadra (ex.: 1.6 para altura dos olhos).")]
    public float playerHeight = 1.6f;

    [Tooltip("Se marcado, usa a altura Y do teleporte em vez de playerHeight.")]
    public bool useArrowY = false;

    [Header("Tempo e Clique")]
    [Tooltip("Tempo olhando fixo para teleportar sozinho (0 desativa o tempo automático).")]
    public float gazeDuration = 1.5f;

    [Tooltip("Permite clicar/tocar para teleportar na hora.")]
    public bool allowClickTeleport = true;

    private float gazeTimer = 0f;

    private void Awake()
    {
        PositionWhiteDot();
    }

    private void OnValidate()
    {
        PositionWhiteDot();
    }

    public void PositionWhiteDot()
    {
        if (whiteDotTransform == null) return;

        Vector3 targetPos = transform.position + Vector3.up * heightAboveTeleport;
        if (whiteDotTransform.parent == transform)
        {
            whiteDotTransform.localPosition = new Vector3(0f, heightAboveTeleport, 0f);
        }
        else
        {
            whiteDotTransform.position = targetPos;
        }
    }

    public void MovePlayerToArrow()
    {
        if (playerTransform == null)
        {
            GameObject foundPlayer = GameObject.Find("Player");
            if (foundPlayer != null)
                playerTransform = foundPlayer.transform;
        }

        if (playerTransform == null) return;

        float targetY = useArrowY ? transform.position.y : playerHeight;
        playerTransform.position = new Vector3(transform.position.x, targetY, transform.position.z);
        gazeTimer = 0f;
    }

    private void Update()
    {
        if (keepDotPositioned)
            PositionWhiteDot();

        if (gazeDuration <= 0f)
        {
            gazeTimer = 0f;
            return;
        }

        Camera cam = Camera.main;
        if (cam == null) return;

        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, 100f))
        {
            bool hitTeleport = hit.transform == transform || hit.transform.IsChildOf(transform);
            bool hitDot = whiteDotTransform != null &&
                          (hit.transform == whiteDotTransform || hit.transform.IsChildOf(whiteDotTransform));

            if (hitTeleport || hitDot)
            {
                gazeTimer += Time.deltaTime;
                if (gazeTimer >= gazeDuration)
                {
                    MovePlayerToArrow();
                }
                return;
            }
        }

        gazeTimer = 0f;
    }

    private void OnMouseDown()
    {
        if (!allowClickTeleport) return;
        MovePlayerToArrow();
    }
}
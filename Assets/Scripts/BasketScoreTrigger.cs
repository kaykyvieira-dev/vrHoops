using UnityEngine;

[RequireComponent(typeof(Collider))]
public class BasketScoreTrigger : MonoBehaviour
{
    [SerializeField] private float scoreCooldown = 1.0f;

    private float nextScoreTime;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (Time.time < nextScoreTime) return;

        if (other.GetComponentInParent<CardboardBallThrow>() == null) return;

        Rigidbody rb = other.attachedRigidbody;
        if (rb != null && rb.linearVelocity.y < 0f)
        {
            nextScoreTime = Time.time + scoreCooldown;

            if (ScoreManager.Instance != null)
                ScoreManager.Instance.AddPoint(1);
        }
    }
}
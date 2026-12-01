using Unity.Tutorials.Editor;
using Unity.VisualScripting;
using UnityEngine;

public class DistanceBasedValue : MonoBehaviour
{
    [Header("Ziel / Spieler")]
    [SerializeField] private Transform player;
    [SerializeField] private string playerTag = "Player";

    [Header("Distanzbereich (in World Units)")]
    [SerializeField] private float minDistance = 1f;
    [SerializeField] private float maxDistance = 10f;

    [Header("Wertverlauf")]
    [SerializeField] private bool increaseWithDistance = true;
    [SerializeField] private float valueAtMin = 0f;
    [SerializeField] private float valueAtMax = 1f;
    [SerializeField] private AnimationCurve curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

    public float CurrentValue { get; private set; }

    private void Awake()
    {
        if (player == null)
        {
            GameObject playerObject = GameObject.FindGameObjectWithTag(playerTag);
            if (playerObject != null)
            {
                player = playerObject.transform;
            }
            else
            {
                Debug.LogWarning($"No GameObject with tag '{playerTag}' found in the scene.");
            }
        }
    }

    private void Update()
    {
        if (player == null) return;

        // 2D-Distanz berechnen (ignoriert Z-Achse)
        float distance = Vector2.Distance(transform.position, player.position);

        // Distanz in 0..1 umrechnen
        float t = Mathf.InverseLerp(minDistance, maxDistance, distance);

        // Falls Wert mit größerer Distanz abnehmen soll, umkehren
        if (!increaseWithDistance)
        {
            t = 1f - t;
        }

        // Kurve anwenden und Zielwert interpolieren
        float curvedT = curve.Evaluate(t);
        CurrentValue = Mathf.Lerp(valueAtMin, valueAtMax, curvedT);

        ApplyValue(CurrentValue);

        Debug.Log($"Distanz: {distance:F2} | Wert: {CurrentValue:F2}");
    }
    private void ApplyValue(float value)
    {
        // Beispiel: Skalierung des Objekts anpassen
        transform.localScale = Vector3.one * Mathf.Max(0.02f, value);

        // Beispiel: Sprite-Alpha anpassen (SpriteRenderer nötig)
        // spriteRenderer.color = new Color(color.r, color.g, color.b, value);
    }

    private void OnDrawGizmosSelected()
    {
        // Hilfslinien im Scene-View zur schnellen Kontrolle der Radien
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, minDistance);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, maxDistance);
    }
}
// Start is called once before the first execution of Update after the MonoBehaviour is created

    // Update is called once per frame



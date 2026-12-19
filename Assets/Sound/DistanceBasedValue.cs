using Unity.Tutorials.Editor;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;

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
    [SerializeField] private float minVolume = 0f;
    [SerializeField] private float maxVolume = 1f;

    [SerializeField] private AnimationCurve curve = AnimationCurve.Linear(0f, 0f, 1f, 1f);
    [Header ("Sound-Zielskript")]
    //[SerializeField] private SoundSkript soundController;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private bool playIfNotPlaying = true;

    [Header("Stereo Pan (Links / Rechts)")]
    [SerializeField] private float panRange = 8f;
    [SerializeField] private bool invertPan = false;

    [Header("Vertikale Ausrichtung (Oben / Unten via Pitch)")]
    [SerializeField] private bool enableVerticalPitch = true;
    [SerializeField] private float verticalRange = 6f;
    [SerializeField] private float basePitch = 1f;
    [SerializeField] private float pitchOffset = 0.25f; // z. B. 0.75f bis 1.25f
    [SerializeField] private bool invertVertical = false;
    [SerializeField] private AnimationCurve verticalCurve = AnimationCurve.Linear(0f, 0f, 1f, 1f);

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
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                Debug.LogWarning("No SoundSkript component found on this GameObject.");
            }
        }
    }

    private void UpdateVerticalPitch(AudioSource targetAudioSource)
    {
        if (!enableVerticalPitch || targetAudioSource == null || player == null)
        {
            return;
        }

        float deltaY = transform.position.y - player.position.y;
        float safeRange = Mathf.Max(0.01f, verticalRange);

        // Normiert auf [-1, 1]: positiv = Gegner über dem Spieler, negativ = darunter
        float normalizedY = Mathf.Clamp(deltaY / safeRange, -1f, 1f);
        if (invertVertical)
        {
            normalizedY = -normalizedY;
        }

        // Betrag über AnimationCurve formen, Vorzeichen für Oben/Unten erhalten
        float sign = Mathf.Sign(normalizedY);
        float shapedMagnitude = verticalCurve.Evaluate(Mathf.Abs(normalizedY));
        float targetPitch = basePitch + sign * shapedMagnitude * pitchOffset;

        // AudioSource.pitch bleibt in Unity positiv (z. B. > 0.01f)
        targetAudioSource.pitch = Mathf.Max(0.01f, targetPitch);
    }

    private void Update()
    {
        if (player == null) return;

        // 2D-Distanz berechnen (ignoriert Z-Achse)
        float distance = Vector2.Distance(transform.position, player.position);

        // Distanz in 0..1 umrechnen
        float t = Mathf.InverseLerp(minDistance, maxDistance, distance);

        // Bei Annäherung soll der Sound meist lauter werden -> 1f - t
        if (!increaseWithDistance)
        {
            t = 1f - t;
        }
        float curvedT = curve.Evaluate(t);
        // Kurve anwenden und Zielwert interpolieren
        float targetVolume = Mathf.Clamp01(Mathf.Lerp(minVolume, maxVolume, curvedT));
        CurrentValue = targetVolume;
        audioSource.enabled = true;

        // Links (-1) / Rechts (+1) anhand der horizontalen Position zum Spieler berechnen
        float deltaX = transform.position.x - player.position.x;
        float pan = Mathf.Clamp(deltaX / Mathf.Max(0.01f, panRange), -1f, 1f);
        if (invertPan)
        {
            pan = -pan;
        }

        if (audioSource != null && audioSource.enabled && audioSource.gameObject.activeInHierarchy)
        {
            audioSource.volume = targetVolume;
            audioSource.panStereo = pan;

            if (playIfNotPlaying && audioSource.clip != null && !audioSource.isPlaying)
            {
                audioSource.Play();
            }
        }
        UpdateVerticalPitch(audioSource);

        if (playIfNotPlaying && !audioSource.isPlaying)
        {
            audioSource.Play();
        }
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



using System.Collections;
using UnityEngine;

// Small decaying camera offset. ArenaCamera changes only the zoom, so nothing overwrites the position.
public class CameraShake : MonoBehaviour
{
    private Vector3 home;
    private bool shaking;

    public void Shake(float time = 0.2f, float strength = 0.12f)
    {
        if (shaking) { StopAllCoroutines(); transform.localPosition = home; }
        home = transform.localPosition;
        StartCoroutine(ShakeRoutine(time, strength));
    }

    IEnumerator ShakeRoutine(float time, float strength)
    {
        shaking = true;
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            // Time does not advance on pause, so without this check the camera would tremble behind the pause menu.
            if (Time.timeScale > 0f)
            {
                float k = 1f - t / time; // 1 → 0: the shake decays
                transform.localPosition = home + (Vector3)(Random.insideUnitCircle * strength * k * k);
            }
            yield return null;
        }
        Stop();
    }

    void Stop()
    {
        if (!shaking) return;
        shaking = false;
        transform.localPosition = home;
    }

    void OnDisable() => Stop();
}

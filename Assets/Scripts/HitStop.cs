using System.Collections;
using UnityEngine;

// Freezes the game for a few hundredths of a second on a strong hit.
public class HitStop : MonoBehaviour
{
    private static HitStop active; // the one that is holding time at 0 right now

    public void Freeze(float seconds)
    {
        if (active != null || Time.timeScale == 0f) return; // already frozen or paused
        StartCoroutine(FreezeRoutine(seconds));
    }

    IEnumerator FreezeRoutine(float seconds)
    {
        active = this;
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(seconds); // WaitForSeconds would never end at timeScale 0
        Cancel();
    }

    // Ends the freeze now. Pause and result screens call it before they stop time themselves:
    // otherwise the end of the freeze would switch the paused game back on.
    public static void Cancel()
    {
        if (active == null) return;
        active.StopAllCoroutines();
        active = null;
        Time.timeScale = 1f;
    }

    // Disabled in the middle of a freeze: never leave the game frozen.
    void OnDisable() { if (active == this) Cancel(); }
}

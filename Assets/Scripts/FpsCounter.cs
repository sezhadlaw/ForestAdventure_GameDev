using TMPro;
using UnityEngine;

// On-screen FPS for the phone screenshot, with the ON/OFF label for the before/after video.
public class FpsCounter : MonoBehaviour
{
    public TMP_Text label;
    private float timer;
    private int frames, fps;

    void Update()
    {
        frames++;
        timer += Time.unscaledDeltaTime; // real time: right during hit stop
        if (timer < 0.5f) return;
        fps = Mathf.RoundToInt(frames / timer);
        frames = 0;
        timer = 0f;
        Show();
    }

    public void Show() => label.text = fps + " FPS   FX " + (JuiceManager.On ? "ON" : "OFF");
}

using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// The names match the prefabs in Assets/Resources/Fx.
public enum Fx { BossHit, BossDeath, PlayerHurt, PlayerDeath, Coin, Heal, Jump, Land, Shoot, Win }

// One entry point for every effect. Gameplay scripts call JuiceManager and never touch particles, the camera or time.
// Created before the first scene and kept between scenes, like SoundManager.
public class JuiceManager : MonoBehaviour
{
    public static JuiceManager Instance { get; private set; }

    // The before/after switch. When it is off every effect below does nothing and the Volume is disabled.
    public static bool On => Instance != null && SaveManager.Instance != null && SaveManager.Instance.Data.visualEffects;

    public Volume PostVolume { get; private set; }
    private HitStop hitStop;
    private ParticleSystem[] prefabs;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetInstance() => Instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if (Instance == null) new GameObject("Juice Manager").AddComponent<JuiceManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        hitStop = gameObject.AddComponent<HitStop>();

        string[] names = System.Enum.GetNames(typeof(Fx));
        prefabs = new ParticleSystem[names.Length];
        for (int i = 0; i < names.Length; i++) prefabs[i] = Resources.Load<ParticleSystem>("Fx/" + names[i]);

        // Global Volume: bloom, color adjustments and vignette for every scene.
        PostVolume = gameObject.AddComponent<Volume>();
        PostVolume.isGlobal = true;
        PostVolume.sharedProfile = Resources.Load<VolumeProfile>("Fx/ForestPostFX");
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start() => Refresh();

    void OnSceneLoaded(Scene scene, LoadSceneMode mode) => HitStop.Cancel();

    // Called when the switch changes or the save is reset.
    public static void Refresh()
    {
        if (Instance != null) Instance.PostVolume.enabled = On;
    }

    // Looping is off and Stop Action is Destroy in every prefab, so a burst removes itself.
    public static void Burst(Fx effect, Vector3 position)
    {
        if (!On) return;
        var prefab = Instance.prefabs[(int)effect];
        if (prefab != null) Instantiate(prefab, position, Quaternion.identity);
    }

    public static void Shake(float time, float strength)
    {
        if (!On || Camera.main == null) return;
        if (!Camera.main.TryGetComponent(out CameraShake shake)) shake = Camera.main.gameObject.AddComponent<CameraShake>();
        shake.Shake(time, strength);
    }

    public static void Freeze(float seconds)
    {
        if (On) Instance.hitStop.Freeze(seconds);
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Instance = null;
    }
}

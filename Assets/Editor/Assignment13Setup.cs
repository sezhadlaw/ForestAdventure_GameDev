using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Forest Adventure → Build Juice Assets: creates the particle prefabs, materials and the post-processing profile.
// Running it again resets them to the values below; they can also be tuned by hand in the Inspector.
public static class Assignment13Setup
{
    const string Folder = "Assets/Resources/Fx/";
    static Material glow, dust;

    [MenuItem("Forest Adventure/Build Juice Assets")]
    public static void Build()
    {
        Directory.CreateDirectory(Folder);
        var character = Asset<Material>("CharacterFxMaterial.mat", () => new Material(Shader.Find("Forest Adventure/CharacterFx")));
        character.SetFloat("_FlashAmount", 0);
        character.SetFloat("_Dissolve", 0);
        character.SetColor("_FlashColor", new Color(2f, 2f, 2f, 1));
        character.SetColor("_EdgeColor", new Color(3f, 0.8f, 0.1f, 1));
        EditorUtility.SetDirty(character);
        glow = ParticleMaterial("FxGlow.mat", true, 1.6f);  // additive and brighter than 1, so only effects reach the bloom threshold
        dust = ParticleMaterial("FxDust.mat", false, 1f);   // normal alpha blending

        Color gold = new Color(1f, 0.6f, 0.1f), orange = new Color(1f, 0.34f, 0.06f), red = new Color(1f, 0.12f, 0.08f);
        Color green = new Color(0.12f, 1f, 0.2f), earth = new Color(0.78f, 0.66f, 0.5f), grey = new Color(0.9f, 0.86f, 0.76f);
        //              count  life          speed       size            gravity arc radius
        Burst("BossHit",     glow, 18, 0.2f, 0.45f, 4f, 9f,   0.07f, 0.17f, 0.5f, 360, 0.05f, gold, orange);
        Burst("BossDeath",   glow, 40, 0.4f, 0.8f,  2f, 8f,   0.08f, 0.2f,  0f,   360, 0.6f,  gold, orange);
        Burst("PlayerHurt",  glow, 14, 0.2f, 0.4f,  3f, 7f,   0.06f, 0.14f, 0.5f, 360, 0.1f,  red, orange);
        Burst("PlayerDeath", glow, 24, 0.3f, 0.7f,  1.5f, 5f, 0.07f, 0.16f, -0.2f, 360, 0.3f, red, gold);
        Burst("Coin",        glow, 12, 0.2f, 0.45f, 2f, 4.5f, 0.05f, 0.12f, 0f,   360, 0.1f,  gold, gold);
        Burst("Heal",        glow, 14, 0.35f, 0.6f, 1f, 2.5f, 0.06f, 0.13f, -0.4f, 180, 0.35f, green, green);
        Burst("Shoot",       glow, 6,  0.08f, 0.2f, 2f, 5f,   0.05f, 0.1f,  0f,   360, 0.02f, gold, orange);
        Burst("Jump",        dust, 6,  0.2f, 0.35f, 0.8f, 2f, 0.08f, 0.16f, 0f,   180, 0.25f, earth, grey);
        Burst("Land",        dust, 12, 0.25f, 0.45f, 1f, 3f,  0.08f, 0.2f,  0.1f, 180, 0.35f, earth, grey);
        var win = Burst("Win", dust, 45, 0.7f, 1.2f, 5f, 10f, 0.09f, 0.18f, 1.6f, 120, 0.3f, gold, gold);
        Confetti(win);
        Profile();
        AssetDatabase.SaveAssets();
        Debug.Log("JUICE_ASSETS: built");
    }

    static T Asset<T>(string file, System.Func<T> create) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(Folder + file);
        if (asset != null) return asset;
        asset = create();
        AssetDatabase.CreateAsset(asset, Folder + file);
        return asset;
    }

    // URP Particles Unlit, Transparent. No texture: square particles match the pixel art and cost little.
    static Material ParticleMaterial(string file, bool additive, float brightness)
    {
        var m = Asset<Material>(file, () => new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")));
        m.SetFloat("_Surface", 1);
        m.SetFloat("_Blend", additive ? 2 : 0);
        m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
        m.SetFloat("_ZWrite", 0);
        m.SetColor("_BaseColor", new Color(brightness, brightness, brightness, 1));
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = (int)RenderQueue.Transparent;
        EditorUtility.SetDirty(m);
        return m;
    }

    static GameObject Burst(string name, Material material, int count, float life0, float life1, float speed0, float speed1,
        float size0, float size1, float gravity, float arc, float radius, Color a, Color b)
    {
        var obj = new GameObject(name, typeof(ParticleSystem));
        var ps = obj.GetComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life0, life1);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed0, speed1);
        main.startSize = new ParticleSystem.MinMaxCurve(size0, size1);
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        main.gravityModifier = gravity;
        main.maxParticles = 50;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle; // flat ring in the 2D plane
        shape.radius = radius;
        shape.arc = arc;
        shape.rotation = new Vector3(0, 0, (180 - arc) / 2); // a half ring opens upwards

        var color = ps.colorOverLifetime;
        color.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 0.5f), new GradientAlphaKey(0, 1) });
        color.color = fade;
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0.1f));

        var renderer = obj.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.sortingOrder = 20; // characters are on 0–6
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        var prefab = PrefabUtility.SaveAsPrefabAsset(obj, Folder + name + ".prefab");
        Object.DestroyImmediate(obj);
        return prefab;
    }

    static void Confetti(GameObject prefab)
    {
        var colors = new Gradient { mode = GradientMode.Fixed };
        colors.SetKeys(new[]
        {
            new GradientColorKey(new Color(1f, 0.77f, 0.31f), 0.25f), new GradientColorKey(new Color(0.95f, 0.35f, 0.3f), 0.5f),
            new GradientColorKey(new Color(0.35f, 0.8f, 0.45f), 0.75f), new GradientColorKey(new Color(0.95f, 0.94f, 0.86f), 1f)
        }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) });
        var main = prefab.GetComponent<ParticleSystem>().main;
        main.startColor = new ParticleSystem.MinMaxGradient(colors) { mode = ParticleSystemGradientMode.RandomColor };
        PrefabUtility.SavePrefabAsset(prefab);
    }

    static void Profile()
    {
        var profile = Asset<VolumeProfile>("ForestPostFX.asset", ScriptableObject.CreateInstance<VolumeProfile>);
        var bloom = Override<Bloom>(profile);
        bloom.threshold.Override(1.05f); // above the white clouds: only HDR sparks, flash and dissolve edge glow
        bloom.intensity.Override(0.8f);
        bloom.scatter.Override(0.6f);
        bloom.highQualityFiltering.Override(false);
        bloom.downscale.Override(BloomDownscaleMode.Quarter);
        var color = Override<ColorAdjustments>(profile);
        color.contrast.Override(10);
        color.saturation.Override(5);
        color.colorFilter.Override(new Color(1f, 0.985f, 0.95f));
        var vignette = Override<Vignette>(profile);
        vignette.color.Override(new Color(0.02f, 0.07f, 0.08f));
        vignette.intensity.Override(0.24f);
        vignette.smoothness.Override(0.4f);
        EditorUtility.SetDirty(profile);
    }

    static T Override<T>(VolumeProfile profile) where T : VolumeComponent
    {
        if (profile.TryGet(out T component)) return component;
        component = profile.Add<T>();
        component.name = typeof(T).Name;
        AssetDatabase.AddObjectToAsset(component, profile);
        return component;
    }
}

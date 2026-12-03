using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class JuiceTests
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    static Type T(string name) => Assembly.Load("Assembly-CSharp").GetType(name, true);
    static Component Find(string name) => (Component)Object.FindFirstObjectByType(T(name));
    static object Call(object target, string method, params object[] args) => target.GetType().GetMethod(method, Any).Invoke(target, args);
    static void CallStatic(string type, string method, params object[] args) => T(type).GetMethod(method, Any).Invoke(null, args);
    static float Value(Component fx, string property) => (float)fx.GetType().GetProperty(property).GetValue(fx);
    static object Save => T("SaveManager").GetProperty("Instance").GetValue(null);
    static void Effects(bool on) => Call(Save, "SetVisuals", on, false);
    static void Damage(Component health, int amount) => health.GetType().GetMethod("TakeDamage", new[] { typeof(int) }).Invoke(health, new object[] { amount });
    static int Bursts() => Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Length;

    IEnumerator Load(int level)
    {
        Time.timeScale = 1;
        Effects(true);
        var data = Save.GetType().GetProperty("Data").GetValue(Save);
        var unlocked = (System.Collections.Generic.List<int>)data.GetType().GetField("unlockedLevels").GetValue(data);
        if (!unlocked.Contains(level)) unlocked.Add(level);
        T("LevelLoader").GetField("SelectedLevel").SetValue(null, level);
        yield return SceneManager.LoadSceneAsync("Game");
        yield return null;
        foreach (string enemy in new[] { "ForestGuard", "ForestShooter", "ForestCharger", "BossAttack" })
            foreach (Behaviour b in Object.FindObjectsByType(T(enemy), FindObjectsSortMode.None)) b.enabled = false;
    }

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        Assert.IsTrue((bool)Call(Save, "ResetProgress"));
        yield return SceneManager.LoadSceneAsync("MainMenu");
        Time.timeScale = 1;
    }

    [UnityTest]
    public IEnumerator EveryEffectIsAShortBurstThatRemovesItself()
    {
        yield return Load(1);
        foreach (var effect in Enum.GetValues(T("Fx")))
        {
            var prefab = Resources.Load<ParticleSystem>("Fx/" + effect);
            Assert.IsNotNull(prefab, effect + " prefab");
            Assert.IsFalse(prefab.main.loop);
            Assert.AreEqual(ParticleSystemStopAction.Destroy, prefab.main.stopAction);
            Assert.LessOrEqual(prefab.main.maxParticles, 50);
            CallStatic("JuiceManager", "Burst", effect, Vector3.zero);
        }
        yield return null;
        Assert.GreaterOrEqual(Bursts(), Enum.GetValues(T("Fx")).Length);
        yield return new WaitForSeconds(2f);
        Assert.AreEqual(0, Bursts(), "no particle objects are left behind");
    }

    [UnityTest]
    public IEnumerator HurtFlashesShakesFreezesAndEverythingReturns()
    {
        yield return Load(1);
        var camera = Camera.main.transform;
        Vector3 home = camera.localPosition;
        var health = Find("PlayerHealth");
        var fx = health.GetComponent(T("CharacterFx"));
        var sprite = health.GetComponentInChildren<SpriteRenderer>();
        var shared = sprite.sharedMaterial;
        Damage(health, 1);
        Assert.AreEqual(0f, Time.timeScale, "hit stop");
        Assert.AreEqual(1f, Value(fx, "FlashAmount"));
        Assert.Greater(Bursts(), 0);
        yield return new WaitForSecondsRealtime(0.12f);
        Assert.AreEqual(1f, Time.timeScale, "time returns to normal");
        bool moved = false;
        for (float t = 0; t < 0.6f; t += Time.deltaTime) { moved |= camera.localPosition != home; yield return null; }
        Assert.IsTrue(moved, "camera shakes");
        Assert.AreEqual(home, camera.localPosition, "camera returns");
        Assert.AreEqual(0f, Value(fx, "FlashAmount"));
        Assert.AreSame(shared, sprite.sharedMaterial, "no new material per hit");
    }

    [UnityTest]
    public IEnumerator PauseDuringHitStopStaysPaused()
    {
        yield return Load(1);
        Damage(Find("PlayerHealth"), 1);
        var ui = Find("AdventureUI");
        Call(ui, "ShowPause");
        Vector3 held = Camera.main.transform.localPosition;
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.AreEqual(0f, Time.timeScale, "the end of the freeze must not un-pause the game");
        Assert.AreEqual(held, Camera.main.transform.localPosition, "no shake behind the pause menu");
        Call(ui, "Resume");
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator SwitchOffDisablesEveryEffect()
    {
        yield return Load(1);
        var manager = Find("JuiceManager");
        var volume = manager.GetComponent<Volume>();
        Assert.IsTrue(volume.enabled);
        Assert.AreEqual(3, volume.sharedProfile.components.Count, "bloom, color adjustments, vignette");
        Effects(false);
        Assert.IsFalse(volume.enabled);
        Damage(Find("PlayerHealth"), 1);
        Assert.AreEqual(1f, Time.timeScale);
        Assert.AreEqual(0, Bursts());
        Assert.AreEqual(0f, Value(Find("PlayerHealth").GetComponent(T("CharacterFx")), "FlashAmount"));
    }

    [UnityTest]
    public IEnumerator DeathDissolvesThenShowsTheResult()
    {
        yield return Load(1);
        var health = Find("PlayerHealth");
        Damage(health, 99);
        yield return new WaitForSecondsRealtime(0.45f);
        var fx = health.GetComponent(T("CharacterFx"));
        Assert.That(Value(fx, "DissolveAmount"), Is.InRange(0.1f, 0.95f));
        Assert.IsNull(GameObject.Find("Modal"), "the result waits for the effect");
        yield return new WaitForSecondsRealtime(1f);
        Assert.AreEqual(1f, Value(fx, "DissolveAmount"));
        Assert.IsNotNull(GameObject.Find("Modal"));
        Assert.AreEqual(0f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator WinShowsConfettiBeforeTheResult()
    {
        yield return Load(1);
        var player = Find("PlayerController");
        foreach (Component coin in Object.FindObjectsByType(T("Coin"), FindObjectsSortMode.None))
            Call(coin, "OnTriggerEnter2D", player.GetComponent<Collider2D>());
        yield return null;
        Call(Find("LevelLoader"), "TryComplete");
        Assert.IsNotNull(GameObject.Find("Win(Clone)"), "confetti");
        Assert.IsNull(GameObject.Find("Modal"));
        var health = Find("PlayerHealth");
        int before = (int)health.GetType().GetProperty("Health").GetValue(health);
        Damage(health, 1);
        Assert.AreEqual(before, health.GetType().GetProperty("Health").GetValue(health), "no damage after the win");
        yield return new WaitForSecondsRealtime(1.5f);
        Assert.IsNotNull(GameObject.Find("Modal"));
        Assert.AreEqual(0f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator BossBurnsAwayAndIsDestroyed()
    {
        yield return Load(3);
        var boss = Find("BossHealth");
        Damage(boss, 99);
        Assert.IsFalse(boss.GetComponent<Collider2D>().enabled, "a dying boss cannot be touched");
        yield return new WaitForSecondsRealtime(1.2f);
        Assert.IsTrue(boss == null, "destroyed after the dissolve");
        Assert.AreEqual(1f, Time.timeScale);
    }
}

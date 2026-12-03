using System.Collections;
using UnityEngine;

// Drives the CharacterFx Shader Graph on a character: a white hit flash and a burning dissolve on death.
// One shared material for everybody; a MaterialPropertyBlock changes the values per renderer, so no material is ever created.
public class CharacterFx : MonoBehaviour
{
    public const float FlashTime = 0.08f;
    public const float DissolveTime = 0.7f;
    static readonly int FlashId = Shader.PropertyToID("_FlashAmount");
    static readonly int DissolveId = Shader.PropertyToID("_Dissolve");

    private SpriteRenderer[] sprites;
    private MaterialPropertyBlock block;
    public float FlashAmount { get; private set; }
    public float DissolveAmount { get; private set; }

    void Awake()
    {
        block = new MaterialPropertyBlock();
        sprites = GetComponentsInChildren<SpriteRenderer>();
        var material = Resources.Load<Material>("Fx/CharacterFxMaterial");
        foreach (var sprite in sprites) sprite.sharedMaterial = material;
    }

    public void Flash()
    {
        if (!JuiceManager.On || DissolveAmount > 0f) return;
        StopAllCoroutines();
        StartCoroutine(FlashRoutine());
    }

    IEnumerator FlashRoutine()
    {
        Set(1f, 0f);
        yield return new WaitForSeconds(FlashTime); // scaled time: holds longer during hit stop
        for (float a = 1f; a > 0f; a -= Time.deltaTime * 20f) { Set(a, 0f); yield return null; }
        Set(0f, 0f);
    }

    public void Dissolve(bool destroyAtEnd)
    {
        StopAllCoroutines();
        StartCoroutine(DissolveRoutine(destroyAtEnd));
    }

    IEnumerator DissolveRoutine(bool destroyAtEnd)
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime / DissolveTime)
        {
            Set(Mathf.Clamp01(1f - t * 6f), Mathf.Max(t, 0.01f)); // starts as a white flash, then burns away
            yield return null;
        }
        Set(0f, 1f);
        if (destroyAtEnd) Destroy(gameObject);
    }

    void Set(float flash, float dissolve)
    {
        FlashAmount = flash;
        DissolveAmount = dissolve;
        foreach (var sprite in sprites)
        {
            if (sprite == null) continue;
            sprite.GetPropertyBlock(block); // keeps the sprite texture
            block.SetFloat(FlashId, flash);
            block.SetFloat(DissolveId, dissolve);
            sprite.SetPropertyBlock(block);
        }
    }
}

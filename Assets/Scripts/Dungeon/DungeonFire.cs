using UnityEngine;

/// <summary>
/// A simple fire: one particle system of soft flames plus a flickering light.
/// Used by wall torches and the starter room's fire pit.
/// "scale" is the size of the fire: 1 = a torch, about 2.5 = a campfire.
/// </summary>
public static class DungeonFire
{
    public static void Fire(Transform parent, Vector3 at, float scale, float lightIntensity, float lightRange)
    {
        Transform fire = new GameObject("Fire").transform;
        fire.SetParent(parent, false);
        fire.localPosition = at;

        // ---- Flames ----
        GameObject flames = new GameObject("Flames");
        flames.transform.SetParent(fire, false);
        flames.transform.rotation = Quaternion.LookRotation(Vector3.up); // particles go along +Z, so point +Z up

        ParticleSystem ps = flames.AddComponent<ParticleSystem>();
        ps.GetComponent<ParticleSystemRenderer>().sharedMaterial = DungeonMaterials.FireParticles;

        var main = ps.main;
        main.prewarm = true;                                            // already burning when the game starts
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f * scale, 0.8f * scale);
        main.startSize = new ParticleSystem.MinMaxCurve(0.3f * scale, 0.5f * scale);
        main.startColor = new Color(1f, 0.6f, 0.2f);                    // orange

        var emission = ps.emission;
        emission.rateOverTime = 40f * scale;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 5f;
        shape.radius = 0.05f * scale * scale;

        // Shrink as they rise, so the fire comes to a point.
        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));

        // Fade out at the top.
        var color = ps.colorOverLifetime;
        color.enabled = true;
        var fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.4f, 0.2f), 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        color.color = fade;

        // ---- Light ----
        Light light = new GameObject("Fire Light").AddComponent<Light>();
        light.transform.SetParent(fire, false);
        light.transform.localPosition = new Vector3(0f, 0.3f * scale, 0f);
        light.type = LightType.Point;
        light.color = new Color(1f, 0.6f, 0.3f);
        light.range = lightRange;
        light.intensity = lightIntensity;
        light.renderMode = LightRenderMode.ForcePixel; // always lit per pixel, so every fire shows

        TorchFlicker flicker = light.gameObject.AddComponent<TorchFlicker>();
        flicker.baseIntensity = lightIntensity;
        flicker.flickerAmount = lightIntensity * 0.25f;
    }
}

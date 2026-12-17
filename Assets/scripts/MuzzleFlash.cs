using UnityEngine;

//makes a short yellow flash and light at the end of the barrel. the shotgun calls this each time it shoots.
public static class MuzzleFlash
{
    public static void Play(Vector3 position, Vector3 direction, Color color, float size)
    {
        GameObject go = new GameObject("MuzzleFlash");
        go.transform.position = position;

        if (direction.sqrMagnitude > 0.0001f)
            go.transform.rotation = Quaternion.LookRotation(direction);   //the cone points out of the barrel

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.duration = 0.05f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.03f, 0.08f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = new ParticleSystem.MinMaxGradient(color, Color.white);
        main.gravityModifier = 0f;
        main.maxParticles = 40;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 20) });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 25f;
        shape.radius = 0.02f;

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();

        //this project uses URP, so use the URP particle shader first
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");

        if (shader != null)
        {
            Material mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            renderer.material = mat;
        }

        //a short light so the world near the muzzle lights up too
        GameObject lightGo = new GameObject("MuzzleLight");
        lightGo.transform.position = position;

        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.range = 7f;
        light.intensity = 8f;

        ps.Play();
        Object.Destroy(go, 0.3f);
        Object.Destroy(lightGo, 0.07f);
    }
}

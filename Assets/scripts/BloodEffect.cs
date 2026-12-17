using UnityEngine;

//makes a small red blood burst where the shotgun hits an npc
public static class BloodEffect
{
    public static void Play(Vector3 position, Vector3 normal, Color color)
    {
        GameObject go = new GameObject("BloodBurst");
        go.transform.position = position + normal * 0.02f;

        if (normal.sqrMagnitude > 0.0001f)
            go.transform.rotation = Quaternion.LookRotation(normal);   //the cone points away from the hit

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.duration = 0.4f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
        main.startColor = new ParticleSystem.MinMaxGradient(color);
        main.gravityModifier = 1.2f;
        main.maxParticles = 100;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 30) });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 35f;
        shape.radius = 0.06f;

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

        ps.Play();
        Object.Destroy(go, 2.5f);
    }
}

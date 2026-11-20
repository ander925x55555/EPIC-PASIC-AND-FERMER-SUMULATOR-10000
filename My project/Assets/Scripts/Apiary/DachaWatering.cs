using System.Collections;
using UnityEngine;

public sealed class DachaWatering : MonoBehaviour
{
    private GameObject can;
    private ParticleSystem droplets;
    private Coroutine pour;

    public void SetModel(GameObject model, Material waterMaterial)
    {
        can = Instantiate(model, transform);
        can.SetActive(false);

        var effect = new GameObject("Брызги лейки");
        effect.transform.SetParent(transform, false);
        effect.SetActive(false);
        droplets = effect.AddComponent<ParticleSystem>();
        var main = droplets.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = .85f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.26f, .38f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.95f, 1.55f);
        main.startSize = new ParticleSystem.MinMaxCurve(.027f, .041f);
        main.gravityModifier = .9f;
        main.maxParticles = 60;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = droplets.emission;
        emission.rateOverTime = 36;
        var shape = droplets.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 13;
        shape.radius = .045f;

        effect.GetComponent<ParticleSystemRenderer>().sharedMaterial = waterMaterial;
        effect.SetActive(true);
    }

    // Воспроизводит только эффект. Сроки полива и пыльцу меняет FlowerBed.
    public void PourAt(Vector3 aboveFlowers)
    {
        if (pour != null) StopCoroutine(pour);
        pour = StartCoroutine(Pour(aboveFlowers));
    }

    private IEnumerator Pour(Vector3 aboveFlowers)
    {
        // Лейка наклоняется, а вода идёт от носика в сторону цветов.
        Vector3 position = aboveFlowers + new Vector3(-.43f, .52f, 0);
        can.transform.SetPositionAndRotation(position, Quaternion.identity);
        can.SetActive(true);
        var spout = can.transform.Find("Струя");

        const float total = 1.35f;
        float elapsed = 0f;
        droplets.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        while (elapsed < total)
        {
            float tilt = Mathf.Clamp01(elapsed * 8) * Mathf.Clamp01((total - elapsed) * 6);
            can.transform.rotation = Quaternion.Euler(0, 0, -35 * tilt);
            Vector3 source = spout.position;
            droplets.transform.SetPositionAndRotation(source, Quaternion.LookRotation(aboveFlowers - source));
            if (!droplets.isPlaying && elapsed < .12f) droplets.Play();
            yield return null;
            elapsed += Time.deltaTime;
        }

        can.SetActive(false);
        pour = null;
    }
}

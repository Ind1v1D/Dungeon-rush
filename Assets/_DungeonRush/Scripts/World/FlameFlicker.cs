using UnityEngine;

namespace DungeonRush.World
{
    /// <summary>Makes a torch flame (and its light) flicker. Cheap: one Perlin sample per frame.</summary>
    public class FlameFlicker : MonoBehaviour
    {
        public Light flameLight;
        private Vector3 baseScale;
        private float baseIntensity;
        private float seed;

        private void Awake()
        {
            baseScale = transform.localScale;
            if (flameLight != null) baseIntensity = flameLight.intensity;
            seed = transform.position.x * 3.1f + transform.position.z * 1.7f;
        }

        private void Update()
        {
            float n = Mathf.PerlinNoise(Time.time * 5f, seed);
            transform.localScale = new Vector3(baseScale.x, baseScale.y * (0.8f + n * 0.4f), baseScale.z);
            if (flameLight != null) flameLight.intensity = baseIntensity * (0.8f + n * 0.4f);
        }
    }
}

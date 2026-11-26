using UnityEngine;

namespace DungeonRush.Combat
{
    /// <summary>Fast fire-like flicker on a light.</summary>
    public class LightFlicker : MonoBehaviour
    {
        public float amount = 0.35f;
        public float speed = 12f;
        private Light l;
        private float baseIntensity;
        private float seed;

        private void Awake()
        {
            l = GetComponent<Light>();
            if (l != null) baseIntensity = l.intensity;
            seed = Random.value * 100f;
        }

        private void Update()
        {
            if (l == null) return;
            float n = Mathf.PerlinNoise(Time.time * speed, seed);
            l.intensity = baseIntensity * (1f - amount + n * amount * 2f);
        }
    }
}

using UnityEngine;
using DungeonRush.Combat;
using DungeonRush.Enemies;
using DungeonRush.Player;
using DungeonRush.Systems;

namespace DungeonRush.World
{
    /// <summary>
    /// Lava, fire puddles, eruptions: hurts whoever stands inside, on a tick.
    /// Rolling or Flame Dashing through is safe (i-frames). Can be cooled (Bellows) or toggled (vents).
    /// </summary>
    public class HazardZone : MonoBehaviour
    {
        public enum ShapeType { Box, Circle }

        public ShapeType shape = ShapeType.Box;
        public Vector3 size = new Vector3(4f, 1f, 4f);   // Box: local size; Circle: x = radius
        public float damagePerTick = 10f;
        public float tickInterval = 0.4f;
        public bool hurtsEnemies = true;
        public bool active = true;
        public Renderer surface;
        public Material hotMaterial;
        public Material coolMaterial;
        public float lifetime;   // > 0 for temporary puddles

        private float nextTick;
        private float age;

        public static HazardZone SpawnPuddle(Vector3 position, float radius, float lifetime, float damage)
        {
            var go = new GameObject("LavaPuddle");
            go.transform.position = new Vector3(position.x, 0f, position.z);
            var z = go.AddComponent<HazardZone>();
            z.shape = ShapeType.Circle;
            z.size = new Vector3(radius, 1f, radius);
            z.lifetime = lifetime;
            z.damagePerTick = damage;
            z.tickInterval = 0.5f;
            z.hurtsEnemies = false;

            GameObject disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(disc.GetComponent<Collider>());
            disc.transform.SetParent(go.transform, false);
            disc.transform.localPosition = Vector3.up * 0.02f;
            disc.transform.localScale = new Vector3(radius * 2f, 0.01f, radius * 2f);
            disc.GetComponent<Renderer>().sharedMaterial = GameAssets.Mat("Lava", new Color(1f, 0.35f, 0.05f), 3f);
            disc.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            z.surface = disc.GetComponent<Renderer>();
            return z;
        }

        public bool Contains(Vector3 p)
        {
            Vector3 local = transform.InverseTransformPoint(p);
            if (shape == ShapeType.Circle)
                return new Vector2(local.x, local.z).magnitude <= size.x && local.y < 2f && local.y > -1f;
            Vector3 half = size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.z) <= half.z && local.y < 2f && local.y > -1f;
        }

        public void SetActive(bool on)
        {
            active = on;
            if (surface != null)
            {
                Material m = on ? hotMaterial : coolMaterial;
                if (m != null) surface.sharedMaterial = m;
            }
        }

        private void Update()
        {
            if (lifetime > 0f)
            {
                age += Time.deltaTime;
                if (surface != null) surface.transform.localScale = new Vector3(size.x * 2f, 0.01f, size.x * 2f) * Mathf.Clamp01((lifetime - age) / 1f + 0.0f);
                if (age >= lifetime) { Destroy(gameObject); return; }
            }

            if (!active || Time.time < nextTick) return;
            nextTick = Time.time + tickInterval;

            PlayerController p = PlayerController.Instance;
            if (p != null && !p.IsDead && Contains(p.transform.position))
            {
                if (p.Health.TakeDamage(new DamageInfo(damagePerTick, gameObject, Vector3.zero, 0f, false, DamageKind.Hazard)))
                    Vfx.Burst(p.transform.position + Vector3.up * 0.3f, new Color(1f, 0.4f, 0.1f), 8, 3f);
            }

            if (!hurtsEnemies) return;
            foreach (EnemyBase e in EnemyBase.All)
            {
                if (e == null || !e.IsAlive || e is ImpEnemy) continue;   // imps are fire creatures
                if (Contains(e.transform.position))
                    e.Health.TakeDamage(new DamageInfo(damagePerTick, gameObject, Vector3.zero, 0f, false, DamageKind.Hazard));
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.3f, 0f, 0.4f);
            Gizmos.matrix = transform.localToWorldMatrix;
            if (shape == ShapeType.Box) Gizmos.DrawWireCube(Vector3.up * 0.5f, new Vector3(size.x, 1f, size.z));
            else Gizmos.DrawWireSphere(Vector3.zero, size.x);
        }
    }
}

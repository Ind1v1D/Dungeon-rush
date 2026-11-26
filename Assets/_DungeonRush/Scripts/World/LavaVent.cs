using System.Collections;
using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Combat;
using DungeonRush.Player;
using DungeonRush.Systems;

namespace DungeonRush.World
{
    /// <summary>
    /// A vent with a visible pulse: it glows (warning), then erupts in a column of fire.
    /// Runs on its own timer in the forge, or is fired in patterns by the Hollow King.
    /// </summary>
    public class LavaVent : MonoBehaviour
    {
        public bool autoCycle = true;
        public float period = 3.5f;
        public float offset;
        public float warningTime = 0.9f;
        public float eruptTime = 0.7f;
        public float radius = 1.3f;
        public float damage = 18f;
        public Renderer glow;
        public Light ventLight;

        private float timer;
        private Coroutine routine;
        private Material idleMat, warnMat, eruptMat;

        private void Awake()
        {
            idleMat = GameAssets.Mat("VentIdle", new Color(0.25f, 0.08f, 0.03f), 0.5f);
            warnMat = GameAssets.Mat("VentWarn", new Color(1f, 0.4f, 0.05f), 2f);
            eruptMat = GameAssets.Mat("Lava", new Color(1f, 0.35f, 0.05f), 3f);
            SetLook(idleMat, 0f);
            timer = -offset;
        }

        private void Update()
        {
            if (!autoCycle || routine != null) return;
            timer += Time.deltaTime;
            if (timer >= period)
            {
                timer = 0f;
                Erupt(0f);
            }
        }

        public void Erupt(float delay)
        {
            if (routine != null) return;
            routine = StartCoroutine(EruptRoutine(delay));
        }

        public void StopAll()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            autoCycle = false;
            SetLook(idleMat, 0f);
        }

        private IEnumerator EruptRoutine(float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            SetLook(warnMat, 1.5f);
            TelegraphMarker.Circle(transform.position, radius, warningTime);
            float t = 0f;
            while (t < warningTime)
            {
                t += Time.deltaTime;
                if (Random.value < 0.4f) Vfx.Puff(transform.position + Vector3.up * 0.2f, new Color(1f, 0.4f, 0.1f), 0.2f);
                yield return null;
            }

            SetLook(eruptMat, 4f);
            AudioManager.Play(Sfx.Fireball, 0.35f);
            t = 0f;
            bool hit = false;
            while (t < eruptTime)
            {
                t += Time.deltaTime;
                Vfx.Burst(transform.position + Vector3.up * 0.3f, new Color(1f, 0.45f, 0.1f), 3, 2f, 0.3f, 0.6f, 6f);
                if (!hit)
                {
                    PlayerController p = PlayerController.Instance;
                    if (p != null && !p.IsDead && CombatUtil.Flat(p.transform.position - transform.position).magnitude <= radius)
                        hit = p.Health.TakeDamage(new DamageInfo(damage, gameObject, Vector3.zero, 3f, false, DamageKind.Hazard));
                }
                yield return null;
            }
            SetLook(idleMat, 0f);
            routine = null;
        }

        private void SetLook(Material m, float light)
        {
            if (glow != null && m != null) glow.sharedMaterial = m;
            if (ventLight != null)
            {
                ventLight.enabled = light > 0f;
                ventLight.intensity = light;
            }
        }
    }
}

using UnityEngine;
using DungeonRush.Audio;
using DungeonRush.Cameras;
using DungeonRush.Combat;
using DungeonRush.Core;
using DungeonRush.Systems;
using DungeonRush.UI;

namespace DungeonRush.World
{
    /// <summary>
    /// Cracked wall or rubble that only a heavy attack can break (Act I, Cracked Chapel).
    /// Light hits just flash it and show a hint.
    /// </summary>
    public class BreakableWall : MonoBehaviour, IDamageable
    {
        public int debrisPieces = 10;
        public string hint = "It's cracked... a heavier blow might break it. [RMB]";
        public string persistentId;
        public string breakMessage;

        public bool IsDead { get; private set; }

        private DamageFlash flash;

        private void Awake()
        {
            TryGetComponent(out flash);
        }

        private void Start()
        {
            if (!string.IsNullOrEmpty(persistentId) && GameSession.HasFlag(persistentId))
            {
                IsDead = true;
                gameObject.SetActive(false);
            }
        }

        public bool TakeDamage(DamageInfo info)
        {
            if (IsDead) return false;

            if (!info.IsHeavy && info.Kind != DamageKind.Explosion)
            {
                if (flash != null) flash.Flash(new Color(0.8f, 0.8f, 0.9f), 0.06f);
                HudMessages.Toast(hint);
                return false;
            }

            Break(info.Direction);
            return true;
        }

        private void Break(Vector3 direction)
        {
            IsDead = true;
            if (!string.IsNullOrEmpty(persistentId)) GameSession.SetFlag(persistentId);
            IsoCameraFollow.Shake(0.4f, 0.25f);
            AudioManager.Play(Sfx.Break);
            if (!string.IsNullOrEmpty(breakMessage)) HudMessages.Toast(breakMessage);

            Renderer source = GetComponentInChildren<Renderer>();
            Material material = source != null ? source.sharedMaterial : null;
            Bounds bounds = source != null ? source.bounds : new Bounds(transform.position, Vector3.one);

            for (int i = 0; i < debrisPieces; i++)
            {
                GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = "Debris";
                piece.transform.position = bounds.center + Vector3.Scale(Random.insideUnitSphere, bounds.extents * 0.8f);
                piece.transform.rotation = Random.rotation;
                piece.transform.localScale = Vector3.one * Random.Range(0.25f, 0.55f);
                if (material != null) piece.GetComponent<Renderer>().sharedMaterial = material;

                Rigidbody body = piece.AddComponent<Rigidbody>();
                body.mass = 0.5f;
                body.AddForce(direction.normalized * 4f + Random.insideUnitSphere * 2f + Vector3.up * 2f, ForceMode.VelocityChange);
                Destroy(piece, 3f);
            }

            Vfx.Burst(bounds.center, new Color(0.6f, 0.6f, 0.65f), 30, 5f, 0.25f, 0.8f);
            gameObject.SetActive(false);
        }
    }
}

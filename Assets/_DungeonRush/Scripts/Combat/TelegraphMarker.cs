using UnityEngine;
using DungeonRush.Systems;

namespace DungeonRush.Combat
{
    /// <summary>
    /// Glowing shape on the floor that shows where an attack will land (pillar: readable combat).
    /// It fills up while the wind-up plays, so the player can see exactly when to roll.
    /// </summary>
    public class TelegraphMarker : MonoBehaviour
    {
        public enum Shape { Circle, Box }

        private Transform fill;
        private float duration;
        private float t;
        private Transform follow;
        private Vector3 followOffset;

        public static TelegraphMarker Circle(Vector3 position, float radius, float duration, Transform follow = null)
        {
            return Create(Shape.Circle, position, Quaternion.identity, new Vector2(radius * 2f, radius * 2f), duration, follow);
        }

        /// <summary>Rectangle starting at 'origin' and extending 'length' along 'direction'.</summary>
        public static TelegraphMarker Line(Vector3 origin, Vector3 direction, float length, float width, float duration)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.001f) direction = Vector3.forward;
            Quaternion rot = Quaternion.LookRotation(direction.normalized);
            Vector3 center = origin + direction.normalized * length * 0.5f;
            return Create(Shape.Box, center, rot, new Vector2(width, length), duration, null);
        }

        private static TelegraphMarker Create(Shape shape, Vector3 position, Quaternion rotation, Vector2 size, float duration, Transform follow)
        {
            var root = new GameObject("Telegraph");
            root.transform.SetPositionAndRotation(new Vector3(position.x, 0.03f, position.z), rotation);
            var marker = root.AddComponent<TelegraphMarker>();
            marker.duration = Mathf.Max(0.05f, duration);
            marker.follow = follow;
            if (follow != null) marker.followOffset = position - follow.position;

            PrimitiveType type = shape == Shape.Circle ? PrimitiveType.Cylinder : PrimitiveType.Cube;
            float thick = shape == Shape.Circle ? 0.01f : 0.02f;

            GameObject outline = GameObject.CreatePrimitive(type);
            Object.Destroy(outline.GetComponent<Collider>());
            outline.transform.SetParent(root.transform, false);
            outline.transform.localScale = new Vector3(size.x, thick, size.y);
            outline.GetComponent<Renderer>().sharedMaterial = GameAssets.Mat("TelegraphDim", new Color(0.35f, 0.04f, 0.02f), 0.6f);
            outline.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            GameObject fillGo = GameObject.CreatePrimitive(type);
            Object.Destroy(fillGo.GetComponent<Collider>());
            fillGo.transform.SetParent(root.transform, false);
            fillGo.transform.localPosition = Vector3.up * 0.01f;
            fillGo.GetComponent<Renderer>().sharedMaterial = GameAssets.Mat("Telegraph", new Color(1f, 0.25f, 0.05f), 2.5f);
            fillGo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            marker.fill = fillGo.transform;
            marker.fill.localScale = new Vector3(0f, thick, 0f);
            marker.size = size;
            marker.thick = thick;
            return marker;
        }

        private Vector2 size;
        private float thick;

        private void Update()
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / duration);
            fill.localScale = new Vector3(size.x * k, thick, size.y * k);
            if (follow != null)
            {
                Vector3 p = follow.position + followOffset;
                transform.position = new Vector3(p.x, 0.03f, p.z);
            }
            if (t >= duration) Destroy(gameObject);
        }

        public void Cancel()
        {
            if (this != null) Destroy(gameObject);
        }
    }
}

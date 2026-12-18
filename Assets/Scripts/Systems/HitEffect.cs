using UnityEngine;

/// <summary>
/// Lightweight procedural burst effect (no prefab or external sprite required).
/// Spawn via HitEffect.SpawnBurst(position, color, count).
/// </summary>
public class HitEffect : MonoBehaviour
{
    private static Sprite cachedPixelSprite;

    public static void SpawnBurst(Vector3 position, Color color, int count = 6, float speed = 4f, float lifetime = 0.28f, float size = 0.14f)
    {
        if (cachedPixelSprite == null)
        {
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color[] pixels = { Color.white, Color.white, Color.white, Color.white };
            tex.SetPixels(pixels);
            tex.Apply();
            cachedPixelSprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
        }

        GameObject host = new GameObject("HitBurst");
        host.transform.position = position;

        for (int i = 0; i < count; i++)
        {
            GameObject spark = new GameObject($"Spark_{i}");
            spark.transform.SetParent(host.transform, false);
            spark.transform.localScale = Vector3.one * size * Random.Range(0.7f, 1.3f);

            SpriteRenderer sr = spark.AddComponent<SpriteRenderer>();
            sr.sprite = cachedPixelSprite;
            sr.color = color;
            sr.sortingLayerName = "Foreground";
            sr.sortingOrder = 25;

            float angle = (i / (float)count) * Mathf.PI * 2f + Random.Range(-0.35f, 0.35f);
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed * Random.Range(0.5f, 1.25f);

            SparkParticle p = spark.AddComponent<SparkParticle>();
            p.Init(vel, lifetime * Random.Range(0.7f, 1.2f), color);
        }

        Object.Destroy(host, lifetime * 1.4f + 0.1f);
    }

    private class SparkParticle : MonoBehaviour
    {
        private Vector2 velocity;
        private float life;
        private float elapsed;
        private Color baseColor;
        private SpriteRenderer sr;

        public void Init(Vector2 vel, float lifetime, Color color)
        {
            velocity = vel;
            life = lifetime;
            baseColor = color;
            sr = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / life);

            transform.position += (Vector3)(velocity * Time.deltaTime);
            velocity *= 0.92f;
            velocity.y -= 9f * Time.deltaTime;

            if (sr != null)
            {
                Color c = baseColor;
                c.a = 1f - t;
                sr.color = c;
            }
        }
    }
}

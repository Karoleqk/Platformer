using UnityEngine;

/// <summary>
/// Smooth camera-relative parallax layer that tiles horizontally as the camera moves.
/// </summary>
public class ParallaxBackground : MonoBehaviour
{
    [SerializeField, Range(0f, 1f)] private float parallaxFactor = 0.25f;
    [SerializeField] private bool followVertical = true;
    [SerializeField, Range(0f, 1f)] private float verticalFactor = 0.08f;

    private Transform cam;
    private Vector3 startPos;
    private Vector3 camStartPos;
    private float spriteWidth;

    private void Start()
    {
        if (Camera.main != null)
        {
            cam = Camera.main.transform;
            camStartPos = cam.position;
        }

        startPos = transform.position;
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null && sr.sprite != null)
            spriteWidth = sr.bounds.size.x;
    }

    private void LateUpdate()
    {
        if (cam == null)
        {
            if (Camera.main != null)
            {
                cam = Camera.main.transform;
                camStartPos = cam.position;
            }
            return;
        }

        float deltaX = cam.position.x - camStartPos.x;
        float deltaY = cam.position.y - camStartPos.y;

        float distX = deltaX * parallaxFactor;
        float distY = followVertical ? deltaY * verticalFactor : 0f;

        transform.position = new Vector3(startPos.x + distX, startPos.y + distY, startPos.z);

        // Wrap horizontally if width is known (infinite scroll feel)
        if (spriteWidth > 0.1f)
        {
            float relativeX = cam.position.x - transform.position.x;
            if (relativeX > spriteWidth)
                startPos.x += spriteWidth;
            else if (relativeX < -spriteWidth)
                startPos.x -= spriteWidth;
        }
    }
}

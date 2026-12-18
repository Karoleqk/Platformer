using UnityEngine;

/// <summary>
/// Smooth 2D camera follow used when a level is loaded without Cinemachine's FollowPlayerCAM.
/// Automatically tracks Player.instance.
/// </summary>
public class SimpleCameraFollow : MonoBehaviour
{
    [SerializeField] private Vector3 offset = new Vector3(0f, 1.4f, -10f);
    [SerializeField] private float smoothSpeed = 6.5f;
    [SerializeField] private bool clampY = true;
    [SerializeField] private float minY = -6f;

    private Transform target;

    private void LateUpdate()
    {
        if (target == null)
        {
            if (Player.instance != null && Player.instance.gameObject.activeInHierarchy)
                target = Player.instance.transform;
            else
            {
                Player p = FindAnyObjectByType<Player>();
                if (p != null && p.gameObject.activeInHierarchy) target = p.transform;
            }
            return;
        }

        Vector3 desired = target.position + offset;
        if (clampY && desired.y < minY) desired.y = minY;
        desired.z = -10f;

        transform.position = Vector3.Lerp(transform.position, desired, Time.deltaTime * smoothSpeed);
    }

    public void SnapToTarget()
    {
        if (Player.instance == null) return;
        target = Player.instance.transform;
        Vector3 desired = target.position + offset;
        if (clampY && desired.y < minY) desired.y = minY;
        desired.z = -10f;
        transform.position = desired;
    }
}

using UnityEngine;

public class Castle : MonoBehaviour, IInteractable
{
    public void Interact()
    {
        GameManager.Instance.LoadLevel("Level1_1");
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        Player p = collision.GetComponent<Player>();
        if (p == null) p = collision.GetComponentInParent<Player>();
        if (p != null && GameHUD.Instance != null)
        {
            GameHUD.Instance.SetInteractPrompt("[E] Wejdź do zamku (Lokacja 1)");
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        Player p = collision.GetComponent<Player>();
        if (p == null) p = collision.GetComponentInParent<Player>();
        if (p != null && GameHUD.Instance != null)
        {
            GameHUD.Instance.SetInteractPrompt("");
        }
    }
}

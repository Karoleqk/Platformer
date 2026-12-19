using System.Collections.Generic;
using UnityEngine;

public class PlayerInteraction : MonoBehaviour
{
    private PlayerController playerController;
    private readonly List<IInteractable> nearbyInteractables = new List<IInteractable>();

    public IInteractable CurrentInteractableObject
    {
        get
        {
            CleanupNulls();
            return nearbyInteractables.Count > 0 ? nearbyInteractables[nearbyInteractables.Count - 1] : null;
        }
    }

    public bool HasInteractable => CurrentInteractableObject != null;

    private void Awake()
    {
        playerController = GetComponent<PlayerController>();
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;

        if (playerController != null && playerController.Controls.Interaction.Enter.WasPressedThisFrame())
        {
            CurrentInteractableObject?.Interact();
        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        IInteractable interactable = collision.GetComponent<IInteractable>();
        if (interactable == null) interactable = collision.GetComponentInParent<IInteractable>();

        if (interactable != null && !nearbyInteractables.Contains(interactable))
        {
            nearbyInteractables.Add(interactable);
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        IInteractable interactable = collision.GetComponent<IInteractable>();
        if (interactable == null) interactable = collision.GetComponentInParent<IInteractable>();

        if (interactable != null)
        {
            nearbyInteractables.Remove(interactable);
        }
    }

    private void CleanupNulls()
    {
        nearbyInteractables.RemoveAll(i => i == null || (i is MonoBehaviour mb && mb == null));
    }
}

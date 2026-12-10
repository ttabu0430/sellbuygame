using UnityEngine;

public abstract class Interactable : MonoBehaviour
{
    public abstract string GetPrompt();
    public abstract void Interact();
    public virtual void AltInteract() { }
    public virtual void Haggle() { } // F키 (카운터 흥정)
}

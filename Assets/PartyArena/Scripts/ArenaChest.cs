using UnityEngine;

public class ArenaChest : MonoBehaviour
{
    public Animator lid;

    public void OpenChest()
    {
        lid.ResetTrigger("Fechar");
        lid.SetTrigger("Abrir");
        ArenaSession.Instance.Sound(7);
    }

    public void ResetChest()
    {
        lid.ResetTrigger("Abrir");
        lid.SetTrigger("Fechar");
    }
}

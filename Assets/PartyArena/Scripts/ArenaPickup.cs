using UnityEngine;

public class ArenaPickup : MonoBehaviour
{
    public Transform visual;
    public int value;
    bool claimed;

    void Update() => visual.Rotate(0, 100 * Time.deltaTime, 0, Space.World);

    void OnTriggerEnter(Collider other)
    {
        if (claimed || !other.CompareTag("Player") || !ArenaGame.Current.Playing) return;
        claimed = true;
        ArenaGame.Current.Collect(this);
        gameObject.SetActive(false);
    }
}

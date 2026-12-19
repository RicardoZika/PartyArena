using UnityEngine;

public class ArenaZone : MonoBehaviour
{
    public int basketPoints;
    public bool water;
    public ArenaInteract portal;

    void OnTriggerEnter(Collider other)
    {
        var game = ArenaGame.Current;
        if (other.CompareTag("Player"))
        {
            if (water) game.Water();
            if (portal != null) portal.near = true;
        }
        if (basketPoints > 0 && other.TryGetComponent<ArenaBall>(out var ball) && ball.TryScore())
            game.ScoreBasket(basketPoints, transform.position);
    }

    void OnTriggerExit(Collider other)
    {
        if (portal != null && other.CompareTag("Player")) portal.near = false;
    }
}

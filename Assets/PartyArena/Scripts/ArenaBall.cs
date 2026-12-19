using UnityEngine;

public class ArenaBall : MonoBehaviour
{
    public Rigidbody body;
    bool scored;

    public bool TryScore()
    {
        if (scored || body.linearVelocity.y >= -.05f || !ArenaGame.Current.Playing) return false;
        scored = true;
        return true;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.relativeVelocity.magnitude > 3 && ArenaGame.Current.Playing)
            ArenaSession.Instance.Sound(7, .22f);
    }
}

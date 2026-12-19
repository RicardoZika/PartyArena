using UnityEngine;

public class ArenaWall : MonoBehaviour
{
    public bool penalised;
    public Rigidbody body;
    public void Advance(float speed) => body.MovePosition(body.position + Vector3.back * speed * Time.fixedDeltaTime);
}

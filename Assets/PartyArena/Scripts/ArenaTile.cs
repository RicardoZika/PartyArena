using System.Collections;
using UnityEngine;

public class ArenaTile : MonoBehaviour
{
    public Renderer surface;
    public Collider support;
    public int colourIndex;
    bool triggered;

    public void Crumble(Material warning, int debrisLayer, float delay)
    {
        if (triggered) return;
        triggered = true;
        StartCoroutine(Fall(warning, debrisLayer, delay));
    }

    IEnumerator Fall(Material warning, int debrisLayer, float delay)
    {
        surface.sharedMaterial = warning;
        ArenaSession.Instance.Sound(5, .5f);
        yield return new WaitForSeconds(delay);
        if (!ArenaGame.Current.Playing) yield break;
        support.enabled = false;
        var debris = Instantiate(surface.gameObject, surface.transform.position, surface.transform.rotation);
        debris.transform.localScale = surface.transform.lossyScale;
        debris.layer = debrisLayer;
        foreach (var collider in debris.GetComponentsInChildren<Collider>()) collider.enabled = false;
        debris.AddComponent<Rigidbody>().angularVelocity = new Vector3(1, .3f, 2);
        Destroy(debris, 2);
        ArenaGame.Current.Sparks(transform.position, warning.color, 11);
        gameObject.SetActive(false);
    }
}

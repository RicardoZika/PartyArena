using System.Collections.Generic;
using UnityEngine;

public class ArenaSession : MonoBehaviour
{
    public static ArenaSession Instance { get; private set; }
    public readonly HashSet<string> hubCoins = new HashSet<string>();
    public int Total { get; private set; }
    public AudioSource effects, music;
    public AudioClip ambience;
    public AudioClip[] sounds;

    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        music.clip = ambience;
        music.loop = true;
        music.Play();
    }

    public void Sound(int index, float volume = 1)
    {
        if (index >= 0 && index < sounds.Length && sounds[index] != null)
            effects.PlayOneShot(sounds[index], volume);
    }

    public int Record(int mode) => PlayerPrefs.GetInt("PartyArena.Record." + mode);

    public void AddHubCoin(string id, int points)
    {
        if (hubCoins.Add(id)) Total += points;
    }

    public void Submit(int mode, int points)
    {
        Total += points;
        if (points <= Record(mode)) return;
        PlayerPrefs.SetInt("PartyArena.Record." + mode, points);
        PlayerPrefs.Save();
    }
}

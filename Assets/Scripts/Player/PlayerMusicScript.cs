using System.Collections;
using UnityEngine;

public class PlayerMusicScript : MonoBehaviour
{
    public AudioClip[] musicFiles;
    void Start()
    {
        StartCoroutine(StartMusic());
    }

    private IEnumerator StartMusic()
    {
        while (true)
        {
            int index = Random.Range(0, musicFiles.Length);
            AudioClip clip = musicFiles[index];
            Debug.Log("Now playing: " + clip.name);
            AudioManager.instance.PlayMusic(clip, GameManagerScript.GetMaxMusicVolume());
            yield return new WaitForSeconds(clip.length);
        }
    }
}

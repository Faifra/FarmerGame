using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerShootSoundScript : MonoBehaviour
{
    public AudioClip[] shootFiles;

    private InputAction attackAction;

    void Start()
    {
        attackAction = InputSystem.actions.FindAction("Attack");
    }

    void Update()
    {
        if (attackAction.WasPressedThisFrame() && Time.timeScale != 0)
        {
            StartCoroutine(StartShoot());
        }
    }

    private IEnumerator StartShoot()
    {
        while (true)
        {
            int index = Random.Range(0, shootFiles.Length);
            AudioClip clip = shootFiles[index];
            AudioManager.instance.PlaySFX(clip, GameManagerScript.GetMaxSFXVolume());
            yield return new WaitForSeconds(clip.length);
            break;
        }
    }
}

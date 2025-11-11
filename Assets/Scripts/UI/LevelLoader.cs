using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelLoader : MonoBehaviour
{

    public int index = 0;

    [SerializeField] private Animator transition;
    [SerializeField] private float transitionTime = 1f;
    [SerializeField] private AudioSource buttonAudio; 
    [SerializeField] private AudioClip clickSound;

    public void LoadIndexLevel(int index)
    {
        StartCoroutine(LoadLevel(index));
    }

    public void LoadNextLevel()
    {
        StartCoroutine(LoadLevel(SceneManager.GetActiveScene().buildIndex + 1));
    }

    public void LoadPreviousLevel()
    {
        StartCoroutine(LoadLevel(SceneManager.GetActiveScene().buildIndex - 1));

    }

    void PlayButtonSound()
    {
        if (buttonAudio)
        {
            if (clickSound)
                buttonAudio.PlayOneShot(clickSound);
            else
                buttonAudio.Play();
        }
    }

    IEnumerator LoadLevel (int levelIndex)
    {
        transition.SetTrigger("start");
        PlayButtonSound();

        yield return new WaitForSeconds(transitionTime);

        SceneManager.LoadScene(levelIndex);
    }


}

using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    private static GameManager _instance;
    public static GameManager Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("GameManager");
                _instance = go.AddComponent<GameManager>();
                DontDestroyOnLoad(go);
            }
            return _instance;
        }
    }

    // Current session data
    private string currentSongName;
    private int currentScore;
    private int currentMaxCombo;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void SetSessionData(string songName, int score, int maxCombo)
    {
        currentSongName = songName;
        currentScore = score;
        currentMaxCombo = maxCombo;
    }

    public string GetCurrentSongName() => currentSongName;
    public int GetCurrentScore() => currentScore;
    public int GetCurrentMaxCombo() => currentMaxCombo;

    public bool IsTopScore()
    {
        List<ScoreEntry> scores = ScoreManager.Instance.GetTopScores();
        return scores.Count < 10 || currentScore > scores.Last().score;
    }
}
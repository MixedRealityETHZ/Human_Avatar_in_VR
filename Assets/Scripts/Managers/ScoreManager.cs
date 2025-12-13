using UnityEngine;
using System.Collections.Generic;
using System.Linq;

[System.Serializable]
public class ScoreEntry
{
    public string songName;
    public int score;
    public int maxCombo;
    //public string date;

    public ScoreEntry(string songName, int score, int maxCombo)
    {
        this.songName = songName;
        this.score = score;
        this.maxCombo = maxCombo;
        //this.date = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm");
    }
}

[System.Serializable]
public class ScoreData
{
    public List<ScoreEntry> scores = new List<ScoreEntry>();
}

public class ScoreManager : MonoBehaviour
{
    private static ScoreManager _instance;
    public static ScoreManager Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("ScoreManager");
                _instance = go.AddComponent<ScoreManager>();
                DontDestroyOnLoad(go);
            }
            return _instance;
        }
    }

    private const string SAVE_KEY = "HighScores";
    private ScoreData scoreData;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);
        LoadScores();
    }

    private void LoadScores()
    {
        string json = PlayerPrefs.GetString(SAVE_KEY, "");
        if (string.IsNullOrEmpty(json))
        {
            scoreData = new ScoreData();
        }
        else
        {
            scoreData = JsonUtility.FromJson<ScoreData>(json);
        }
    }

    private void SaveScores()
    {
        string json = JsonUtility.ToJson(scoreData);
        PlayerPrefs.SetString(SAVE_KEY, json);
        PlayerPrefs.Save();
    }

    public void AddScore(string songName, int score, int maxCombo)
    {
        ScoreEntry newEntry = new ScoreEntry(songName, score, maxCombo);
        scoreData.scores.Add(newEntry);

        // Sort by score descending
        scoreData.scores = scoreData.scores.OrderByDescending(s => s.score).ToList();

        // Keep only top 10
        if (scoreData.scores.Count > 10)
        {
            scoreData.scores = scoreData.scores.Take(10).ToList();
        }

        SaveScores();
    }

    public List<ScoreEntry> GetTopScores()
    {
        return new List<ScoreEntry>(scoreData.scores);
    }

    public void ClearScores()
    {
        scoreData.scores.Clear();
        SaveScores();
    }
}
using UnityEngine;
using TMPro;
using System.Collections.Generic;

[System.Serializable]
public class SongNameMapping
{
    public string internalName;
    public string displayName;
}

public class LeaderboardDisplay : MonoBehaviour
{
    [Header("UI Elements")]
    [SerializeField] private GameObject noScoresObject;
    [SerializeField] private TextMeshProUGUI songNamesText;
    [SerializeField] private TextMeshProUGUI scoresText;
    [SerializeField] private TextMeshProUGUI combosText;

    [Header("Song Name Mappings")]
    [SerializeField]
    private List<SongNameMapping> songNameMappings = new List<SongNameMapping>()
    {
        new SongNameMapping { internalName = "MySweetBanana", displayName = "My Sweet Banana" },
        new SongNameMapping { internalName = "Einstein", displayName = "Einstein" },
        new SongNameMapping { internalName = "Stay", displayName = "STAY" }
    };

    private void Start()
    {
        DisplayLeaderboard();
    }

    private void DisplayLeaderboard()
    {
        List<ScoreEntry> topScores = ScoreManager.Instance.GetTopScores();

        // Check if list is empty
        if (topScores.Count == 0)
        {
            noScoresObject.SetActive(true);
            songNamesText.gameObject.SetActive(false);
            scoresText.gameObject.SetActive(false);
            combosText.gameObject.SetActive(false);
            return;
        }

        // Hide "no scores" message and show columns
        noScoresObject.SetActive(false);
        songNamesText.gameObject.SetActive(true);
        scoresText.gameObject.SetActive(true);
        combosText.gameObject.SetActive(true);

        // Build the text for each column
        string songNamesColumn = "";
        string scoresColumn = "";
        string combosColumn = "";

        for (int i = 0; i < topScores.Count; i++)
        {
            ScoreEntry entry = topScores[i];

            // Map song name to display name
            string displayName = GetDisplayName(entry.songName);

            songNamesColumn += displayName;
            scoresColumn += entry.score.ToString("D6");
            combosColumn += entry.maxCombo.ToString(); // No leading zeros

            // Add newline if not the last entry
            if (i < topScores.Count - 1)
            {
                songNamesColumn += "\n";
                scoresColumn += "\n";
                combosColumn += "\n";
            }
        }

        // Set the text
        songNamesText.text = songNamesColumn;
        scoresText.text = scoresColumn;
        combosText.text = combosColumn;
    }

    private string GetDisplayName(string internalName)
    {
        // Find the mapping for this internal name
        SongNameMapping mapping = songNameMappings.Find(m => m.internalName == internalName);

        // Return the display name if found, otherwise return the internal name
        return mapping != null ? mapping.displayName : internalName;
    }
}
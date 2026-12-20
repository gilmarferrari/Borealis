using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Menu : MonoBehaviour
{
    public TextMeshProUGUI RecordScoreLabel;

    void Awake()
    {
        InitScenery();
    }

    void OnGUI()
    {
        
    }

    public void Restart()
    {
        InitScenery();
        SceneManager.LoadScene("In-Game");
    }

    public void MainMenu()
    {
        SceneManager.LoadScene("Main Menu");
    }

    private void InitScenery()
    {
        GameSettings.Init(GameSettings.Scenery, GameSettings.Difficulty);
        RecordScoreLabel.text = $"Record: {GameSettings.GetCurrentSceneryHighestScore()}";
    }
}

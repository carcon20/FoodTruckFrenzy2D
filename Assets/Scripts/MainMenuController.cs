using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    public Button easyButton;
    public Button mediumButton;
    public Button hardButton;

    public static int SelectedDifficulty { get; private set; } = 1;

    private void Start()
    {
        SelectDifficulty(SelectedDifficulty);
    }

    public void SelectEasy()
    {
        SelectDifficulty(0);
    }

    public void SelectMedium()
    {
        SelectDifficulty(1);
    }

    public void SelectHard()
    {
        SelectDifficulty(2);
    }

    private void SelectDifficulty(int difficulty)
    {
        SelectedDifficulty = difficulty;

        UpdateButton(easyButton, difficulty == 0);
        UpdateButton(mediumButton, difficulty == 1);
        UpdateButton(hardButton, difficulty == 2);
    }

    private void UpdateButton(Button button, bool selected)
    {
        if (button == null)
            return;

        Color color = selected
            ? new Color32(105, 145, 85, 255)
            : new Color32(185, 71, 53, 255);

        ColorBlock colors = button.colors;
        colors.normalColor = color;
        colors.highlightedColor = color * 1.1f;
        colors.selectedColor = color;
        colors.pressedColor = color * 0.85f;
        button.colors = colors;

        button.image.color = Color.white;
    }

    public void StartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("KitchenPrototype");
    }
}
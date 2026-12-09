using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    public Slider customerSlider;
    public TMP_Text customerCountText;

    public static int SelectedCustomerCount { get; private set; } = 1;

    private void Start()
    {
        if (customerSlider == null)
            return;

        customerSlider.minValue = 1;
        customerSlider.maxValue = 3;
        customerSlider.wholeNumbers = true;
        customerSlider.SetValueWithoutNotify(SelectedCustomerCount);

        customerSlider.onValueChanged.AddListener(UpdateCustomerCount);

        UpdateCustomerCount(customerSlider.value);
    }

    private void UpdateCustomerCount(float value)
    {
        SelectedCustomerCount = Mathf.Clamp(
            Mathf.RoundToInt(value), 1, 3
        );

        if (customerCountText != null)
        {
            customerCountText.text =
                "Customers at once: " + SelectedCustomerCount;
        }
    }

    public void StartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("KitchenPrototype");
    }

    private void OnDestroy()
    {
        if (customerSlider != null)
        {
            customerSlider.onValueChanged.RemoveListener(
                UpdateCustomerCount
            );
        }
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CharacterButtonUI : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text characterNameText;
    [SerializeField] private TMP_Text availabilityText;
    [SerializeField] private Image colorPreview;

    public Button SelectionButton => button;

    public void SetCharacterInfo(string characterName, Color characterColor)
    {
        characterNameText.text = characterName;
        colorPreview.color = characterColor;
    }

    public void SetAvailability(bool available, bool canSelect)
    {
        availabilityText.text = available ? "Available" : "Occupied";

        availabilityText.color = available
            ? new Color32(112, 217, 155, 255)
            : new Color32(240, 110, 110, 255);

        button.interactable = available && canSelect;
    }

    public void SetWaiting()
    {
        availabilityText.text = "Waiting...";
        availabilityText.color = Color.gray;
        button.interactable = false;
    }
}

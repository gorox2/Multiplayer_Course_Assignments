using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class CharacterSelectionUI : MonoBehaviour
{
    [SerializeField] private CharacterSelectionManager selectionManager;
    [SerializeField] private PlayerSpawner playerSpawner;
    [SerializeField] private GameSessionManager sessionManager;

    [SerializeField] private GameObject selectionPanel;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private CharacterButtonUI[] characterButtons;

    private UnityAction[] clickActions;

    private void Awake()
    {
        clickActions = new UnityAction[characterButtons.Length];

        for (int i = 0; i < characterButtons.Length; i++)
        {
            int characterId = i;

            clickActions[i] = () => SelectCharacter(characterId);

            if (playerSpawner.TryGetCharacterInfo(
                characterId,
                out string characterName,
                out Color characterColor))
            {
                characterButtons[i].SetCharacterInfo(
                    characterName, characterColor);
            }

            characterButtons[i].SetWaiting();
        }
    }

    private void OnEnable()
    {
        selectionManager.OnAvailabilityChanged += RefreshButtons;
        selectionManager.OnSelectionApproved += HandleApproval;
        selectionManager.OnSelectionRejected += HandleRejection;
        sessionManager.OnSessionChanged += HandleSessionChanged;

        for (int i = 0; i < characterButtons.Length; i++)
        {
            characterButtons[i].SelectionButton.onClick
                .AddListener(clickActions[i]);
        }

        if (sessionManager.IsGameEnded ||
            selectionManager.ApprovedCharacterId != -1)
        {
            selectionPanel.SetActive(false);
        }
        else
        {
            selectionPanel.SetActive(true);

            statusText.text =
                selectionManager.IsReady && sessionManager.IsReady
                ? "Choose an available character"
                : "Waiting for connection...";
        }

        RefreshButtons();
    }

    private void OnDisable()
    {
        selectionManager.OnAvailabilityChanged -= RefreshButtons;
        selectionManager.OnSelectionApproved -= HandleApproval;
        selectionManager.OnSelectionRejected -= HandleRejection;
        sessionManager.OnSessionChanged -= HandleSessionChanged;

        for (int i = 0; i < characterButtons.Length; i++)
        {
            characterButtons[i].SelectionButton.onClick
                .RemoveListener(clickActions[i]);
        }
    }

    private void HandleSessionChanged()
    {
        if (sessionManager.IsGameEnded)
        {
            selectionPanel.SetActive(false);
            return;
        }

        RefreshButtons();
    }

    private void RefreshButtons()
    {
        if (sessionManager.IsGameEnded)
        {
            selectionPanel.SetActive(false);
            return;
        }

        if (!selectionManager.IsReady || !sessionManager.IsReady)
        {
            foreach (CharacterButtonUI characterButton in characterButtons)
            {
                characterButton.SetWaiting();
            }

            statusText.text = "Waiting for connection...";
            return;
        }

        if (statusText.text == "Waiting for connection...")
        {
            statusText.text = "Choose an available character";
        }

        bool canSelect = !selectionManager.IsRequestPending
            && selectionManager.ApprovedCharacterId == -1;

        for (int i = 0; i < characterButtons.Length; i++)
        {
            bool available = selectionManager.IsCharacterAvailable(i);

            characterButtons[i].SetAvailability(available, canSelect);
        }
    }

    private void SelectCharacter(int characterId)
    {
        if (!sessionManager.IsReady ||
            sessionManager.IsGameEnded ||
            !selectionManager.IsReady ||
            selectionManager.IsRequestPending ||
            selectionManager.ApprovedCharacterId != -1 ||
            !selectionManager.IsCharacterAvailable(characterId))
        {
            return;
        }

        statusText.text = "Requesting character...";

        selectionManager.RequestCharacter(characterId);

        RefreshButtons();
    }

    private void HandleApproval(int characterId, int spawnPointIndex)
    {
        selectionPanel.SetActive(false);
    }

    private void HandleRejection(int characterId, string reason)
    {
        if (sessionManager.IsGameEnded)
        {
            selectionPanel.SetActive(false);
            return;
        }

        statusText.text = reason;

        RefreshButtons();
    }
}
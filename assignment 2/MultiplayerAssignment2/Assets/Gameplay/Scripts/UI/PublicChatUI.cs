using System.Collections.Generic;
using System.Linq;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PublicChatUI : MonoBehaviour
{
    [SerializeField] private PublicChatManager chatManager;
    [SerializeField] private GameSessionManager sessionManager;
    [SerializeField] private PlayerSpawner playerSpawner;

    [SerializeField] private GameObject chatPanel;
    [SerializeField] private TMP_InputField messageInputField;
    [SerializeField] private Button sendButton;
    [SerializeField] private ScrollRect messageScrollView;
    [SerializeField] private Transform messageContent;
    [SerializeField] private TMP_Text messagePrefab;
    [SerializeField] private TMP_Dropdown recipientDropdown;

    private bool inputBlocked;

    private readonly List<PlayerRef> recipients =
        new List<PlayerRef>();

    private void Awake()
    {
        messageInputField.characterLimit =
            PublicChatManager.MAX_MESSAGE_LENGTH;

        recipients.Add(PlayerRef.None);

        recipientDropdown.ClearOptions();

        recipientDropdown.AddOptions(
            new List<string> { "Everyone" });

        chatPanel.SetActive(false);
    }

    private void OnEnable()
    {
        chatManager.OnMessageReceived += DisplayMessage;
        sessionManager.OnSessionChanged += RefreshVisibility;

        sendButton.onClick.AddListener(SendMessage);
        messageInputField.onSubmit.AddListener(HandleSubmit);
    }

    private void OnDisable()
    {
        chatManager.OnMessageReceived -= DisplayMessage;
        sessionManager.OnSessionChanged -= RefreshVisibility;

        sendButton.onClick.RemoveListener(SendMessage);
        messageInputField.onSubmit.RemoveListener(HandleSubmit);

        SetInputBlocked(false);
    }

    private void Update()
    {
        RefreshVisibility();

        if (chatPanel.activeSelf)
            RefreshRecipients();

        bool canSend =
            chatPanel.activeSelf &&
            chatManager.IsReady;

        sendButton.interactable =
            canSend &&
            !string.IsNullOrWhiteSpace(
                messageInputField.text);

        SetInputBlocked(
            chatPanel.activeSelf &&
            (messageInputField.isFocused ||
             recipientDropdown.IsExpanded));
    }

    private void RefreshVisibility()
    {
        bool shouldShow =
            chatManager.IsReady &&
            sessionManager.IsReady &&
            !sessionManager.IsGameEnded &&
            playerSpawner.LocalPlayerObject != null &&
            playerSpawner.LocalPlayerObject.IsValid;

        if (chatPanel.activeSelf == shouldShow)
            return;

        if (!shouldShow)
        {
            messageInputField.DeactivateInputField();
            recipientDropdown.Hide();

            SetInputBlocked(false);
        }

        chatPanel.SetActive(shouldShow);
    }

    private void RefreshRecipients()
    {
        List<PlayerRef> updatedRecipients =
            new List<PlayerRef> { PlayerRef.None };

        updatedRecipients.AddRange(
            chatManager.GetAvailableRecipients());

        if (recipients.SequenceEqual(updatedRecipients))
            return;

        PlayerRef selectedRecipient =
            GetSelectedRecipient();

        recipientDropdown.Hide();

        recipients.Clear();
        recipients.AddRange(updatedRecipients);

        List<string> options =
            new List<string> { "Everyone" };

        for (int i = 1; i < recipients.Count; i++)
        {
            options.Add(
                $"Player {recipients[i].PlayerId}");
        }

        recipientDropdown.ClearOptions();
        recipientDropdown.AddOptions(options);

        int selectedIndex =
            recipients.IndexOf(selectedRecipient);

        if (selectedIndex < 0)
        {
            messageInputField.text = string.Empty;
            selectedIndex = 0;
        }

        recipientDropdown.SetValueWithoutNotify(
            selectedIndex);

        recipientDropdown.RefreshShownValue();
    }

    private PlayerRef GetSelectedRecipient()
    {
        int index = recipientDropdown.value;

        if (index < 0 || index >= recipients.Count)
            return PlayerRef.None;

        return recipients[index];
    }

    private void SetInputBlocked(bool blocked)
    {
        if (inputBlocked == blocked)
            return;

        inputBlocked = blocked;

        playerSpawner.SetGameplayInputBlocked(blocked);
    }

    private void HandleSubmit(string message)
    {
        SendMessage();
    }

    private void SendMessage()
    {
        if (!chatPanel.activeSelf)
            return;

        string message = messageInputField.text.Trim();

        PlayerRef recipient =
            GetSelectedRecipient();

        if (!chatManager.SendMessage(message, recipient))
            return;

        messageInputField.text = string.Empty;
        messageInputField.DeactivateInputField();
    }

    private void DisplayMessage(
        PlayerRef sender,
        PlayerRef recipient,
        int characterId,
        string message)
    {
        if (sessionManager.IsGameEnded)
            return;

        TMP_Text newMessage =
            Instantiate(messagePrefab, messageContent);

        newMessage.richText = false;

        PlayerRef localPlayer =
            chatManager.Runner.LocalPlayer;

        if (recipient == PlayerRef.None)
        {
            newMessage.text =
                $"Player {sender.PlayerId}: {message}";
        }
        else if (sender == localPlayer)
        {
            newMessage.text =
                $"[Private to Player {recipient.PlayerId}]: {message}";
        }
        else
        {
            newMessage.text =
                $"[Private from Player {sender.PlayerId}]: {message}";
        }

        if (playerSpawner.TryGetCharacterInfo(
            characterId,
            out string characterName,
            out Color characterColor))
        {
            newMessage.color = characterColor;
        }

        Canvas.ForceUpdateCanvases();

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            messageContent as RectTransform);

        messageScrollView.verticalNormalizedPosition = 0f;
    }
}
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

    private bool inputBlocked;

    private void Awake()
    {
        messageInputField.characterLimit =
            PublicChatManager.MAX_MESSAGE_LENGTH;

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

        bool canSend = chatPanel.activeSelf &&
                       chatManager.IsReady;

        sendButton.interactable = canSend &&
            !string.IsNullOrWhiteSpace(messageInputField.text);

        SetInputBlocked(
            chatPanel.activeSelf && messageInputField.isFocused
        );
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
            SetInputBlocked(false);
        }

        chatPanel.SetActive(shouldShow);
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

        if (!chatManager.SendMessage(message))
            return;

        messageInputField.text = string.Empty;

        messageInputField.DeactivateInputField();
    }

    private void DisplayMessage(PlayerRef sender, string message)
    {
        if (sessionManager.IsGameEnded)
            return;

        TMP_Text newMessage =
            Instantiate(messagePrefab, messageContent);

        newMessage.richText = false;

        newMessage.text =
            $"Player {sender.PlayerId}: {message}";

        Canvas.ForceUpdateCanvases();

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            messageContent as RectTransform
        );

        messageScrollView.verticalNormalizedPosition = 0f;
    }
}
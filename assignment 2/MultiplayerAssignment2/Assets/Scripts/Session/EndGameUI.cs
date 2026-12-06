using System;
using Fusion;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class EndGameUI : MonoBehaviour
{
    [Header("Session")]
    [SerializeField] private GameSessionManager sessionManager;

    [Header("UI")]
    [SerializeField] private Button endGameButton;
    [SerializeField] private GameObject endGamePanel;
    [SerializeField] private Button returnToMenuButton;
    [SerializeField] private GameObject characterSelectionPanel;

    private bool isLeaving;

    private void OnEnable()
    {
        sessionManager.OnSessionChanged += RefreshUI;

        RefreshUI();
    }

    private void OnDisable()
    {
        if (sessionManager != null)
            sessionManager.OnSessionChanged -= RefreshUI;
    }

    private void RefreshUI()
    {
        bool gameEnded = sessionManager.IsGameEnded;

        endGameButton.gameObject.SetActive(
            sessionManager.CanEndGame
        );

        endGamePanel.SetActive(gameEnded);

        returnToMenuButton.interactable = !isLeaving;

        if (gameEnded && characterSelectionPanel != null)
            characterSelectionPanel.SetActive(false);

        if (gameEnded)
            BlockGameplayInput();
    }

    public void EndGame()
    {
        sessionManager.EndGame();
    }

    public async void ReturnToMenu()
    {
        if (isLeaving || !sessionManager.IsGameEnded)
            return;

        isLeaving = true;
        returnToMenuButton.interactable = false;

        NetworkRunner runner = sessionManager.Runner;

        try
        {
            await runner.Shutdown();

            SceneManager.LoadScene("MainMenu");
        }
        catch (Exception exception)
        {
            Debug.LogException(exception);

            if (this != null)
            {
                isLeaving = false;
                RefreshUI();
            }
        }
    }

    private void BlockGameplayInput()
    {
        PlayerCharacter[] characters = FindObjectsByType<PlayerCharacter>();

        foreach (PlayerCharacter character in characters)
        {
            if (character.Object != null &&
                character.Runner == sessionManager.Runner &&
                character.Object.HasStateAuthority)
            {
                character.SetGameplayInputBlocked(true);
            }
        }
    }
}
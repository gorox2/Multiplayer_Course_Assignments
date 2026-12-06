using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class WaitingRoomUI : MonoBehaviour, INetworkRunnerCallbacks
{
    [Header("Room UI")]
    [SerializeField] private TMP_Text playerCountText;
    [SerializeField] private TMP_Text playerEntryPrefab;
    [SerializeField] private Transform playerListContent;
    [SerializeField] private Button startGameButton;
    [SerializeField] private Button leaveRoomButton;

    private NetworkRunner runner;
    private bool isLoadingScene;
    private bool isLeaving;

    private const string GAME_SCENE_NAME = "GameScene";
    private const string MAIN_MENU_SCENE_NAME = "MainMenu";

    private void Start()
    {
        runner = NetworkRunner.GetRunnerForScene(
            SceneManager.GetActiveScene()
        );

        if (runner == null)
        {
            Debug.LogError("NetworkRunner not found.");
            startGameButton.interactable = false;
            leaveRoomButton.interactable = false;
            return;
        }

        runner.AddCallbacks(this);

        RefreshPlayerList();
    }

    private void RefreshPlayerList()
    {
        foreach (Transform entry in playerListContent)
        {
            entry.gameObject.SetActive(false);
            Destroy(entry.gameObject);
        }

        int playerCount = 0;

        foreach (PlayerRef player in runner.ActivePlayers)
        {
            TMP_Text entry = Instantiate(
                playerEntryPrefab,
                playerListContent
            );

            entry.text = "Player " + player.PlayerId;

            if (player == runner.LocalPlayer)
                entry.text += " (You)";

            playerCount++;
        }

        playerCountText.text =
            $"Players: {playerCount}/{runner.SessionInfo.MaxPlayers}";

        startGameButton.interactable =
            runner.IsSceneAuthority &&
            !isLoadingScene &&
            !isLeaving;
    }

    public void StartGame()
    {
        if (runner == null || !runner.IsRunning)
            return;

        if (!runner.IsSceneAuthority)
            return;

        if (isLoadingScene || isLeaving)
            return;

        isLoadingScene = true;
        startGameButton.interactable = false;
        leaveRoomButton.interactable = false;

        runner.LoadScene(
            GAME_SCENE_NAME,
            LoadSceneMode.Single
        );
    }

    public async void LeaveRoom()
    {
        if (runner == null || isLeaving || isLoadingScene)
            return;

        isLeaving = true;

        startGameButton.interactable = false;
        leaveRoomButton.interactable = false;

        await runner.Shutdown();

        SceneManager.LoadScene(MAIN_MENU_SCENE_NAME);
    }

    public void OnPlayerJoined(NetworkRunner source, PlayerRef player)
    {
        if (source == runner)
            RefreshPlayerList();
    }

    public void OnPlayerLeft(NetworkRunner source, PlayerRef player)
    {
        if (source == runner)
            RefreshPlayerList();
    }

    private void OnDestroy()
    {
        if (runner != null)
            runner.RemoveCallbacks(this);
    }

    // Remaining Fusion callbacks

    public void OnConnectedToServer(NetworkRunner source) { }

    public void OnDisconnectedFromServer(NetworkRunner source, NetDisconnectReason reason) { }

    public void OnConnectRequest(NetworkRunner source, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token) { }

    public void OnConnectFailed(NetworkRunner source, NetAddress address, NetConnectFailedReason reason) { }

    public void OnInput(NetworkRunner source, NetworkInput input) { }

    public void OnInputMissing(NetworkRunner source, PlayerRef player, NetworkInput input) { }

    [Obsolete]
    public void OnUserSimulationMessage(NetworkRunner source, SimulationMessagePtr message) { }

    public void OnCustomAuthenticationResponse(NetworkRunner source, Dictionary<string, object> data) { }

    public void OnHostMigration(NetworkRunner source, HostMigrationToken token) { }

    public void OnSceneLoadStart(NetworkRunner source) { }

    public void OnSceneLoadDone(NetworkRunner source) { }

    public void OnShutdown(NetworkRunner source, ShutdownReason reason) { }

    public void OnSessionListUpdated(NetworkRunner source, List<SessionInfo> sessions) { }

    public void OnObjectEnterAOI(NetworkRunner source, NetworkObject obj, PlayerRef player) { }

    public void OnObjectExitAOI(NetworkRunner source, NetworkObject obj, PlayerRef player) { }

    public void OnReliableDataReceived(NetworkRunner source, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) { }

    public void OnReliableDataProgress(NetworkRunner source, PlayerRef player, ReliableKey key, float progress) { }
}

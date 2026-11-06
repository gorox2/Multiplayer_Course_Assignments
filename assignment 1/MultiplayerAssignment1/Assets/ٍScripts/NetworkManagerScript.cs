using Fusion;
using Fusion.Sockets;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class NetworkManagerScript : MonoBehaviour, INetworkRunnerCallbacks
{
    [SerializeField] GameObject lobbyConnectPanel; // enabled before connecting to Lobby
    [SerializeField] GameObject sessionConnectPanel; // its enabled when player is in Lobby
    [SerializeField] GameObject roomPanel;

    [SerializeField] private NetworkRunner runner;

    [SerializeField]
    private TMP_Dropdown availableRoomsDropdown;
    private List<SessionInfo> availableRooms = new List<SessionInfo>();

    [SerializeField] private TMP_Dropdown lobbyDropdown;
    [SerializeField] private TMP_InputField playerNameInput;

    [SerializeField] private TMP_InputField maxPlayersInput;
    [SerializeField] private int defaultMaxPlayers;
    [SerializeField] private TMP_InputField sessionNameInput;
    [SerializeField] private TMP_Text InvalidText;

    [SerializeField] private TMP_Text roomNameText;
    [SerializeField] private TMP_Text playersListText;

    bool isConnecting = false;

    private void Start()
    {
        lobbyConnectPanel.SetActive(true);
        sessionConnectPanel.SetActive(false);
        roomPanel.SetActive(false); 
        InvalidText.text = "";
        runner.AddCallbacks(this);
    }
    private void OnDestroy()
    {
        if (runner != null)
        {
            runner.RemoveCallbacks(this);
        }
    }


    public async void JoinLobby()
    {
        Debug.Log("Trying to join lobby...");

        string selectedLobbyName = lobbyDropdown.options[lobbyDropdown.value].text;

        StartGameResult result = await runner.JoinSessionLobby(SessionLobby.Custom, lobbyID: selectedLobbyName);

        if (result.Ok)
        {
            lobbyConnectPanel.SetActive(false);
            sessionConnectPanel.SetActive(true);


            Debug.Log($"Joined lobby: {runner.LobbyInfo.Name}");
        }
        else
        {
            Debug.LogError($"Failed to join lobby: {result.ShutdownReason}");
        }
    }

    public async void CreateRoom()
    {
        if (isConnecting || runner.IsRunning)
        {
            Debug.Log("Connected or Connecting to Room...");
            return;
        }

        if (string.IsNullOrWhiteSpace(sessionNameInput.text)) 
        {
            InvalidText.text = "Enter the session's name";
            return;
        }

        foreach (SessionInfo room in availableRooms)
        {
            if (room.Name == sessionNameInput.text)
            {
                InvalidText.text = "Room already Created!";
                return;
            }
        }

        int maxPlayers;
        if (string.IsNullOrEmpty(maxPlayersInput.text))
        {
            maxPlayers = defaultMaxPlayers;
        }
        else
        {
            maxPlayers = int.Parse(maxPlayersInput.text);
        }


        string sessionName = sessionNameInput.text;
        isConnecting = true;


        StartGameArgs args = new StartGameArgs { GameMode = GameMode.Shared, SessionName = sessionName, PlayerCount = maxPlayers };

        Debug.Log("Trying to Connect...!");

        try
        {
            StartGameResult result = await runner.StartGame(args);
            if (result.Ok)
            {
                OpenRoomPanel();
                Debug.Log($"Connected To Room!, Room Name: {runner.SessionInfo.Name}");
            }
            else
            {
                Debug.LogError($"Failed to Connect: {result.ShutdownReason}");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogException(ex);
        }
        finally
        {
            isConnecting = false;
        }
    }


    public async void JoinRoom()
    {
        if (isConnecting || runner.IsRunning)
        {
            Debug.Log("Connected or Connecting to Room...");
            return;
        }
        
        if(availableRooms.Count == 0)
        {
            InvalidText.text = "No Room Selected!";
            return;
        }

        string sessionName = availableRooms[availableRoomsDropdown.value].Name;
        isConnecting = true;


        StartGameArgs args = new StartGameArgs { GameMode = GameMode.Shared, SessionName = sessionName };


        Debug.Log("Trying to Connect...!");

        try
        {
            StartGameResult result = await runner.StartGame(args);
            if (result.Ok)
            {
                OpenRoomPanel();
                Debug.Log($"Connected To Room!, Room Name: {runner.SessionInfo.Name}");
            }
            else
            {
                Debug.LogError($"Failed to Connect: {result.ShutdownReason}");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogException(ex);
        }
        finally
        {
            isConnecting = false;
        }
    }


    private void OpenRoomPanel()
    {
        lobbyConnectPanel.SetActive(false);
        sessionConnectPanel.SetActive(false);
        roomPanel.SetActive(true);

        roomNameText.text = runner.SessionInfo.Name;

        RefreshPlayerList();
    }




    private void RefreshPlayerList()
    {
        string playerList = "";

        foreach (PlayerRef player in runner.ActivePlayers)
        {
            bool isLocalPlayer = runner.LocalPlayer == player;

            playerList += $"Player {player.PlayerId}";

            if (isLocalPlayer) playerList += " (You)";

            playerList += "\n";
        }

        playersListText.text = playerList;
    }




    #region interface implementaions
    public void OnConnectedToServer(NetworkRunner runner)
    {
        Debug.Log("[Callback] Connected to server!");
    }

    public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
    {
        Debug.LogError($"[Callback] Connection failed! Reason: {reason}");
    }

    public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
    {
       
    }

    public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data)
    {
       
    }

    public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
    {
        
    }

    public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken)
    {
        
    }

    public void OnInput(NetworkRunner runner, NetworkInput input)
    {
        
    }

    public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input)
    {
    }

    public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {
    }

    public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {
    }








    #region Player Joined/left
    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
    {
        bool isLocalPlayer = runner.LocalPlayer == player;

        Debug.Log($"Player {player.PlayerId} joined. LocalPlayer: {isLocalPlayer}");
        RefreshPlayerList();
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        Debug.Log($"Player {player.PlayerId} left.");
        RefreshPlayerList();
    }
    #endregion








    public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress)
    {
    }

    public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data)
    {
    }

    public void OnSceneLoadDone(NetworkRunner runner)
    {
    }

    public void OnSceneLoadStart(NetworkRunner runner)
    {
    }






    public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
    {
        Debug.Log($"Session list updated! Found {sessionList.Count} rooms.");

        foreach (SessionInfo session in sessionList)
        {
            Debug.Log($"Room: {session.Name}, " + $"Players: {session.PlayerCount}/{session.MaxPlayers}");
        }

        // refresh available room selection
        availableRooms.Clear();
        availableRooms.AddRange(sessionList);

        availableRoomsDropdown.ClearOptions();

        List<string> roomOptions = new List<string>();

        foreach (SessionInfo session in availableRooms)
        {
            roomOptions.Add($"{session.Name} " + $"({session.PlayerCount}/{session.MaxPlayers})");
        }

        if (roomOptions.Count == 0)
        {
            availableRoomsDropdown.AddOptions(new List<string> { "No rooms available" });

            availableRoomsDropdown.interactable = false;
        }
        else
        {
            availableRoomsDropdown.AddOptions(roomOptions);
            availableRoomsDropdown.interactable = true;
        }

        availableRoomsDropdown.SetValueWithoutNotify(0);
        availableRoomsDropdown.RefreshShownValue();

    }






    public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
    {
    }
    #endregion
}

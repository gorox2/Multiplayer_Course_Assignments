using Fusion;
using Fusion.Sockets;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class CharacterSelectionManager : NetworkBehaviour, INetworkRunnerCallbacks, IStateAuthorityChanged
{
    public const int CHARACTER_COUNT = 10;

    [SerializeField] private GameSessionManager sessionManager;

    [Networked, Capacity(CHARACTER_COUNT)]
    [OnChangedRender(nameof(HandleAvailabilityChanged))]
    private NetworkArray<PlayerRef> characterOwners => default;

    public bool IsReady { get; private set; }
    public bool IsRequestPending { get; private set; }

    public int ApprovedCharacterId { get; private set; } = -1;

    public event Action<int, int> OnSelectionApproved;
    public event Action<int, string> OnSelectionRejected;
    public event Action OnAvailabilityChanged;

    #region spawn/despawn

    public override void Spawned()
    {
        IsReady = true;

        Runner.AddCallbacks(this);

        Debug.Log(
            $"CharacterSelectionManager initialized. " +
            $"Local Player: {Runner.LocalPlayer.PlayerId}, " +
            $"State Authority: {Object.HasStateAuthority}"
        );

        HandleAvailabilityChanged();
    }

    public override void Despawned(NetworkRunner runner, bool hasState)
    {
        IsReady = false;

        runner.RemoveCallbacks(this);

        IsRequestPending = false;
        ApprovedCharacterId = -1;
    }

    #endregion

    private void HandleAvailabilityChanged()
    {
        OnAvailabilityChanged?.Invoke();
    }

    public bool IsValidCharacterId(int characterId)
    {
        return characterId >= 0 && characterId < CHARACTER_COUNT;
    }

    public bool IsCharacterAvailable(int characterId)
    {
        if (!IsReady || !IsValidCharacterId(characterId))
            return false;

        return characterOwners[characterId] == PlayerRef.None;
    }

    public PlayerRef GetCharacterOwner(int characterId)
    {
        if (!IsReady)
            throw new InvalidOperationException(
                "CharacterSelectionManager is not ready.");

        if (!IsValidCharacterId(characterId))
            throw new ArgumentOutOfRangeException(nameof(characterId));

        return characterOwners[characterId];
    }

    public int GetSelectedCharacter(PlayerRef player)
    {
        if (!IsReady || player == PlayerRef.None)
            return -1;

        for (int i = 0; i < CHARACTER_COUNT; i++)
        {
            if (characterOwners[i] == player)
                return i;
        }

        return -1;
    }

    public void RequestCharacter(int characterId)
    {
        if (!IsReady)
            return;

        if (!sessionManager.IsReady || sessionManager.IsGameEnded)
            return;

        if (IsRequestPending)
            return;

        if (ApprovedCharacterId != -1)
            return;

        IsRequestPending = true;

        RPC_RequestCharacter(characterId);
    }

    #region RPCs

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_RequestCharacter(int characterId, RpcInfo info = default)
    {
        if (!Object.HasStateAuthority)
            return;

        PlayerRef requestingPlayer = info.Source;

        if (requestingPlayer == PlayerRef.None ||
            !Runner.ActivePlayers.Contains(requestingPlayer))
            return;

        if (!sessionManager.IsReady || sessionManager.IsGameEnded)
        {
            RPC_CharacterRejected(
                requestingPlayer,
                characterId,
                "Character selection is closed.");

            return;
        }

        if (!IsValidCharacterId(characterId))
        {
            RPC_CharacterRejected(
                requestingPlayer,
                characterId,
                "Invalid character ID.");

            return;
        }

        if (GetSelectedCharacter(requestingPlayer) != -1)
        {
            RPC_CharacterRejected(
                requestingPlayer,
                characterId,
                "You already selected a character.");

            return;
        }

        if (!IsCharacterAvailable(characterId))
        {
            RPC_CharacterRejected(
                requestingPlayer,
                characterId,
                "This character is already taken.");

            return;
        }

        characterOwners.Set(characterId, requestingPlayer);

        int spawnPointIndex = characterId;

        Debug.Log(
            $"Player {requestingPlayer.PlayerId} " +
            $"reserved character {characterId}.");

        RPC_CharacterApproved(
            requestingPlayer,
            characterId,
            spawnPointIndex);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_CharacterApproved(
        [RpcTarget] PlayerRef targetPlayer,
        int characterId,
        int spawnPointIndex)
    {
        IsRequestPending = false;
        ApprovedCharacterId = characterId;

        Debug.Log(
            $"Character {characterId} approved. " +
            $"Spawn point: {spawnPointIndex}.");

        OnSelectionApproved?.Invoke(characterId, spawnPointIndex);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_CharacterRejected(
        [RpcTarget] PlayerRef targetPlayer,
        int characterId,
        string reason)
    {
        IsRequestPending = false;

        Debug.LogWarning(
            $"Character {characterId} rejected: {reason}");

        OnSelectionRejected?.Invoke(characterId, reason);
    }

    #endregion

    private void ReleaseDisconnectedCharacters()
    {
        HashSet<PlayerRef> activePlayers =
            new HashSet<PlayerRef>(Runner.ActivePlayers);

        for (int i = 0; i < CHARACTER_COUNT; i++)
        {
            PlayerRef owner = characterOwners[i];

            if (owner == PlayerRef.None)
                continue;

            if (!activePlayers.Contains(owner))
            {
                ReleaseCharacter(owner);
            }
        }
    }

    private void ReleaseCharacter(PlayerRef player)
    {
        int characterId = GetSelectedCharacter(player);

        if (characterId == -1)
            return;

        characterOwners.Set(characterId, PlayerRef.None);

        Debug.Log(
            $"Character {characterId} released. " +
            $"Player {player.PlayerId} disconnected.");
    }

    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
    {
        if (!IsReady || !Object.HasStateAuthority)
            return;

        ReleaseCharacter(player);
    }

    public void StateAuthorityChanged()
    {
        if (!IsReady)
            return;

        Debug.Log(
            $"Selection Manager authority changed. " +
            $"New owner: {Object.StateAuthority}, " +
            $"Local authority: {Object.HasStateAuthority}");

        if (!Object.HasStateAuthority)
            return;

        ReleaseDisconnectedCharacters();
    }

    #region unused callbacks

    public void OnObjectExitAOI(
        NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {
    }

    public void OnObjectEnterAOI(
        NetworkRunner runner, NetworkObject obj, PlayerRef player)
    {
    }

    public void OnPlayerJoined(
        NetworkRunner runner, PlayerRef player)
    {
    }

    public void OnShutdown(
        NetworkRunner runner, ShutdownReason shutdownReason)
    {
    }

    public void OnDisconnectedFromServer(
        NetworkRunner runner, NetDisconnectReason reason)
    {
    }

    public void OnConnectRequest(
        NetworkRunner runner,
        NetworkRunnerCallbackArgs.ConnectRequest request,
        byte[] token)
    {
    }

    public void OnConnectFailed(
        NetworkRunner runner,
        NetAddress remoteAddress,
        NetConnectFailedReason reason)
    {
    }

    public void OnReliableDataReceived(
        NetworkRunner runner,
        PlayerRef player,
        ReliableKey key,
        ReadOnlySpan<byte> data)
    {
    }

    public void OnReliableDataProgress(
        NetworkRunner runner,
        PlayerRef player,
        ReliableKey key,
        float progress)
    {
    }

    public void OnInput(
        NetworkRunner runner, NetworkInput input)
    {
    }

    public void OnInputMissing(
        NetworkRunner runner,
        PlayerRef player,
        NetworkInput input)
    {
    }

    public void OnConnectedToServer(NetworkRunner runner)
    {
    }

    public void OnSessionListUpdated(
        NetworkRunner runner, List<SessionInfo> sessionList)
    {
    }

    public void OnCustomAuthenticationResponse(
        NetworkRunner runner, Dictionary<string, object> data)
    {
    }

    public void OnHostMigration(
        NetworkRunner runner, HostMigrationToken hostMigrationToken)
    {
    }

    public void OnSceneLoadDone(NetworkRunner runner)
    {
    }

    public void OnSceneLoadStart(NetworkRunner runner)
    {
    }

    #endregion
}
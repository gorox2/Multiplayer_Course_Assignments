
using System;
using Fusion;
using UnityEngine;

public class GameSessionManager : NetworkBehaviour,
    IStateAuthorityChanged
{
    [Networked]
    [OnChangedRender(nameof(HandleGameEndedChanged))]
    public NetworkBool GameEnded { get; private set; }

    public bool IsReady { get; private set; }

    private bool endNotificationReceived;

    public event Action OnSessionChanged;

    public bool IsGameEnded =>
        IsReady && (GameEnded || endNotificationReceived);

    public bool CanEndGame =>
        IsReady &&
        !IsGameEnded &&
        Runner.IsSharedModeMasterClient &&
        Object.HasStateAuthority;

    public override void Spawned()
    {
        IsReady = true;
        endNotificationReceived = GameEnded;

        Debug.Log("GameSessionManager initialized.");

        OnSessionChanged?.Invoke();
    }

    public void EndGame()
    {
        if (!CanEndGame)
        {
            Debug.LogWarning("End game action rejected.");
            return;
        }

        GameEnded = true;

        RPC_GameEnded();
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_GameEnded()
    {
        HandleGameEnded();
    }

    private void HandleGameEndedChanged()
    {
        if (GameEnded)
            HandleGameEnded();
    }

    private void HandleGameEnded()
    {
        if (endNotificationReceived)
            return;

        endNotificationReceived = true;

        Debug.Log("The game has ended.");

        OnSessionChanged?.Invoke();
    }

    public void StateAuthorityChanged()
    {
        if (IsReady)
            OnSessionChanged?.Invoke();
    }

    public override void Despawned(
        NetworkRunner runner,
        bool hasState)
    {
        IsReady = false;
        endNotificationReceived = false;
    }
}

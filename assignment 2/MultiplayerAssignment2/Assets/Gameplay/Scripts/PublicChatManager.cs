using System;
using System.Linq;
using Fusion;
using UnityEngine;

public class PublicChatManager : NetworkBehaviour
{
    public const int MAX_MESSAGE_LENGTH = 200;

    [SerializeField]
    private GameSessionManager sessionManager;

    [SerializeField]
    private CharacterSelectionManager selectionManager;

    public bool IsReady { get; private set; }

    public event Action<PlayerRef, string> OnMessageReceived;

    public override void Spawned()
    {
        IsReady = true;
    }

    public override void Despawned(
        NetworkRunner runner, bool hasState)
    {
        IsReady = false;
    }

    public bool SendMessage(string message)
    {
        if (!IsReady ||
            !sessionManager.IsReady ||
            sessionManager.IsGameEnded ||
            !selectionManager.IsReady ||
            selectionManager.ApprovedCharacterId == -1)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(message))
            return false;

        message = message.Trim();

        if (message.Length > MAX_MESSAGE_LENGTH)
            return false;

        RPC_RequestMessage(message);

        return true;
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_RequestMessage(
        string message, RpcInfo info = default)
    {
        if (!sessionManager.IsReady ||
            sessionManager.IsGameEnded ||
            !selectionManager.IsReady)
        {
            return;
        }

        PlayerRef sender = info.Source;

        if (sender == PlayerRef.None ||
            !Runner.ActivePlayers.Contains(sender))
        {
            return;
        }

        if (selectionManager.GetSelectedCharacter(sender) == -1)
            return;

        if (string.IsNullOrWhiteSpace(message))
            return;

        message = message.Trim();

        if (message.Length > MAX_MESSAGE_LENGTH)
            return;

        RPC_BroadcastMessage(sender, message);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_BroadcastMessage(
        PlayerRef sender, string message)
    {
        OnMessageReceived?.Invoke(sender, message);
    }
}
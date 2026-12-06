using System;
using System.Linq;
using Fusion;
using UnityEngine;

public class PublicChatManager : NetworkBehaviour
{
    public const int MAX_MESSAGE_LENGTH = 200;

    [SerializeField] private GameSessionManager sessionManager;
    [SerializeField] private CharacterSelectionManager selectionManager;

    public bool IsReady { get; private set; }

    public event Action<PlayerRef, PlayerRef, int, string>
        OnMessageReceived;

    public override void Spawned()
    {
        IsReady = true;
    }

    public override void Despawned(
        NetworkRunner runner, bool hasState)
    {
        IsReady = false;
    }

    public bool SendMessage(string message, PlayerRef recipient)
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

        if (recipient != PlayerRef.None &&
            !IsValidRecipient(recipient))
        {
            return false;
        }

        RPC_RequestMessage(message, recipient);

        return true;
    }

    public bool IsValidRecipient(PlayerRef player)
    {
        return IsReady &&
            selectionManager.IsReady &&
            player != PlayerRef.None &&
            Runner.ActivePlayers.Contains(player) &&
            selectionManager.GetSelectedCharacter(player) != -1;
    }

    public PlayerRef[] GetAvailableRecipients()
    {
        if (!IsReady || !selectionManager.IsReady)
            return Array.Empty<PlayerRef>();

        return Runner.ActivePlayers
            .Where(player =>
                player != Runner.LocalPlayer &&
                IsValidRecipient(player))
            .OrderBy(player => player.PlayerId)
            .ToArray();
    }

    [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
    private void RPC_RequestMessage(
        string message,
        PlayerRef recipient,
        RpcInfo info = default)
    {
        if (!sessionManager.IsReady ||
            sessionManager.IsGameEnded ||
            !selectionManager.IsReady)
        {
            return;
        }

        PlayerRef sender = info.Source;

        if (!IsValidRecipient(sender))
            return;

        int characterId =
            selectionManager.GetSelectedCharacter(sender);

        if (string.IsNullOrWhiteSpace(message))
            return;

        message = message.Trim();

        if (message.Length > MAX_MESSAGE_LENGTH)
            return;

        if (recipient == PlayerRef.None)
        {
            RPC_BroadcastMessage(
                sender, characterId, message);
        }
        else
        {
            if (!IsValidRecipient(recipient) ||
                recipient == sender)
            {
                return;
            }

            RPC_PrivateMessage(
                recipient, sender, recipient,
                characterId, message);

            RPC_PrivateMessage(
                sender, sender, recipient,
                characterId, message);
        }
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_BroadcastMessage(
        PlayerRef sender,
        int characterId,
        string message)
    {
        OnMessageReceived?.Invoke(
            sender, PlayerRef.None, characterId, message);
    }

    [Rpc(RpcSources.StateAuthority, RpcTargets.All)]
    private void RPC_PrivateMessage(
        [RpcTarget] PlayerRef target,
        PlayerRef sender,
        PlayerRef recipient,
        int characterId,
        string message)
    {
        OnMessageReceived?.Invoke(
            sender, recipient, characterId, message);
    }
}

using Fusion;
using UnityEngine;

public class PlayerCharacter : NetworkBehaviour
{
    [SerializeField, Range(0, 9)]
    private int characterId;

    public int CharacterId => characterId;

    public PlayerRef Owner => Object.StateAuthority;

    public override void Spawned()
    {
        Debug.Log($"Character {CharacterId} spawned. " + "Owner: Player {Owner.PlayerId}, " + $"Local Authority: {Object.HasStateAuthority}");
    }
}

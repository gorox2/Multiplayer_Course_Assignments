
using Fusion;
using UnityEngine;

public class PlayerCharacter : NetworkBehaviour
{
    [Header("Character Appearance")]

    [SerializeField]
    private string characterName;

    [SerializeField]
    private Renderer characterRenderer;

    public string CharacterName => characterName;

    public Color CharacterColor => characterRenderer.sharedMaterial.color;

    [SerializeField, Range(0, 9)]
    private int characterId;

    public int CharacterId => characterId;

    public PlayerRef Owner => Object.StateAuthority;
    public bool IsGameplayInputBlocked { get; private set; }

    public override void Spawned()
    {
        Debug.Log($"Character {CharacterId} spawned. " + "Owner: Player {Owner.PlayerId}, " + $"Local Authority: {Object.HasStateAuthority}");
    }

    public void SetGameplayInputBlocked(bool blocked)
    {
        IsGameplayInputBlocked = blocked;
    }
}

using Fusion;
using UnityEngine;

public class PlayerSpawner : MonoBehaviour
{
    [SerializeField]
    private CharacterSelectionManager selectionManager;

    [SerializeField]
    private GameSessionManager sessionManager;

    [SerializeField]
    private NetworkObject[] characterPrefabs;

    [SerializeField]
    private Transform[] spawnPoints;

    private bool gameplayInputBlocked;

    public NetworkObject LocalPlayerObject
    {
        get;
        private set;
    }

    private void OnEnable()
    {
        selectionManager.OnSelectionApproved += SpawnPlayer;
        sessionManager.OnSessionChanged += RefreshGameplayInput;
    }

    private void OnDisable()
    {
        selectionManager.OnSelectionApproved -= SpawnPlayer;
        sessionManager.OnSessionChanged -= RefreshGameplayInput;
    }

    private void SpawnPlayer(int characterId, int spawnPointIndex)
    {
        if (!sessionManager.IsReady || sessionManager.IsGameEnded)
            return;

        if (LocalPlayerObject != null)
            return;

        if (characterId < 0 || characterId >= characterPrefabs.Length)
        {
            Debug.LogError("Invalid character prefab index.");
            return;
        }

        if (spawnPointIndex < 0 || spawnPointIndex >= spawnPoints.Length)
        {
            Debug.LogError("Invalid spawn point index.");
            return;
        }

        NetworkRunner runner = selectionManager.Runner;

        NetworkObject prefab = characterPrefabs[characterId];

        Transform spawnPoint = spawnPoints[spawnPointIndex];

        if (prefab == null || spawnPoint == null)
        {
            Debug.LogError("Missing prefab or spawn point.");
            return;
        }

        LocalPlayerObject = runner.Spawn(
            prefab,
            spawnPoint.position,
            spawnPoint.rotation
        );

        if (LocalPlayerObject == null)
        {
            Debug.LogError("Player spawning failed.");
            return;
        }

        RefreshGameplayInput();

        runner.SetPlayerObject(runner.LocalPlayer, LocalPlayerObject);

        Debug.Log($"Local player spawned character {characterId} " +
                  $"at spawn point {spawnPointIndex}.");
    }

    public void SetGameplayInputBlocked(bool blocked)
    {
        gameplayInputBlocked = blocked;

        RefreshGameplayInput();
    }

    private void RefreshGameplayInput()
    {
        if (LocalPlayerObject == null || !LocalPlayerObject.IsValid)
            return;

        PlayerCharacter character =
            LocalPlayerObject.GetComponent<PlayerCharacter>();

        bool shouldBlock = gameplayInputBlocked ||
                           !sessionManager.IsReady ||
                           sessionManager.IsGameEnded;

        character.SetGameplayInputBlocked(shouldBlock);
    }

    public bool TryGetCharacterInfo(
        int characterId,
        out string characterName,
        out Color characterColor)
    {
        characterName = string.Empty;
        characterColor = Color.white;

        if (characterId < 0 || characterId >= characterPrefabs.Length)
        {
            return false;
        }

        NetworkObject prefab = characterPrefabs[characterId];

        if (prefab == null)
            return false;

        if (!prefab.TryGetComponent<PlayerCharacter>(
            out PlayerCharacter character))
        {
            return false;
        }

        characterName = character.CharacterName;
        characterColor = character.CharacterColor;

        return true;
    }
}

using UnityEngine;
using Fusion;

public class CharacterSelectionTestUI : MonoBehaviour
{
    [SerializeField]
    private CharacterSelectionManager selectionManager;

    [SerializeField, Range(1f, 4f)]
    private float uiScale = 2.5f;

    [SerializeField]
    private PlayerSpawner playerSpawner;

    private bool blockGameplayInput;

    private string statusMessage = "Select an available character.";

    private bool allowTakenRequests;

    private void OnEnable()
    {
        selectionManager.OnSelectionApproved += HandleSelectionApproved;
        selectionManager.OnSelectionRejected += HandleSelectionRejected;
    }

    private void OnDisable()
    {
        selectionManager.OnSelectionApproved -= HandleSelectionApproved;
        selectionManager.OnSelectionRejected -= HandleSelectionRejected;
    }

    private void HandleSelectionApproved(int characterId,int spawnPointIndex)
    {
        statusMessage = $"Approved: Character {characterId}, " + $"Spawn point {spawnPointIndex}";
    }

    private void HandleSelectionRejected(int characterId,string reason)
    {
        statusMessage = $"Rejected: {reason}";
    }

    private void OnGUI()
    {
        if (!selectionManager.IsReady)
            return;

        float scale = Mathf.Min(uiScale,Screen.width / 450f,Screen.height / 410f);

        Matrix4x4 previousMatrix = GUI.matrix;

        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        GUILayout.BeginArea(new Rect(10, 10, 430, 390),GUI.skin.box);

        GUILayout.Label("Character Selection");

        GUILayout.Label($"Player ID: " + $"{selectionManager.Runner.LocalPlayer.PlayerId}");

        GUILayout.Label($"MasterClient: " + $"{selectionManager.Runner.IsSharedModeMasterClient}");

        GUILayout.Space(10);

        allowTakenRequests = GUILayout.Toggle(allowTakenRequests,"Allow occupied requests (testing)");

        bool newBlockState = GUILayout.Toggle(blockGameplayInput, "Block gameplay input (testing)");

        if (newBlockState != blockGameplayInput)
        {
            blockGameplayInput = newBlockState;

            playerSpawner.SetGameplayInputBlocked(blockGameplayInput);
        }

        for (int i = 0;i < CharacterSelectionManager.CHARACTER_COUNT;i++)
        {
            bool available = selectionManager.IsCharacterAvailable(i);

            PlayerRef owner = selectionManager.GetCharacterOwner(i);

            string characterStatus = available? "Available": $"Taken by Player {owner.PlayerId}";

            GUI.enabled =!selectionManager.IsRequestPending && selectionManager.ApprovedCharacterId == -1 && (available || allowTakenRequests);

            if (GUILayout.Button($"Character {i} - {characterStatus}",GUILayout.Height(23)))
            {
                statusMessage = "Request pending...";

                selectionManager.RequestCharacter(i);
            }

            GUI.enabled = true;
        }

        GUILayout.Space(10);

        GUILayout.Label(statusMessage);

        GUILayout.EndArea();

        GUI.matrix = previousMatrix;
    }
}

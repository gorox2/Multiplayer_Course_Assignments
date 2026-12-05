
using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerObjectSpawner : NetworkBehaviour
{
    [SerializeField] private PlayerCharacter playerCharacter;

    [Header("Object Settings")]

    [SerializeField]
    private NetworkObject cubePrefab;

    [SerializeField]
    private float spawnDistance = 2f;

    [SerializeField]
    private int maxObjects = 10;

    private bool spawnRequested;
    private bool despawnRequested;

    private readonly List<NetworkObject> spawnedObjects = new List<NetworkObject>();

    private void Update()
    {
        if (Object == null || !Object.HasStateAuthority)
            return;

        if (!Application.isFocused || playerCharacter.IsGameplayInputBlocked)
        {
            spawnRequested = false;
            despawnRequested = false;
            return;
        }

        Keyboard keyboard = Keyboard.current;

        if (keyboard == null)
            return;

        if (keyboard.eKey.wasPressedThisFrame)
            spawnRequested = true;

        if (keyboard.qKey.wasPressedThisFrame)
            despawnRequested = true;
    }

    public override void FixedUpdateNetwork()
    {
        if (!Object.HasStateAuthority)
            return;

        if (!Application.isFocused || playerCharacter.IsGameplayInputBlocked)
        {
            spawnRequested = false;
            despawnRequested = false;
            return;
        }

        if (spawnRequested)
        {
            spawnRequested = false;
            SpawnCube();
        }

        if (despawnRequested)
        {
            despawnRequested = false;
            DespawnCube();
        }
    }

    private void SpawnCube()
    {
        if (!Object.HasStateAuthority)
            return;

        spawnedObjects.RemoveAll(obj => obj == null || !obj.IsValid);

        if (spawnedObjects.Count >= maxObjects)
        {
            Debug.LogWarning("Maximum object limit reached.");
            return;
        }

        if (cubePrefab == null)
        {
            Debug.LogError("Cube prefab is not assigned.");
            return;
        }

        Vector3 spawnPosition = transform.position + transform.forward * spawnDistance;

        spawnPosition.y = 0.5f;

        NetworkObject spawnedCube = Runner.Spawn(cubePrefab,spawnPosition,Quaternion.identity);

        if (spawnedCube != null)
        {
            spawnedObjects.Add(spawnedCube);

            Debug.Log($"Cube spawned. Objects: " + $"{spawnedObjects.Count}/{maxObjects}");
        }
    }

    private void DespawnCube()
    {
        if (!Object.HasStateAuthority)
            return;

        spawnedObjects.RemoveAll(obj => obj == null || !obj.IsValid);

        if (spawnedObjects.Count == 0)
        {
            Debug.Log("No objects to despawn.");
            return;
        }

        int lastIndex = spawnedObjects.Count - 1;

        NetworkObject cube = spawnedObjects[lastIndex];

        if (!cube.HasStateAuthority)
            return;

        Runner.Despawn(cube);

        spawnedObjects.RemoveAt(lastIndex);

        Debug.Log($"Cube despawned. Objects: " + $"{spawnedObjects.Count}/{maxObjects}");
    }
}

using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameplayTestBootstrap : MonoBehaviour
{
    [SerializeField] private NetworkRunner networkRunner;
    [SerializeField] private NetworkSceneManagerDefault networkSceneManager;

    private const string GAME_SCENE_NAME = "GameScene";
    private const string SESSION_NAME = "Person2TestRoom";

    private bool isConnecting;
    private bool hasAttemptedConnection;
    private bool isLoadingScene;

    private string statusMessage = "Not connected";

    [SerializeField, Range(1f, 4f)]
    private float uiScale = 2.5f;



    private void Start()
    {
        NetworkProjectConfigAsset config =
            Resources.Load<NetworkProjectConfigAsset>(
                "NetworkProjectConfig"
            );

        if (config == null)
        {
            Debug.LogError(
                "[Diagnostic] NetworkProjectConfig asset NOT FOUND."
            );
        }
        else
        {
            Debug.Log(
                "[Diagnostic] NetworkProjectConfig asset loaded successfully."
            );
        }

        Debug.Log(
            $"[Diagnostic] Project path: {Application.dataPath}"
        );

        Debug.Log(
            $"[Diagnostic] Scenes in build: " +
            SceneManager.sceneCountInBuildSettings
        );
    }

    public async void StartTestSession()
    {
        if (isConnecting || hasAttemptedConnection)
            return;

        isConnecting = true;
        hasAttemptedConnection = true;
        statusMessage = "Connecting to Photon...";

        StartGameResult result = await networkRunner.StartGame(
            new StartGameArgs()
            {
                GameMode = GameMode.Shared,
                SessionName = SESSION_NAME,
                PlayerCount = 10,
                SceneManager = networkSceneManager
            }
        );

        isConnecting = false;

        if (result.Ok)
        {
            statusMessage = "Connected successfully";

            Debug.Log(
                $"Connected as Player {networkRunner.LocalPlayer.PlayerId}"
            );

            Debug.Log(
                $"MasterClient: {networkRunner.IsSharedModeMasterClient}"
            );
        }
        else
        {
            statusMessage = $"Connection failed: {result.ShutdownReason}";

            Debug.LogError(statusMessage);
        }
    }

    public void StartGameplay()
    {
        if (!networkRunner.IsRunning)
            return;

        if (!networkRunner.IsSceneAuthority)
        {
            Debug.LogWarning(
                "Only the MasterClient can load the gameplay scene."
            );

            return;
        }

        if (isLoadingScene)
            return;

        isLoadingScene = true;

        networkRunner.LoadScene(
            GAME_SCENE_NAME,
            LoadSceneMode.Single
        );
    }

    private void OnGUI()
    {
        GUI.matrix = Matrix4x4.Scale(new Vector3(uiScale, uiScale, 1f) );

        GUI.Box(
            new Rect(10, 10, 320, 230),
            "Person 2 - Multiplayer Testing"
        );

        GUI.Label(
            new Rect(20, 40, 300, 25),
            statusMessage
        );

        if (!networkRunner.IsRunning)
        {
            GUI.enabled = !hasAttemptedConnection;

            if (GUI.Button(
                new Rect(20, 75, 300, 35),
                "Create / Join Test Session"))
            {
                StartTestSession();
            }

            GUI.enabled = true;

            return;
        }

        GUI.Label(
            new Rect(20, 75, 300, 25),
            $"Player ID: {networkRunner.LocalPlayer.PlayerId}"
        );

        GUI.Label(
            new Rect(20, 100, 300, 25),
            $"Players: {networkRunner.SessionInfo.PlayerCount}/10"
        );

        GUI.Label(
            new Rect(20, 125, 300, 25),
            $"MasterClient: {networkRunner.IsSharedModeMasterClient}"
        );

        GUI.enabled = networkRunner.IsSceneAuthority
                      && !isLoadingScene;

        if (GUI.Button(
            new Rect(20, 160, 300, 40),
            "Load Gameplay Scene"))
        {
            StartGameplay();
        }

        GUI.enabled = true;
    }
}
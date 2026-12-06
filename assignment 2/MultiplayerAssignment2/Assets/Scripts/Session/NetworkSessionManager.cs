
using Fusion;
using UnityEngine;

public class NetworkSessionManager : MonoBehaviour
{
    [SerializeField] private NetworkRunner runner;

    public const int MAX_PLAYERS = 10;

    public NetworkRunner Runner => runner;

    public NetworkRunner GetOrCreateRunner()
    {
        if (runner == null)
        {
            GameObject runnerObject =
                new GameObject("NetworkRunner");

            runner = runnerObject.AddComponent<NetworkRunner>();
        }

        if (runner.GetComponent<NetworkSceneManagerDefault>() == null)
        {
            runner.gameObject
                .AddComponent<NetworkSceneManagerDefault>();
        }

        return runner;
    }

    public void ClearRunner()
    {
        runner = null;
    }
}

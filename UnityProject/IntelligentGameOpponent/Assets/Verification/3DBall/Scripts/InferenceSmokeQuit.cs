using System.Collections;
using UnityEngine;

public sealed class InferenceSmokeQuit : MonoBehaviour
{
    IEnumerator Start()
    {
        var deadline = Time.realtimeSinceStartup + 20f;
        while (Time.realtimeSinceStartup < deadline)
        {
            var agent = FindFirstObjectByType<Ball3DAgent>();
            if (agent != null && agent.StepCount > 0)
            {
                Debug.Log($"INFERENCE_SMOKE_COMPLETED steps={agent.StepCount}");
                Application.Quit(0);
                yield break;
            }
            yield return null;
        }

        Debug.LogError("INFERENCE_SMOKE_FAILED: the ONNX agent did not take a step.");
        Application.Quit(1);
    }
}

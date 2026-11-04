using CareerQuest;
using UnityEngine;

// Activated at the end of the travel Timeline. Measure actual scene time.
public class StartNextLevel : MonoBehaviour
{
    private void Start() => CareerQuestArchitecture.Interface.SendCommand(new CompleteLevelCommand(Time.timeSinceLevelLoad));
}

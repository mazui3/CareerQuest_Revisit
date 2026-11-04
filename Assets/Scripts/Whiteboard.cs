using UnityEngine;
using UnityEngine.Events;
using CareerQuest;

public class Whiteboard : MonoBehaviour, IWaveTarget
{
    public UnityEvent OnWhiteboardCleaned;

    public Sprite[] cleanStages;

    private SpriteRenderer _sr;
    private int _currentStage = 0;

    public void CleanWhiteboard()
    {
        if (cleanStages != null && _currentStage < cleanStages.Length - 1)
        {
            _currentStage++;
            _sr.sprite = cleanStages[_currentStage];

            if (_currentStage == cleanStages.Length - 1)
            {
                // Whiteboard is clean
                OnWhiteboardCleaned?.Invoke();
            }
        }
    }

    public void ReceiveWave() => CleanWhiteboard();

    private void Awake()
    {
        _sr = GetComponent<SpriteRenderer>();
    }
}

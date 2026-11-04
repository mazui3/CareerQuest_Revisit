using System.Collections;
using System.Collections.Generic;
using CareerQuest;
using UnityEngine;

public class MiniLevelScroll : MonoBehaviour
{
    [SerializeField] private float translateSpeed = 3;
    public List<Transform> miniLevels = new List<Transform>();
    private Vector3 _destination;
    private bool _arrived;
    private LevelFlowSystem Flow => CareerQuestArchitecture.Interface.GetSystem<LevelFlowSystem>();

    private void Start()
    {
        if (miniLevels.Count < 2)
        {
            Debug.LogWarning("Transition map needs at least two markers; continuing without icon movement.", this);
            Arrive();
            return;
        }
        int segment = Mathf.Clamp(Flow.TransitionSegment, 1, miniLevels.Count - 1);
        if (miniLevels[segment - 1] == null || miniLevels[segment] == null) { Arrive(); return; }
        transform.position = miniLevels[segment - 1].position;
        _destination = miniLevels[segment].position;
    }
    private void Update()
    {
        if (_arrived) return;
        transform.position = Vector3.MoveTowards(transform.position, _destination, Mathf.Max(0.01f, translateSpeed) * Time.deltaTime);
        if (Vector3.Distance(transform.position, _destination) <= 0.01f) Arrive();
    }
    private void Arrive()
    {
        if (_arrived) return;
        _arrived = true;
        StartCoroutine(Continue());
    }
    private IEnumerator Continue()
    {
        yield return new WaitForSeconds(3);
        Flow.ContinueTransition();
    }
}

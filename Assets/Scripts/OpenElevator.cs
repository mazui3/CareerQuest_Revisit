using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using CareerQuest;

public class OpenElevator : MonoBehaviour, IWaveTarget
{
    public UnityEvent OnElevatorReached;

    [SerializeField] private GameObject _levelEndCheckPoint;

    private Animator _elevatorAnimator;
    private bool _opened;

    public void ReceiveWave() => Open();
    
    public void Open()
    {
        if (_opened) return;
        _opened = true;
        _elevatorAnimator.SetTrigger("Open");
        StartCoroutine(addExitTrigger());
    }

    private void Awake()
    {
        _elevatorAnimator = GetComponent<Animator>();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!_opened && collision.CompareTag("Player"))
        {
            OnElevatorReached?.Invoke();
        }
    }

    private IEnumerator addExitTrigger()
    {
        yield return new WaitForSeconds(4.0f);

        _levelEndCheckPoint.SetActive(true);
    }
}

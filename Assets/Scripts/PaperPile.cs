using System;
using CareerQuest;
using UnityEngine;

[RequireComponent(typeof(Animator), typeof(BoxCollider2D))]
public sealed class PaperPile : MonoBehaviour, ISneezeTarget
{
    public event Action<PaperPile> Sorted;
    private bool _taskActive;
    private bool _sorting;
    private bool _sorted;

    public void SetTaskActive(bool active) => _taskActive = active;

    public void ReceiveSneeze()
    {
        if (!_taskActive || _sorting || _sorted) return;
        _sorting = true;
        GetComponent<Animator>().SetTrigger("BlowAway");
        GetComponent<BoxCollider2D>().enabled = false;
    }

    // Called by the final frame of the sorting animation.
    public void CompleteSorting()
    {
        if (!_sorting || _sorted) return;
        _sorted = true;
        Sorted?.Invoke(this);
    }
}

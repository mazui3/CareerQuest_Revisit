using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using CareerQuest;

public class ClothesPile : MonoBehaviour, ISneezeTarget
{
    public GameObject hiddenItem;

    [SerializeField] private float _revealItemDelay = 0.2f;

    private Animator _clothesAnimator;
    private bool _decluttered;

    public void ReceiveSneeze() => Declutter();

    public void Declutter()
    {
        if (_decluttered) return;
        _decluttered = true;
        // Trigger the declutter animation
        _clothesAnimator.SetTrigger("Declutter");

        //Reveal hidden item if exist
        if (hiddenItem != null)
        {
            StartCoroutine(RevealHiddenItem());
        }

        // Disable interaction after decluttering
        GetComponent<Collider2D>().enabled = false;
    }

    private void Awake()
    {
        _clothesAnimator = GetComponent<Animator>();
    }

    private IEnumerator RevealHiddenItem()
    {
        yield return new WaitForSeconds(_revealItemDelay);
        hiddenItem.SetActive(true);
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using CareerQuest;
using DG.Tweening;

public class BlockedNeighbour : MonoBehaviour, IWaveTarget, ISneezeTarget
{
    public UnityEvent OnConversationIntiated;

    [SerializeField] string[] _smallTalk;
    [SerializeField] bool chatAndLeave;
    [SerializeField] private bool _canBeBlownAway;

    private Animator _neighbourAnimator;
    private SpriteRenderer _sr;
    private Tween _fade;

    // Start is called before the first frame update
    void Awake()
    {
        _neighbourAnimator = GetComponent<Animator>();
        _sr = GetComponent<SpriteRenderer>();
    }

    public void ReceiveWave() => Chat();
    public void ReceiveSneeze() => BlowedAway();

    public void Chat()
    {
        _neighbourAnimator.SetTrigger("ChatAndLeave");

        OnConversationIntiated?.Invoke();
        

        if (chatAndLeave) {
            GetComponent<BoxCollider2D>().enabled = false;
            GetComponent<CapsuleCollider2D>().enabled = false;
        }
    }

    public void BlowedAway() {
        if (!_canBeBlownAway) return;

        _neighbourAnimator.SetTrigger("BlowAway");
        _fade?.Kill();
        _fade = _sr.DOFade(0, 1).SetDelay(0.75f).OnComplete(() => gameObject.SetActive(false));
    }


    private void OnDisable() { _fade?.Kill(); _fade = null; }

}

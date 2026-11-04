using System;
using CareerQuest;
using QFramework;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerAppearance : MonoBehaviour
{
    [Serializable]
    private struct Variant
    {
        public GameObject Sprite;
        public Animator Animator;
    }

    [SerializeField] private Variant _default;
    [SerializeField] private Variant _tie;
    [SerializeField] private Variant _socks;
    [SerializeField] private Variant _tieAndSocks;
    private SpriteRenderer _renderer;
    private IUnRegister _inventorySubscription;
    private bool _hurt;
    public Animator CurrentAnimator { get; private set; }

    private void OnEnable()
    {
        _inventorySubscription = CareerQuestArchitecture.Interface.RegisterEvent<InventoryChanged>(_ => RefreshInventory());
        RefreshInventory();
    }
    private void OnDisable()
    {
        _inventorySubscription?.UnRegister();
        _inventorySubscription = null;
        SetHurt(false);
    }
    internal void RefreshInventory()
    {
        var session = CareerQuestArchitecture.Interface.GetModel<GameSessionModel>();
        bool tie = session.HasItem(ItemId.Tie), socks = session.HasItem(ItemId.Socks);
        var selected = tie ? socks ? _tieAndSocks : _tie : socks ? _socks : _default;
        SetActive(_default, selected.Sprite);
        SetActive(_tie, selected.Sprite);
        SetActive(_socks, selected.Sprite);
        SetActive(_tieAndSocks, selected.Sprite);
        if (_renderer != null) _renderer.color = Color.white;
        _renderer = selected.Sprite != null ? selected.Sprite.GetComponent<SpriteRenderer>() : null;
        CurrentAnimator = selected.Animator;
        ApplyColor();
    }
    private static void SetActive(Variant variant, GameObject selected)
    {
        if (variant.Sprite != null) variant.Sprite.SetActive(variant.Sprite == selected);
    }
    public void SetHurt(bool hurt) { _hurt = hurt; ApplyColor(); }
    private void ApplyColor() { if (_renderer != null) _renderer.color = _hurt ? Color.red : Color.white; }
}

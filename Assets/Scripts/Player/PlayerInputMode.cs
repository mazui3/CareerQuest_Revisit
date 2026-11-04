using System;
using CareerQuest;
using QFramework;

// Owned by PlayerController; no component or Inspector reference is required.
public sealed class PlayerInputMode
{
    private readonly InputLockSet _locks = new InputLockSet();
    private readonly object _dialogueOwner = new object();
    private readonly Action<string> _switchMap;
    private IUnRegister _dialogueSubscription;
    public bool GameplayEnabled => _locks.GameplayEnabled;

    internal PlayerInputMode(Action<string> switchMap) => _switchMap = switchMap;
    internal void Enable()
    {
        if (_dialogueSubscription != null) return;
        _dialogueSubscription = CareerQuestArchitecture.Interface.RegisterEvent<DialogueChanged>(_ => Refresh());
        Refresh();
    }
    internal void Disable()
    {
        _dialogueSubscription?.UnRegister();
        _dialogueSubscription = null;
        _locks.Clear();
    }
    public void Acquire(object owner) { if (_locks.Acquire(owner)) Apply(); }
    public void Release(object owner) { if (_locks.Release(owner)) Apply(); }
    internal void Refresh()
    {
        if (CareerQuestArchitecture.Interface.GetSystem<DialogueSystem>().IsActive) _locks.Acquire(_dialogueOwner);
        else _locks.Release(_dialogueOwner);
        Apply();
    }
    private void Apply() => _switchMap?.Invoke(GameplayEnabled ? "Player" : "UI");
}

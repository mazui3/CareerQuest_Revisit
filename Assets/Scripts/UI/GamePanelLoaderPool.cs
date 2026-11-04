using System;
using QFramework;
using UnityEngine;

namespace CareerQuest.UI
{
    // A Resources catalog references the user's existing prefabs in Assets/UI.
    // No moving/duplicating prefabs and no AssetBundle rebuild is required.
    public sealed class GamePanelLoaderPool : AbstractPanelLoaderPool
    {
        private GameContent _content;
        private readonly IPanelLoaderPool _fallback;
        public GamePanelLoaderPool(GameContent content, IPanelLoaderPool fallback) { _content = content; _fallback = fallback; }
        public void Configure(GameContent content) => _content = content;
        protected override IPanelLoader CreatePanelLoader() => new Loader(this);
        private sealed class Loader : IPanelLoader
        {
            private readonly GamePanelLoaderPool _pool;
            private IPanelLoader _fallback;
            public Loader(GamePanelLoaderPool pool) => _pool = pool;
            public GameObject LoadPanelPrefab(PanelSearchKeys keys)
            {
                string name = keys.PanelType != null ? keys.PanelType.Name : keys.GameObjName;
                if (name == "UIDialoguePanel") return _pool._content.DialoguePanelPrefab;
                if (name == "UIGameHUD") return _pool._content.HudPanelPrefab;
                _fallback = _pool._fallback.AllocateLoader();
                return _fallback.LoadPanelPrefab(keys);
            }
            public void LoadPanelPrefabAsync(PanelSearchKeys keys, Action<GameObject> loaded) => loaded(LoadPanelPrefab(keys));
            public void Unload()
            {
                if (_fallback == null) return;
                _fallback.Unload();
                _pool._fallback.RecycleLoader(_fallback);
                _fallback = null;
            }
        }
    }
}

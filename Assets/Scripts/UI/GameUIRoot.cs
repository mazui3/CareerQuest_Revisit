using QFramework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace CareerQuest.UI
{
    internal static class GameUIRoot
    {
        public static void Ensure()
        {
            var root = UIRoot.Instance;
            Object.DontDestroyOnLoad(root.gameObject);
            foreach (var duplicate in Object.FindObjectsOfType<UIRoot>())
            {
                if (duplicate == root) continue;
                duplicate.gameObject.SetActive(false);
                Object.Destroy(duplicate.gameObject);
            }
            var events = root.GetComponentInChildren<EventSystem>(true);
            if (events == null)
            {
                var host = new GameObject("EventSystem", typeof(EventSystem));
                host.transform.SetParent(root.transform, false);
                events = host.GetComponent<EventSystem>();
            }
            events.gameObject.SetActive(true);
            foreach (var module in events.GetComponents<BaseInputModule>())
                if (!(module is InputSystemUIInputModule)) module.enabled = false;
            if (!events.TryGetComponent(out InputSystemUIInputModule input)) input = events.gameObject.AddComponent<InputSystemUIInputModule>();
            if (input.actionsAsset == null) input.AssignDefaultActions();
            input.enabled = true;
            events.enabled = true;
            foreach (var other in Object.FindObjectsOfType<EventSystem>())
            {
                if (other == events) continue;
                foreach (var module in other.GetComponents<BaseInputModule>()) module.enabled = false;
                other.enabled = false;
            }
            EventSystem.current = events;
        }
    }
}

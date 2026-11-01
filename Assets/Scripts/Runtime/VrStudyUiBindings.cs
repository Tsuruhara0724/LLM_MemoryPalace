using System;
using UnityEngine;
using UnityEngine.UI;

namespace MemPalaceLLM
{
    internal static class VrStudyUiBindings
    {
        internal static VrPanelButtonInteractable Bind(Button button, VrPanelButtonAction action,
            Action<VrPanelButtonInteractable> onAction)
        {
            // Legacy pointer adapters are runtime-only; prefabs serialize standard UI components.
            var adapter = button.GetComponent<VrPanelButtonInteractable>();
            if (adapter == null) adapter = button.gameObject.AddComponent<VrPanelButtonInteractable>();
            adapter.Action = action;
            adapter.Background = button.GetComponent<Image>();
            adapter.Label = button.GetComponentInChildren<Text>(true);
            button.onClick.AddListener(() =>
            {
                if (adapter.Enabled && adapter.isActiveAndEnabled) onAction?.Invoke(adapter);
            });
            return adapter;
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.UI;

namespace MemPalaceLLM
{
    public sealed class TextMatchingDropdown : Dropdown
    {
        internal static GameObject Create()
        {
            var factory = DefaultControls.factory;
            DefaultControls.factory = new MatchingDropdownFactory(factory);
            try
            {
                return DefaultControls.CreateDropdown(default);
            }
            finally
            {
                DefaultControls.factory = factory;
            }
        }

        protected override GameObject CreateBlocker(Canvas rootCanvas)
        {
            var blocker = base.CreateBlocker(rootCanvas);
            blocker.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);
            return blocker;
        }

        private sealed class MatchingDropdownFactory : DefaultControls.IFactoryControls
        {
            private readonly DefaultControls.IFactoryControls factory;

            public MatchingDropdownFactory(DefaultControls.IFactoryControls factory)
            {
                this.factory = factory;
            }

            public GameObject CreateGameObject(string name, params Type[] components)
            {
                var dropdownIndex = Array.IndexOf(components, typeof(Dropdown));
                if (dropdownIndex >= 0) components[dropdownIndex] = typeof(TextMatchingDropdown);
                return factory.CreateGameObject(name, components);
            }
        }
    }
}

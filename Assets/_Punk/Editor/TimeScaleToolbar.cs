using UnityEditor;
using UnityEditor.Toolbars;
using UnityEngine;
using UnityEngine.UIElements;

namespace PunkGame.Editor
{
    public static class TimeScaleToolbar
    {
        private const string ToolbarElementPath = "PunkGame/Time Scale";
        private const float MinScale = 0f;
        private const float MaxScale = 2f;

        [MainToolbarElement(ToolbarElementPath, defaultDockPosition = MainToolbarDockPosition.Middle)]
        public static MainToolbarElement CreateTimeScaleControls()
        {
            return new MainToolbarCustomElement(() =>
            {
                VisualElement container = new VisualElement();
                container.style.flexDirection = FlexDirection.Row;
                container.style.alignItems = Align.Center;
                container.style.height = 24f;
                container.style.width = 350f;
                container.style.marginLeft = 6f;

                Label label = new Label("Time");
                label.tooltip = "Game time scale";
                label.style.width = 32f;
                container.Add(label);

                Slider slider = new Slider(MinScale, MaxScale);
                slider.SetValueWithoutNotify(Mathf.Clamp(Time.timeScale, MinScale, MaxScale));
                slider.tooltip = "Game time scale";
                slider.style.width = 135f;
                slider.style.flexShrink = 0f;
                slider.RegisterValueChangedCallback(change => Time.timeScale = change.newValue);
                container.Add(slider);

                container.Add(CreatePresetButton("1x", 1f, 32f, slider));
                container.Add(CreatePresetButton("0.5x", 0.5f, 42f, slider));
                container.Add(CreatePresetButton("0.1x", 0.1f, 42f, slider));

                return container;
            });
        }

        [MenuItem("Tools/Punk Game/Show Time Scale Toolbar")]
        private static void ShowInToolbarPicker()
        {
            MainToolbar.OpenMainToolbarPicker(MainToolbar.PickerMode.ToolbarElements, ToolbarElementPath);
        }

        private static Button CreatePresetButton(string label, float value, float width, Slider slider)
        {
            Button button = new Button(() =>
            {
                Time.timeScale = value;
                slider.SetValueWithoutNotify(value);
            })
            {
                text = label,
                tooltip = $"Set game time scale to {value:0.0#}x"
            };
            button.style.width = width;
            button.style.flexShrink = 0f;
            return button;
        }
    }
}

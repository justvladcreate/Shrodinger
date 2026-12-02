using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Shrodinger
{
    public sealed class SettingsScreen : ScreenBase
    {
        private readonly SliderInt music;
        private readonly SliderInt effects;

        public SettingsScreen(VisualTreeAsset asset, Action onBack) : base(asset)
        {
            music = Root.Q<SliderInt>("music-volume");
            effects = Root.Q<SliderInt>("effects-volume");
            Bind("settings-back-button", onBack);
            music?.RegisterValueChangedCallback(evt =>
            {
                if (AudioManager.Instance != null)
                    AudioManager.Instance.MusicVolume = evt.newValue / 100f;
            });
            effects?.RegisterValueChangedCallback(evt =>
            {
                if (AudioManager.Instance != null)
                    AudioManager.Instance.EffectsVolume = evt.newValue / 100f;
            });
        }

        public override void Show()
        {
            base.Show();
            var audio = AudioManager.Instance;
            if (audio != null)
            {
                music?.SetValueWithoutNotify(Mathf.RoundToInt(audio.MusicVolume * 100f));
                effects?.SetValueWithoutNotify(Mathf.RoundToInt(audio.EffectsVolume * 100f));
            }

            Focus("settings-back-button");
        }
    }
}

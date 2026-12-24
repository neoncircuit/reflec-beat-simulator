using System;
using ReflecBeatSimulator.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ReflecBeatSimulator.UI
{
    /// <summary>HUD for the single-player duel layer: HP bars and the Just Reflect button with its gauge ring.</summary>
    public sealed class DuelUI : MonoBehaviour
    {
        [SerializeField] private Slider _playerHpBar;
        [SerializeField] private Slider _rivalHpBar;
        [SerializeField] private Image _gaugeRing;
        [SerializeField] private Image _reflectFace;
        [SerializeField] private Button _reflectButton;
        [SerializeField] private Text _playerHpText;
        [SerializeField] private Text _rivalHpText;
        [SerializeField] private Text _reflectText;
        [SerializeField] private Text _gaugeText;

        /// <summary>Fired when the player presses the Just Reflect button.</summary>
        public event Action OnReflectRequested;

        private void Awake()
        {
            if (_reflectButton != null)
                _reflectButton.onClick.AddListener(() => OnReflectRequested?.Invoke());
        }

        /// <summary>Sets up the HUD with the duel starting values.</summary>
        public void Initialize(int playerHp, int maxPlayerHp, int rivalHp, int maxRivalHp)
        {
            SetPlayerHp(playerHp, maxPlayerHp);
            SetRivalHp(rivalHp, maxRivalHp);
            SetGauge(0, Constants.MaxGauge);
        }

        /// <summary>Shows the HP of the player.</summary>
        public void SetPlayerHp(int hp, int max) => SetHp(_playerHpBar, _playerHpText, hp, max);

        /// <summary>Shows the HP of the rival.</summary>
        public void SetRivalHp(int hp, int max) => SetHp(_rivalHpBar, _rivalHpText, hp, max);

        /// <summary>Fills the ring around the button. The button lights up when the gauge is full.</summary>
        public void SetGauge(int gauge, int max)
        {
            bool ready = max > 0 && gauge >= max;
            float fraction = max > 0 ? Mathf.Clamp01((float)gauge / max) : 0f;

            if (_gaugeRing != null)
                _gaugeRing.fillAmount = fraction;

            if (_reflectFace != null)
                _reflectFace.color = ready ? DefaultVisualTheme.Accent : DefaultVisualTheme.Surface;

            if (_reflectText != null)
                _reflectText.color = ready ? DefaultVisualTheme.TextOnAccent : DefaultVisualTheme.TextMuted;

            if (_gaugeText != null)
            {
                _gaugeText.text = ready ? "Ready" : $"{Mathf.FloorToInt(fraction * 100f)}%";
                _gaugeText.color = ready ? DefaultVisualTheme.TextOnAccent : DefaultVisualTheme.TextMuted;
            }

            if (_reflectButton != null)
                _reflectButton.interactable = ready;
        }

        private static void SetHp(Slider bar, Text text, int hp, int max)
        {
            if (bar != null)
            {
                bar.maxValue = max;
                bar.value = hp;
            }

            if (text != null)
                text.text = hp.ToString();
        }
    }
}

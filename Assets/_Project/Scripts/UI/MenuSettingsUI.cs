using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Vanguard
{
    /// <summary>
    /// Botões de opções da tela inicial (som, música e vibração). Só escuta o <see cref="MenuState"/>;
    /// cada botão usa <see cref="IntEventButton"/> para pedir a troca. Nunca referencia gameplay.
    /// </summary>
    public sealed class MenuSettingsUI : MonoBehaviour
    {
        /// <summary>Um botão de opção.</summary>
        [Serializable]
        public sealed class SettingRow
        {
            [Tooltip("Valor do enum SettingType (0 Som, 1 Música, 2 Vibração).")]
            public int type;

            public TMP_Text label;
            public Image background;

            [Tooltip("Texto com a opção ligada.")]
            public string onText = "SOM\nLIGADO";

            [Tooltip("Texto com a opção desligada.")]
            public string offText = "SOM\nDESLIGADO";
        }

        [SerializeField] private SettingRow[] rows;

        [Tooltip("Cor do botão com a opção ligada.")]
        [SerializeField] private Color onColor = new Color(0.12f, 0.62f, 0.3f);

        [Tooltip("Cor do botão com a opção desligada.")]
        [SerializeField] private Color offColor = new Color(0.35f, 0.38f, 0.45f);

        [SerializeField] private MenuStateEventSO menuStateChanged;

        private void OnEnable()
        {
            if (menuStateChanged != null) menuStateChanged.RegisterListener(OnState);
        }

        private void OnDisable()
        {
            if (menuStateChanged != null) menuStateChanged.UnregisterListener(OnState);
        }

        private void OnState(MenuState state)
        {
            if (rows == null) return;

            for (int i = 0; i < rows.Length; i++)
            {
                SettingRow row = rows[i];
                if (row == null) continue;

                bool on = IsOn(state, row.type);
                if (row.label != null) row.label.SetText(on ? row.onText : row.offText);
                if (row.background != null) row.background.color = on ? onColor : offColor;
            }
        }

        private static bool IsOn(MenuState state, int type)
        {
            switch (type)
            {
                case 0: return state.sfxOn;
                case 1: return state.musicOn;
                default: return state.vibrationOn;
            }
        }
    }
}

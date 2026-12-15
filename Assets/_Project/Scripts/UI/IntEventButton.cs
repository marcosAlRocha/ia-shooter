using UnityEngine;
using UnityEngine.UI;

namespace Vanguard
{
    /// <summary>
    /// Botão que dispara um Event Channel de inteiro com um valor fixo (por exemplo, o índice de uma melhoria
    /// ou -1/+1 para trocar de fase). Como <see cref="EventButton"/>, é a forma de a interface mandar comandos
    /// ao jogo sem referenciar gameplay (CLAUDE.md §4.A).
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class IntEventButton : MonoBehaviour
    {
        [Tooltip("Canal disparado quando o botão é tocado.")]
        [SerializeField] private IntEventSO channel;

        [Tooltip("Valor enviado no canal.")]
        [SerializeField] private int value;

        private Button button;

        private void Awake()
        {
            button = GetComponent<Button>();
        }

        private void OnEnable()
        {
            button.onClick.AddListener(OnClick);
        }

        private void OnDisable()
        {
            button.onClick.RemoveListener(OnClick);
        }

        private void OnClick()
        {
            Sfx.Play(SoundId.UiClick);
            if (channel != null) channel.Raise(value);
        }
    }
}

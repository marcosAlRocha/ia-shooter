using UnityEngine;
using UnityEngine.UI;

namespace Vanguard
{
    /// <summary>
    /// Botão que apenas dispara um Event Channel ao ser tocado. É assim que a interface manda comandos
    /// ao jogo sem referenciar nenhum script de gameplay (CLAUDE.md §4.A).
    /// </summary>
    [RequireComponent(typeof(Button))]
    public sealed class EventButton : MonoBehaviour
    {
        [Tooltip("Canal disparado quando o botão é tocado.")]
        [SerializeField] private GameEventSO channel;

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
            if (channel != null) channel.Raise();
        }
    }
}

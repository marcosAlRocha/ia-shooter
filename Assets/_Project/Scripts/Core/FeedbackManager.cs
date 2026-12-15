using UnityEngine;

namespace Vanguard
{
    /// <summary>
    /// Feedback global por Event Channels: perda de soldados (número vermelho, tremor, vibração), derrota e vitória
    /// (vibração e tremor). Os feedbacks de posição (acerto, explosão, morte) vêm do gameplay pela fachada
    /// <see cref="Feedback"/>.
    /// </summary>
    public sealed class FeedbackManager : MonoBehaviour
    {
        [Header("Eventos escutados")]
        [Tooltip("Soldados perdidos (valor = quantidade).")]
        [SerializeField] private IntEventSO squadDamaged;

        [Tooltip("Derrota: vibração forte e tremor.")]
        [SerializeField] private GameEventSO gameOver;

        [Tooltip("Vitória: vibração média.")]
        [SerializeField] private GameEventSO victory;

        public static FeedbackManager Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
        }

        private void OnEnable()
        {
            if (squadDamaged != null) squadDamaged.RegisterListener(OnSquadDamaged);
            if (gameOver != null) gameOver.RegisterListener(OnGameOver);
            if (victory != null) victory.RegisterListener(OnVictory);
        }

        private void OnDisable()
        {
            if (squadDamaged != null) squadDamaged.UnregisterListener(OnSquadDamaged);
            if (gameOver != null) gameOver.UnregisterListener(OnGameOver);
            if (victory != null) victory.UnregisterListener(OnVictory);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void OnSquadDamaged(int lost)
        {
            SquadManager squad = SquadManager.Instance;
            Vector3 position = squad != null ? squad.transform.position : Vector3.zero;
            Feedback.SquadHurt(position, lost);
        }

        private void OnGameOver()
        {
            CameraShake shake = CameraShake.Instance;
            if (shake != null) shake.AddTrauma(0.6f);
            Haptics.Pulse(HapticStrength.Heavy);
        }

        private void OnVictory()
        {
            Haptics.Pulse(HapticStrength.Medium);
        }
    }
}

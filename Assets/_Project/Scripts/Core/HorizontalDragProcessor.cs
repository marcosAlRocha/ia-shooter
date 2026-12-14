namespace Vanguard
{
    /// <summary>
    /// Converte movimento horizontal do ponteiro (pixels) em deslocamento de mundo.
    /// Lógica pura, sem inércia: sem arrasto ativo o deslocamento é sempre zero.
    /// </summary>
    public sealed class HorizontalDragProcessor
    {
        private float lastX;

        public bool IsDragging { get; private set; }

        public void Begin(float pointerX)
        {
            lastX = pointerX;
            IsDragging = true;
        }

        /// <summary>Retorna o deslocamento de mundo desde a última chamada.</summary>
        public float Move(float pointerX, float worldPerPixel)
        {
            if (!IsDragging) return 0f;

            float delta = (pointerX - lastX) * worldPerPixel;
            lastX = pointerX;
            return delta;
        }

        public void End()
        {
            IsDragging = false;
        }
    }
}

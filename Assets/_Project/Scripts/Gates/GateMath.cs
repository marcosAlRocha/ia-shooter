using System;

namespace Vanguard
{
    public enum GateOperation
    {
        Add = 0,
        Subtract = 1,
        Multiply = 2,
        Divide = 3
    }

    /// <summary>
    /// Matemática pura dos portões (CLAUDE.md §5.1 e §6):
    /// subtração com piso em 0; divisão arredonda para baixo com mínimo 1 se activeCount &gt; 0;
    /// resultado limitado a 9999.
    /// </summary>
    public static class GateMath
    {
        public const string FORMAT_ADD = "+{0}";
        public const string FORMAT_SUBTRACT = "-{0}";
        public const string FORMAT_MULTIPLY = "x{0}";
        public const string FORMAT_DIVIDE = "÷{0}";
        public const string FORMAT_PLAIN = "{0}";

        /// <summary>Aplica o portão ao contador e devolve o novo total (0..9999).</summary>
        public static int Apply(GateOperation operation, int value, int activeCount)
        {
            long result;

            switch (operation)
            {
                case GateOperation.Add:
                    result = (long)activeCount + value;
                    break;

                case GateOperation.Subtract:
                    result = (long)activeCount - value;
                    break;

                case GateOperation.Multiply:
                    result = (long)activeCount * value;
                    break;

                case GateOperation.Divide:
                    if (value <= 0)
                    {
                        result = activeCount; // divisor inválido: portão sem efeito
                        break;
                    }

                    result = activeCount / value; // inteiros positivos: arredonda para baixo
                    if (activeCount > 0 && result < 1) result = 1;
                    break;

                default:
                    result = activeCount;
                    break;
            }

            if (result < 0) return 0;
            if (result > SquadRules.MAX_SQUAD) return SquadRules.MAX_SQUAD;
            return (int)result;
        }

        /// <summary>
        /// Portão favorável (azul) ou desfavorável (vermelho).
        /// Add/Multiply: favorável com value &gt;= 0 / &gt;= 1 (cruzar 0 em Add vira azul).
        /// Subtract/Divide: favorável só se não reduzem a tropa (value &lt;= 0 / &lt;= 1).
        /// </summary>
        public static bool IsFavorable(GateOperation operation, int value)
        {
            switch (operation)
            {
                case GateOperation.Add: return value >= 0;
                case GateOperation.Subtract: return value <= 0;
                case GateOperation.Multiply: return value >= 1;
                case GateOperation.Divide: return value <= 1;
                default: return true;
            }
        }

        /// <summary>
        /// Formato e número a exibir no portão, para uso com <c>TMP_Text.SetText(format, number)</c>
        /// (sem alocar string a cada mudança).
        /// </summary>
        public static string GetLabelFormat(GateOperation operation, int value, out int number)
        {
            switch (operation)
            {
                case GateOperation.Add:
                    number = value;
                    return value >= 0 ? FORMAT_ADD : FORMAT_PLAIN;

                case GateOperation.Subtract:
                    if (value >= 0)
                    {
                        number = value;
                        return FORMAT_SUBTRACT;
                    }

                    number = -value;
                    return FORMAT_ADD;

                case GateOperation.Multiply:
                    number = value;
                    return FORMAT_MULTIPLY;

                default:
                    number = value;
                    return FORMAT_DIVIDE;
            }
        }
    }
}

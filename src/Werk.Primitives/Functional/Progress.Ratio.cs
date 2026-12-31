using System;

namespace Werk.Primitives.Functional;

public readonly partial struct Progress
{
    /// <summary>
    /// Represents determinate progress as a finite fraction within <c>[0.0, 1.0]</c>.
    /// </summary>
    public readonly partial record struct Ratio
    {
        /// <summary>
        /// Initializes a new <see cref="Ratio"/>, normalizing negative zero to <c>0.0</c>.
        /// </summary>
        /// <param name="fraction">The finite completion fraction within <c>[0.0, 1.0]</c>.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="fraction"/> is non-finite or outside <c>[0.0, 1.0]</c>.</exception>
        public Ratio(double fraction)
        {
            if (!double.IsFinite(fraction) || fraction is < 0.0 or > 1.0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(fraction),
                    fraction,
                    "Progress fraction must be finite and between 0.0 and 1.0."
                );
            }

            Fraction = fraction == 0.0 ? 0.0 : fraction;
        }

        /// <summary>
        /// Gets the completion fraction within <c>[0.0, 1.0]</c>.
        /// </summary>
        public double Fraction { get; }

        /// <summary>
        /// Gets the completion percentage clamped to <c>[0.0, 100.0]</c>.
        /// </summary>
        public double Percentage => Math.Clamp(Fraction * 100.0, 0.0, 100.0);

        /// <inheritdoc />
        public override string ToString()
        {
            return FormattableString.Invariant($"{Percentage:0.##}%");
        }
    }
}

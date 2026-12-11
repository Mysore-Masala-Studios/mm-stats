using System;

namespace StatAttributes
{
    public readonly struct Die
    {
        public int Sides { get; }

        public Die(int sides)
        {
            if (sides < 2)
                throw new ArgumentOutOfRangeException(nameof(sides), "A die needs at least two faces.");
            Sides = sides;
        }

        public int Roll(Random random)
        {
            if (Sides < 2)
                throw new InvalidOperationException("Initialize the die first.");
            if (random == null)
                throw new ArgumentNullException(nameof(random));
            return random.Next(Sides) + 1;
        }

        public bool IsHighestFace(int face)
        {
            ValidateFace(face);
            return face == Sides;
        }

        public double NormalizeFace(int face)
        {
            ValidateFace(face);
            return (face - 1.0) / (Sides - 1.0);
        }

        private void ValidateFace(int face)
        {
            if (Sides < 2)
                throw new InvalidOperationException("Initialize the die first.");
            if (face < 1 || face > Sides)
                throw new ArgumentOutOfRangeException(nameof(face), "The face must belong to this die.");
        }
    }
}

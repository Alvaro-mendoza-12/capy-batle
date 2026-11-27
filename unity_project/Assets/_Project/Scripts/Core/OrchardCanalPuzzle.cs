using System;

namespace CapyMergeDefense.Core
{
    internal sealed class OrchardCanalPuzzle
    {
        internal const int Side = 4, North = 1, East = 2, South = 4, West = 8;
        private readonly int[] _pieces = new int[Side * Side];
        private readonly int[] _entries = new int[Side * Side];
        internal int SourceRow { get; }
        internal int OutletRow { get; }
        internal int TurnsLeft { get; private set; }
        internal bool Watering { get; private set; }
        internal bool Finished => Watering || TurnsLeft == 0;
        internal int Piece(int cell) => _pieces[cell];
        internal int FlowEntry(int cell) => _entries[cell];

        internal OrchardCanalPuzzle(int day)
        {
            var random = new Random(day);
            int row = SourceRow = random.Next(Side);
            // Build a continuous route before scrambling. Each column can bend through several rows.
            for (int col = 0; col < Side; col++)
            {
                int target = random.Next(Side - 1);
                if (target >= row) target++;
                int direction = target < row ? North : South;
                _pieces[row * Side + col] |= West;
                while (row != target)
                {
                    _pieces[row * Side + col] |= direction;
                    row += direction == North ? -1 : 1;
                    _pieces[row * Side + col] |= Opposite(direction);
                }
                _pieces[row * Side + col] |= East;
            }
            OutletRow = row;
            TurnsLeft = 5;
            for (int cell = 0; cell < _pieces.Length; cell++)
            {
                int original = _pieces[cell];
                bool route = original != 0;
                if (!route) original = random.Next(2) == 0 ? North | East : North | South;
                int period = Rotate(Rotate(original)) == original ? 2 : 4;
                int spins = random.Next(period);
                int piece = original;
                for (int i = 0; i < spins; i++) piece = Rotate(piece);
                if (cell == SourceRow * Side)
                {
                    while ((piece & West) != 0) { piece = Rotate(piece); spins++; }
                }
                if (route) TurnsLeft += (period - spins % period) % period;
                _pieces[cell] = piece;
            }
            Trace();
        }

        internal static int Rotate(int mask) => ((mask << 1) & 15) | ((mask >> 3) & 1);
        internal static int Opposite(int direction) => Rotate(Rotate(direction));

        internal bool Turn(int cell)
        {
            if (Finished || cell < 0 || cell >= _pieces.Length) return false;
            _pieces[cell] = Rotate(_pieces[cell]);
            TurnsLeft--;
            Trace();
            return true;
        }

        private void Trace()
        {
            Array.Clear(_entries, 0, _entries.Length);
            int cell = SourceRow * Side;
            int from = West;
            while (_entries[cell] == 0 && (_pieces[cell] & from) != 0)
            {
                _entries[cell] = from;
                int exit = _pieces[cell] ^ from;
                int x = cell % Side, y = cell / Side;
                if (exit == East && x == Side - 1)
                {
                    Watering = y == OutletRow;
                    return;
                }
                if (exit == North) y--;
                else if (exit == South) y++;
                else if (exit == East) x++;
                else x--;
                if (x < 0 || y < 0 || x >= Side || y >= Side) return;
                cell = y * Side + x;
                from = Opposite(exit);
            }
        }
    }
}

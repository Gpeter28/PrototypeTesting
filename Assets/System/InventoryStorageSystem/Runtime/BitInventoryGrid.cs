using global::System;

namespace Peter28.System.InventoryStorageSystem
{
    public sealed class BitInventoryGrid : SquareInventoryGrid
    {
        private ulong word0;
        private ulong word1;
        private ulong word2;
        private ulong word3;
        private readonly ulong[] words;

        public BitInventoryGrid(int width, int height) : base(width, height)
        {
            if (width * height > 256)
            {
                words = new ulong[(width * height + 63) / 64];
            }
        }

        public override string StorageName
        {
            get
            {
                return words == null ? "Bits256" : "BitsArray";
            }
        }

        public override long OccupancyPayloadBytes
        {
            get
            {
                return words == null ? 32 : words.LongLength * 8;
            }
        }

        public override bool CanPlace(int x, int y, int size)
        {
            if (!IsInside(x, y, size))
            {
                return false;
            }

            for (int row = y; row < y + size; row++)
            {
                int bit = row * Width + x;
                int remaining = size;
                while (remaining > 0)
                {
                    int offset = bit & 63;
                    int count = Math.Min(64 - offset, remaining);
                    ulong mask = MakeMask(count, offset);
                    if ((ReadWord(bit >> 6) & mask) != 0)
                    {
                        return false;
                    }

                    bit += count;
                    remaining -= count;
                }
            }

            return true;
        }

        public override bool IsOccupied(int x, int y)
        {
            ValidateCell(x, y);
            int bit = y * Width + x;
            return (ReadWord(bit >> 6) & (1UL << (bit & 63))) != 0;
        }

        protected override void WriteSquare(int x, int y, int size, int itemId)
        {
            for (int row = y; row < y + size; row++)
            {
                int bit = row * Width + x;
                int remaining = size;
                while (remaining > 0)
                {
                    int offset = bit & 63;
                    int count = Math.Min(64 - offset, remaining);
                    int index = bit >> 6;
                    ulong mask = MakeMask(count, offset);
                    ulong current = ReadWord(index);
                    WriteWord(index, itemId == 0 ? current & ~mask : current | mask);
                    bit += count;
                    remaining -= count;
                }
            }
        }

        private static ulong MakeMask(int count, int offset)
        {
            // C# masks shift counts: (1UL << 64) is NOT a full-word mask.
            return count == 64 ? ulong.MaxValue : ((1UL << count) - 1) << offset;
        }

        private ulong ReadWord(int index)
        {
            if (words != null)
            {
                return words[index];
            }

            switch (index)
            {
                case 0:
                    return word0;
                case 1:
                    return word1;
                case 2:
                    return word2;
                case 3:
                    return word3;
                default:
                    throw new ArgumentOutOfRangeException(nameof(index));
            }
        }

        private void WriteWord(int index, ulong value)
        {
            if (words != null)
            {
                words[index] = value;
                return;
            }

            switch (index)
            {
                case 0:
                    word0 = value;
                    break;
                case 1:
                    word1 = value;
                    break;
                case 2:
                    word2 = value;
                    break;
                case 3:
                    word3 = value;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(index));
            }
        }
    }
}

namespace Vge.Network.Packets.Server
{
    /// <summary>
    /// Атрибуты игрока
    /// </summary>
    public struct PacketS0APlayerAttributes : IPacket
    {
        public byte Id => 0x0A;

        public bool All { get; private set; }
        /// <summary>
        /// Результаты значений
        /// </summary>
        public int[] Attributes { get; private set; }

        /// <summary>
        /// Заменить один атрибут
        /// </summary>
        public PacketS0APlayerAttributes(byte index, int total)
        {
            All = false;
            Attributes = new int[] { index, total };
        }

        /// <summary>
        /// Заменить все атрибуты
        /// </summary>
        public PacketS0APlayerAttributes(int[] totals)
        {
            All = true;
            Attributes = totals;
        }

        public void ReadPacket(ReadPacket stream)
        {
            All = stream.Bool();
            if (All)
            {
                // Все
                byte count = stream.Byte();
                Attributes = new int[count];
                for (int i = 0; i < count; i++)
                {
                    Attributes[i] = stream.Int();
                }
            }
            else
            {
                // Один
                Attributes = new int[]
                {
                    stream.Byte(), stream.Int()
                };
            }
        }

        public void WritePacket(WritePacket stream)
        {
            stream.Bool(All);
            if (All)
            {
                // Все
                stream.Byte((byte)Attributes.Length);
                foreach(int total in Attributes)
                {
                    stream.Int(total);
                }
            }
            else
            {
                // Один
                stream.Byte((byte)Attributes[0]);
                stream.Int(Attributes[1]);
            }
        }
    }
}

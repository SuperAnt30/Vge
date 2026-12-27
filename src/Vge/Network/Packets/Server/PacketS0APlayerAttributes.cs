namespace Vge.Network.Packets.Server
{
    /// <summary>
    /// Атрибуты игрока
    /// </summary>
    public struct PacketS0APlayerAttributes : IPacket
    {
        public byte Id => 0x0A;

        public EnumAction Action { get; private set; }
        /// <summary>
        /// Результаты значений
        /// </summary>
        public int[] Attributes { get; private set; }

        /// <summary>
        /// Заменить один атрибут
        /// </summary>
        public PacketS0APlayerAttributes(byte index, int total, bool isAttribute)
        {
            Action = isAttribute ? EnumAction.AttributOne : EnumAction.ConditionOne;
            Attributes = new int[] { index, total };
        }

        /// <summary>
        /// Заменить все атрибуты
        /// </summary>
        public PacketS0APlayerAttributes(int[] totals, bool isAttribute)
        {
            Action = isAttribute ? EnumAction.AttributAll : EnumAction.ConditionAll;
            Attributes = totals;
        }

        public void ReadPacket(ReadPacket stream)
        {
            Action = (EnumAction)stream.Byte();
            if (Action == EnumAction.AttributAll || Action == EnumAction.ConditionAll)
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
            stream.Byte((byte)Action);
            if (Action == EnumAction.AttributAll || Action == EnumAction.ConditionAll)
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

        /// <summary>
        /// Варианты действия
        /// </summary>
        public enum EnumAction
        {
            /// <summary>
            /// Все значения аттрибут
            /// </summary>
            AttributAll,
            /// <summary>
            /// Одну значения аттрибуты
            /// </summary>
            AttributOne,
            /// <summary>
            /// Все значения состояний
            /// </summary>
            ConditionAll,
            /// <summary>
            /// Одно значения состояния
            /// </summary>
            ConditionOne,
        }
    }
}

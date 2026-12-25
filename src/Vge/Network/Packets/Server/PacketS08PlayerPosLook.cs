namespace Vge.Network.Packets.Server
{
    /// <summary>
    /// Пакет расположения игрока, при старте, телепорт, рестарте и тп
    /// </summary>
    public struct PacketS08PlayerPosLook : IPacket
    {
        public byte Id => 0x08;

        public float X { get; private set; }
        public float Y { get; private set; }
        public float Z { get; private set; }
        public float Yaw { get; private set; }
        public float Pitch { get; private set; }
        public bool IsSneaking { get; private set; }
        public EnumAction Action { get; private set; }

        /// <summary>
        /// Задать импульс игроку
        /// </summary>
        public PacketS08PlayerPosLook(EnumAction action)
        {
            Action = action;
            X = Y = Z = 0;
            Yaw = Pitch = 0;
            IsSneaking = false;
        }

        /// <summary>
        /// Задать импульс игроку
        /// </summary>
        public PacketS08PlayerPosLook(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
            Yaw = Pitch = 0;
            Action = EnumAction.Impulse;
            IsSneaking = false;
        }

        /// <summary>
        /// Задать расположение игроку
        /// </summary>
        public PacketS08PlayerPosLook(float x, float y, float z,
            float yaw, float pitch)
        {
            X = x;
            Y = y;
            Z = z;
            Yaw = yaw;
            Pitch = pitch;
            Action = EnumAction.Moving;
            IsSneaking = false;
        }

        /// <summary>
        /// Задать начальное расположение игроку
        /// </summary>
        public PacketS08PlayerPosLook(float x, float y, float z, 
            float yaw, float pitch, bool sneaking)
        {
            X = x;
            Y = y;
            Z = z;
            Yaw = yaw;
            Pitch = pitch;
            Action = EnumAction.Begin;
            IsSneaking = sneaking;
        }

        public void ReadPacket(ReadPacket stream)
        {
            Action = (EnumAction)stream.Byte();
            if (Action != EnumAction.Awaken)
            {
                X = stream.Float();
                Y = stream.Float();
                Z = stream.Float();
                if (Action == EnumAction.Moving)
                {
                    Yaw = stream.Float();
                    Pitch = stream.Float();
                }
                else if (Action == EnumAction.Begin)
                {
                    Yaw = stream.Float();
                    Pitch = stream.Float();
                    IsSneaking = stream.Bool();
                }
            }
        }

        public void WritePacket(WritePacket stream)
        {
            stream.Byte((byte)Action);
            if (Action != EnumAction.Awaken)
            {
                stream.Float(X);
                stream.Float(Y);
                stream.Float(Z);
                if (Action == EnumAction.Moving)
                {
                    stream.Float(Yaw);
                    stream.Float(Pitch);
                }
                else if (Action == EnumAction.Begin)
                {
                    stream.Float(Yaw);
                    stream.Float(Pitch);
                    stream.Bool(IsSneaking);
                }
            }
        }

        /// <summary>
        /// Варианты действия
        /// </summary>
        public enum EnumAction
        {
            /// <summary>
            /// Начальный запуск игрока
            /// </summary>
            Begin = 0,
            /// <summary>
            /// Перемещение
            /// </summary>
            Moving = 1,
            /// <summary>
            /// Импульс
            /// </summary>
            Impulse = 2,
            /// <summary>
            /// Пробудить
            /// </summary>
            Awaken = 3
        }
    }
}

namespace Vge.Network.Packets.Client
{
    /// <summary>
    /// Пакет падения игрока
    /// </summary>
    public struct PacketC0CPlayerFall : IPacket
    {
        public byte Id => 0x0C;

        /// <summary>
        /// Скорость падения, отрицательное значение
        /// </summary>
        public float Rate { get; private set; }
        /// <summary>
        /// Расстояние падения в блоках
        /// </summary>
        public float Distance { get; private set; }
        /// <summary>
        /// Мягкость
        /// </summary>
        public float Softness { get; private set; }

        public PacketC0CPlayerFall(float rate, float distance, float softness)
        {
            Rate = rate;
            Distance = distance;
            Softness = softness;
        }

        public void ReadPacket(ReadPacket stream)
        {
            Rate = stream.Float();
            Distance = stream.Float();
            Softness = stream.Float();
        }
        public void WritePacket(WritePacket stream)
        {
            stream.Float(Rate);
            stream.Float(Distance);
            stream.Float(Softness);
        }
    }
}

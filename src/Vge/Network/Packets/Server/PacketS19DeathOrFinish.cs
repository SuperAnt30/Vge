namespace Vge.Network.Packets.Server
{
    /// <summary>
    /// Пакет статуса игрока, умирае или конец игры
    /// </summary>
    public struct PacketS19DeathOrFinish : IPacket
    {
        public byte Id => 0x19;

        /// <summary>
        /// Строка сообщения
        /// </summary>
        public string Text { get; private set; }
        /// <summary>
        /// Умер. flash - конец игры
        /// </summary>
        public bool Die { get; private set; }

        /// <summary>
        /// Поставить проверку на загрузку начальная и финишная
        /// </summary>
        public PacketS19DeathOrFinish(string text, bool die)
        {
            Text = text;
            Die = die;
        }

        public void ReadPacket(ReadPacket stream)
        {
            Die = stream.Bool();
            Text = stream.String();
        }

        public void WritePacket(WritePacket stream)
        {
            stream.Bool(Die);
            stream.String(Text);
        }
    }
}

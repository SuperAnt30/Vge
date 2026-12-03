namespace Vge.Network.Packets.Client
{
    /// <summary>
    /// Респавн игрока
    /// </summary>
    public struct PacketC16Respawn : IPacket
    {
        public byte Id => 0x16;

        public void ReadPacket(ReadPacket stream) { }

        public void WritePacket(WritePacket stream) { }
    }
}

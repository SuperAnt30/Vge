using System.Runtime.CompilerServices;
using Vge.Games;
using Vge.Network;
using Vge.Network.Packets.Client;

namespace Mvk2.Network
{
    /// <summary>
    /// Обработка серверных пакетов для клиента MVK
    /// </summary>
    public class ProcessServerPacketsMvk
    {
        /// <summary>
        /// Основной сервер
        /// </summary>
        private readonly GameServer _server;

        public ProcessServerPacketsMvk(GameServer server) 
            => _server = server;

        /// <summary>
        /// Инициализация пакета пришедшие с клиента
        /// </summary>
        public IPacket PacketsInit(byte index)
        {
            // Пакеты только от 0х80
            switch (index)
            {
                //case 0x8F: return new PacketC0FPointNavigator();
            }

            return null;
        }

        /// <summary>
        /// Вызов самого пакета
        /// </summary>
        public void ReceivePacket(SocketPacket sp)
        {
            // Пакеты только от 0х80
            switch (sp.Packet.Id)
            {
                //case 0x8F: _Handle0FPointNavigator(sp.Side, (PacketC0FPointNavigator)sp.Packet); break;
            }
        }

        /// <summary>
        /// Пакет точки навигации
        /// </summary>
        //[MethodImpl(MethodImplOptions.AggressiveInlining)]
        //private void _Handle0FPointNavigator(SocketSide socketSide, PacketC0FPointNavigator packet)
        //    => _server.Players.FindPlayerBySocket(socketSide)?.PacketPointNavigator(packet);
    }
}

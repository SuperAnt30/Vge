using System.Runtime.CompilerServices;
using Vge.Games;
using Vge.Network;
using Vge.Network.Packets.Server;

namespace Mvk2.Network
{
    /// <summary>
    /// Обработка клиентсиких пакетов для сервером MVK
    /// </summary>
    public class ProcessClientPacketsMvk
    {
        /// <summary>
        /// Основной клиент
        /// </summary>
        private readonly GameBase _game;

        public ProcessClientPacketsMvk(GameBase game) => _game = game;

        /// <summary>
        /// Инициализация пакета пришедшие с сервера
        /// </summary>
        public IPacket PacketsInit(byte index)
        {
            // Пакеты только от 0х80
            switch (index)
            {
                //case 0x8C: return new PacketS2CNavigatorManager();
            }
            return null;
        }

        /// <summary>
        /// Вызов самого пакета
        /// </summary>
        public void ReceivePacket(IPacket packet)
        {
            // Пакеты только от 0х80
            switch (packet.Id)
            {
                //case 0x8C: _Handle2CNavigatorManager((PacketS2CNavigatorManager)packet); break;
            }
        }

        /// <summary>
        /// Пакет менеджера навигации
        /// </summary>
        //[MethodImpl(MethodImplOptions.AggressiveInlining)]
        //private void _Handle2CNavigatorManager(PacketS2CNavigatorManager packet)
        //    => _game.Player.PacketNavigatorManager(packet);

    }
}

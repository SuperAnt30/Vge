using System;
using Vge.Entity.Player;
using Vge.Network.Packets.Server;

namespace Vge.Entity.Attributes
{
    /// <summary>
    /// Объект отвечает за состояние игрока для клиента
    /// </summary>
    public class ConditionPlayerClient : ConditionPlayer
    {
        public ConditionPlayerClient(PlayerBase player) : base(player) { }

        /// <summary>
        /// Получили пакет с сервера
        /// </summary>
        public override void ReceivedPacket(PacketS0APlayerAttributes packet)
        {
            if (packet.Action == PacketS0APlayerAttributes.EnumAction.ConditionAll)
            {
                _hunger = (short)packet.Attributes[0];
                _air = (short)packet.Attributes[1];
                _stamina = (short)packet.Attributes[2];
                _energy = (short)packet.Attributes[3];

                _UpStaminaMax();
                _OnHealthChanged();
                _OnChanged();
            }
            else
            {
                // Один параметр
                switch (packet.Attributes[0])
                {
                    case 0: 
                        _hunger = (short)packet.Attributes[1];
                        _OnHealthChanged();
                        break;
                    case 1: _air = (short)packet.Attributes[1]; break;
                    case 2: 
                        _stamina = (short)packet.Attributes[1];
                        _OnChanged();
                        break;
                    case 3: 
                        _energy = (short)packet.Attributes[1];
                        _UpStaminaMax();
                        _OnChanged();
                        break;
                }
            }
        }

        #region Event

        /// <summary>
        /// Событие изменён
        /// </summary>
        public event EventHandler Changed;
        /// <summary>
        /// Событие изменён
        /// </summary>
        protected void _OnChanged() => Changed?.Invoke(this, new EventArgs());

        #endregion
    }
}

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
                _air = (short)packet.Attributes[0];
                _stamina = (short)packet.Attributes[1];
                _energy = (short)packet.Attributes[2];
            }
            else
            {
                // Один параметр
                switch (packet.Attributes[0])
                {
                    case 0: _air = (short)packet.Attributes[1]; break;
                    case 1: _stamina = (short)packet.Attributes[1]; break;
                    case 2: _energy = (short)packet.Attributes[1]; break;
                }
            }
        }

        /// <summary>
        /// Получить коэффициент 0..1 кислорода
        /// </summary>
        public float CoefficientAir()
        {
            if (_air < 0) return 0;
            short max = GetAirMax();
            if (_air != max && max > 0)
            {
                return _air / (float)max;
            }
            return 1f;
        }

        /// <summary>
        /// Получить коэффициент 0..1 хп
        /// </summary>
        public float CoefficientHelath()
        {
            float value = GetHealth();
            if (value < 0) return 0;
            float max = GetHelathMax();
            if (value != max && max > 0)
            {
                return value / max;
            }
            return 1f;
        }

        /// <summary>
        /// Получить коэффициент 0..1 выносливости
        /// </summary>
        public float CoefficientStamina()
        {
            if (_stamina < 0) return 0;
            short max = GetStaminaMax();
            if (_stamina != max && max > 0)
            {
                return _stamina / (float)max;
            }
            return 1f;
        }

        /// <summary>
        /// Получить коэффициент 0..1 энергии
        /// </summary>
        public float CoefficientEnergy()
        {
            if (_energy < 0) return 0;
            short max = GetEnergyMax();
            if (_energy != max && max > 0)
            {
                return _energy / (float)max;
            }
            return 1f;
        }
    }
}

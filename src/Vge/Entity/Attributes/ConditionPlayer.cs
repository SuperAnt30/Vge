using System.Runtime.CompilerServices;
using Vge.Entity.Player;

namespace Vge.Entity.Attributes
{
    /// <summary>
    /// Объект отвечает за состояние игрока
    /// </summary>
    public abstract class ConditionPlayer : ConditionBase
    {
        /// <summary>
        /// Объект игрока
        /// </summary>
        private readonly PlayerBase _player;

        /// <summary>
        /// Выносливость
        /// </summary>
        protected short _stamina;
        /// <summary>
        /// Энергия
        /// </summary>
        protected short _energy;
        /// <summary>
        /// Голод
        /// </summary>
        protected short _hunger;

        public ConditionPlayer(PlayerBase player) : base(player)
            => _player = player;

        #region Air

        /// <summary>
        /// Максимальное количество кислорода.
        /// 300 = 15 сек
        /// </summary>
        public override short GetAirMax() => 200;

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

        #endregion

        #region Helath

        /// <summary>
        /// Максимальное значение здоровья сущности
        /// </summary>
        public override float GetHelathMax() => 10;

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

        #endregion

        #region Stamina

        /// <summary>
        /// Задать параметр выносливости
        /// </summary>
        public virtual void SetStamina(short value) => _stamina = value;
        /// <summary>
        /// Получить параметр выносливости
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public short GetStamina() => _stamina;
        /// <summary>
        /// Максимальное количество выносливости.
        /// 500 = 25 сек бега
        /// </summary>
        public virtual short GetStaminaMax() => 500;

        /// <summary>
        /// Максимальное ли значение у выносливости
        /// </summary>
        //public bool IsStaminaMax() => _stamina == GetStaminaMax();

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

        #endregion

        #region Energy

        /// <summary>
        /// Задать параметр энергии
        /// </summary>
        public virtual void SetEnergy(short value) => _energy = value;
        /// <summary>
        /// Получить параметр энергии
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public short GetEnergy() => _energy;
        /// <summary>
        /// Максимальное количество энергии
        /// 500 = 25 сек бега
        /// </summary>
        public virtual short GetEnergyMax() => 500;

        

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

        #endregion

        public override string ToString()
        {
            return "Health: " + GetHealth() + "/" + GetHelathMax()
                + " Air: " + GetAir() + "/" + GetAirMax()
                + " Stamina: " + GetStamina() + "/" + GetStaminaMax()
                + " Energy: " + GetEnergy() + "/" + GetEnergyMax();
        }
    }
}

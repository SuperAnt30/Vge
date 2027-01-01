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
        /// Голод
        /// </summary>
        protected short _hunger;
        /// <summary>
        /// Выносливость
        /// </summary>
        protected short _stamina;
        /// <summary>
        /// Логический максимум выносливости с учётом энергии
        /// </summary>
        protected short _staminaMax;
        /// <summary>
        /// Энергия
        /// </summary>
        protected short _energy;

        private readonly PlayerBase _player;

        public ConditionPlayer(PlayerBase player) : base(player) 
            => _player = player;

        /// <summary>
        /// Коэффициент 0..1 значения от максимума
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected static float _Ratio(float value, float max)
        {
            if (max <= 0 || value <= 0) return 0;
            return value >= max ? 1f : value / max;
        }

        #region Helath

        /// <summary>
        /// Максимальное значение здоровья сущности
        /// </summary>
        public override float GetHealthMax() => 10 + _player.Attributes.GetBonusHelath();

        /// <summary>
        /// Получить коэффициент 0..1 хп
        /// </summary>
        public float CoefficientHelath() => _Ratio(GetHealth(), GetHealthMax());

        #endregion

        #region Air

        /// <summary>
        /// Максимальное количество кислорода.
        /// 300 = 15 сек
        /// </summary>
        public override int GetAirMax() => 200 + _player.Attributes.GetBonusAir();

        /// <summary>
        /// Получить коэффициент 0..1 кислорода
        /// </summary>
        public float CoefficientAir() => _Ratio(_air, GetAirMax());

        #endregion

        #region Hunger

        /// <summary>
        /// Задать параметр голода
        /// </summary>
        public virtual void SetHunger(short value) => _hunger = value;

        /// <summary>
        /// Получить параметр голода
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public short GetHunger() => _hunger;

        /// <summary>
        /// Максимальное количество голода
        /// </summary>
        public virtual int GetHungerMax() => 100;

        /// <summary>
        /// Получить строку голода
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string ToHunger() => GetHunger() + "/" + GetHungerMax();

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
        public virtual int GetStaminaMax() => 500 + _player.Attributes.GetBonusStamina();

        /// <summary>
        /// Получить коэффициент 0..1 выносливости
        /// </summary>
        public float CoefficientStamina() => _Ratio(_stamina, GetStaminaMax());

        /// <summary>
        /// Коэффициент 0..1 логического максимума от полного
        /// (на HUD — граница, за которой полоса «закрыта» усталостью)
        /// </summary>
        public float CoefficientStaminaMax() => _Ratio(_staminaMax, GetStaminaMax());

        /// <summary>
        /// Получить строку выносливости
        /// </summary>
        public string ToStamina() => _stamina + "/" + GetStaminaMax();

        #endregion

        /// <summary>
        /// Перерасчитать логический максимум из-за изменения энергии
        /// </summary>
        protected void _UpStaminaMax()
        {
            int max = GetStaminaMax();
            int energyMax = GetEnergyMax();
            int value = energyMax > 0 ? max * _energy / energyMax : max;

            // Нижний порог, чтобы уставший игрок мог хотя бы немного бежать: 10%
            //int min = max / 10;
            //if (value < min) value = min;

            _staminaMax = (short)value;
            if (_stamina > _staminaMax) _stamina = _staminaMax;
        }

        #region Energy

        /// <summary>
        /// Задать параметр энергии
        /// </summary>
        public virtual void SetEnergy(short value)
        {
            _energy = value;
            _UpStaminaMax();
        }

        /// <summary>
        /// Получить параметр энергии
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public short GetEnergy() => _energy;
        /// <summary>
        /// Максимальное количество энергии
        /// 120 = 3 игровых дня, такт списания раз в 30 сек
        /// </summary>
        public virtual int GetEnergyMax() => 120 + _player.Attributes.GetBonusEnergy();

        /// <summary>
        /// Получить коэффициент 0..1 энергии
        /// </summary>
        public float CoefficientEnergy() => _Ratio(_energy, GetEnergyMax());

        /// <summary>
        /// Получить строку энергии
        /// </summary>
        public string ToEnergy() => _energy + "/" + GetEnergyMax();

        #endregion

        public override string ToString()
        {
            return "Health: " + GetHealth() + "/" + GetHealthMax()
                + " Air: " + _air + "/" + GetAirMax()
                + " Stamina: " + _stamina + "/" + _staminaMax + "(" + GetStaminaMax() + ")"
                + " Energy: " + _energy + "/" + GetEnergyMax();
        }
    }
}

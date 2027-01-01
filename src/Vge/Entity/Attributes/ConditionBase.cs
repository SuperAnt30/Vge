using System;
using System.Runtime.CompilerServices;
using Vge.NBT;
using Vge.Network.Packets.Server;
using WinGL.Util;

namespace Vge.Entity.Attributes
{
    /// <summary>
    /// Объект отвечает за состояние сущности
    /// </summary>
    public class ConditionBase
    {
        /// <summary>
        /// Объект сущнеости
        /// </summary>
        private readonly EntityLiving _entity;

        /// <summary>
        /// Кислород
        /// </summary>
        protected short _air;

        public ConditionBase(EntityLiving entity) => _entity = entity;

        /// <summary>
        /// Сгенерировать массив всех параметров для передачи по сети
        /// </summary>
        public virtual int[] ToAllArray() => new int[0];

        /// <summary>
        /// Получили пакет с сервера
        /// </summary>
        public virtual void ReceivedPacket(PacketS0APlayerAttributes packet) { }

        /// <summary>
        /// Респавн
        /// </summary>
        public virtual void Respawn()
        {
            SetHealth((short)GetHealthMax());
            SetAir((short)GetAirMax());
        }

        #region Health

        /// <summary>
        /// Уровень здоровья
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public short GetHealth() => _entity.MetaData.GetShort(1);

        /// <summary>
        /// Задать уровень здоровья
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetHealth(short health)
        {
            _entity.MetaData.UpdateObject(1, (short)Mth.Clamp(health, 0, GetHealthMax()));
            _OnHealthChanged();
        }

        /// <summary>
        /// Максимальное значение здоровья сущности
        /// </summary>
        public virtual int GetHealthMax() => 100;

        /// <summary>
        /// Увеличить хп
        /// </summary>
        public bool HealthAdd(int amount)
        {
            int health = GetHealth();
            if (health > 0)
            {
                int healthNew = health + amount;
                if (healthNew > GetHealthMax()) healthNew = GetHealthMax();
                if (health != healthNew)
                {
                    SetHealth((short)healthNew);
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Получить строку здоровья
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string ToHealth() => GetHealth() + "/" + GetHealthMax();

        #endregion

        #region Air

        /// <summary>
        /// Задать параметр кислорода
        /// </summary>
        public virtual void SetAir(short value) => _air = value;

        /// <summary>
        /// Получить параметр кислорода
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public short GetAir() => _air;

        /// <summary>
        /// Максимальное количество кислорода.
        /// 300 = 15 сек
        /// </summary>
        public virtual int GetAirMax() => 300;

        /// <summary>
        /// С какой скоростью востанавливается килсород
        /// </summary>
        protected virtual int _GetAirAddPoint(int point) => point;

        /// <summary>
        /// Увеличть кислород
        /// </summary>
        public void AirAdd(int point)
        {
            int air = GetAir();
            int max = GetAirMax();
            if (air < max)
            {
                // Воссстановление кислорода в 2 раза быстрее
                air += _GetAirAddPoint(point);
                if (air > max) air = max;
                SetAir((short)air);
            }
        }

        #endregion

        

        /// <summary>
        /// Каждый такт на сервере, покуда только для игроков
        /// </summary>
        public virtual void UpdateServer() { }

        #region NBT

        public void WriteToNBT(TagCompound nbt)
        {
            TagCompound tag = new TagCompound();
            tag.SetShort("Health", GetHealth());
            tag.SetShort("Air", GetAir());
            _WriteToNBT(tag);

            nbt.SetTag("Condition", tag);
        }

        public void ReadFromNBT(TagCompound nbt) 
        {
            TagCompound tag = nbt.GetCompoundTag("Condition");

            SetHealth(tag.GetShort("Health"));
            SetAir(tag.GetShort("Air"));
            _ReadFromNBT(tag);
        }

        protected virtual void _WriteToNBT(TagCompound nbt) { }
        protected virtual void _ReadFromNBT(TagCompound nbt) { }

        #endregion

        #region Event

        /// <summary>
        /// Событие изменено здоровье или голод
        /// </summary>
        public event EventHandler HealthChanged;
        /// <summary>
        /// Событие изменено здоровье или голод
        /// </summary>
        protected void _OnHealthChanged() => HealthChanged?.Invoke(this, new EventArgs());

        #endregion
    }
}

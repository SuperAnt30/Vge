using System;
using System.Runtime.CompilerServices;
using Vge.World;
using Vge.World.Block;
using WinGL.Util;

namespace Vge.Entity
{
    /// <summary>
    /// Абстрактный класс урона сущности, только для сервера
    /// </summary>
    public abstract class DamageBase
    {
        /// <summary>
        /// Интервал в тактох для Огня
        /// </summary>
        private const int _invulnerableFire = 5;
        /// <summary>
        /// Стартавая неуязвимость при уроне в атаках огня, лавы, кактуса и подобного
        /// </summary>
        private const int _invulnerableBeginDefault = 2;

        /// <summary>
        /// Стартавая неуязвимость при уроне в атаках огня, лавы, кактуса и подобного
        /// </summary>
        private int _invulnerableBegin = 0;
        /// <summary>
        /// Неуязвимость при уроне в тиках огня, лавы, кактуса и подобного
        /// </summary>
        private int _invulnerable;
        /// <summary>
        /// Параметр долголетия сущности в огне в тактах
        /// </summary>
        private int _fireTakt;

        /// <summary>
        /// Имеется ли у сущности иммунитет от горения в огне и лаве
        /// </summary>
        public virtual bool IsImmuneToFire() => false;
        /// <summary>
        /// Имеется ли у сущности иммунитет к отсутствии воздуха
        /// </summary>
        public virtual bool IsImmuneToNoAir() => false;
        /// <summary>
        /// Имеется ли у сущности иммунитет к падению
        /// </summary>
        public virtual bool IsImmuneToFall() => false;
        /// <summary>
        /// Имеется ли у сущности иммунитет на всё
        /// </summary>
        public virtual bool IsImmuneToAll() => false;

        /// <summary>
        /// Респавн сущности, сбросить все уронные параметры, и запустить доп иммунитет
        /// </summary>
        public virtual void Respawn()
        {
            _invulnerable = 100;
            _fireTakt = 0;
        }

        /// <summary>
        /// Обновление в игровом такте
        /// </summary>
        public virtual void Update()
        {
            _UpdateInvulnerable();
        }

        /// <summary>
        /// Сущность получает урон, только на сервере.
        /// low - high = 0-n Высота удара по сущности. 
        /// high = -1 удар по всему телу, 
        /// high = -2 удар повсему телу без урона по одежде
        /// </summary>
        /// <returns>true - урон был нанесён</returns>
        public bool OnAttack(DamageSource source, float low, float high, float damage, EntityLiving entityAttack = null)
            => OnAttack(source, GetBodyParts(low, high), damage, entityAttack);

        /// <summary>
        /// Сущность получает урон, только на сервере.
        /// parts = 0 удар повсему телу без урона по одежде
        /// parts = N удар по всему телу
        /// </summary>
        /// <returns>true - урон был нанесён</returns>
        public virtual bool OnAttack(DamageSource source, int parts, float damage,
            EntityLiving entityAttack = null)
        {
            //Console.WriteLine("OnAttack " + damage + " p:" + parts);
            if (IsImmuneToAll() && !source.IsIgnoreImmunity) return false;
            if (IsImmuneToFall() && source == DamageSource.Fall) return false;
            if (IsImmuneToNoAir() && source == DamageSource.Drown) return false;
            if (IsImmuneToFire() && source.IsFire) return false;

            bool isLavaOrFire = source == DamageSource.InFire
                || source == DamageSource.Lava;

            damage *= _GetBodyMultiplier(parts);

            //Console.WriteLine("BodyMultiplier " + damage);

            if (damage > 0)
            {
                bool result;
                if (isLavaOrFire && _invulnerableBegin > 0)
                {
                    _invulnerableBegin--;
                    result = false;
                    damage = 0;
                    //Console.WriteLine("Zero");
                }
                else
                {
                    result = true;
                    // броня уменьшает урон и изнашивается
                    damage = _ApplyArmor(source, parts, damage);
                    if (damage < 0) damage = 0;
                }
                _OnAttack(source, parts, damage, entityAttack);
                return result;
            }
            return false;
        }

        /// <summary>
        /// Атака уже после проверок имунитетов
        /// </summary>
        /// <returns>true - урон был нанесён</returns>
        protected virtual void _OnAttack(DamageSource source, int parts, float damage, EntityLiving entityAttack) { }

        /// <summary>
        /// Броня на задетых частях: уменьшить урон и износить одежду
        /// </summary>
        protected virtual float _ApplyArmor(DamageSource source, int parts, float damage) => damage;

        /// <summary>
        /// После обнавления наличие блоков в каких находится сущность
        /// Вода, огонь, лава, и прочее
        /// </summary>
        public virtual void AvailabilityBlocksAfterUpdate(GroupBlocks group, EntityLiving entity)
        {
            if (entity.IsDying()) return;

            // Проверяем огонь, лаву и прочее
            if (entity.PresenceBlocks.IsOnFire)
            {
                _CheckAttackInFire(group, entity);
            }
            else
            {
                // Активировать стартувую неуязвимость
                _invulnerableBegin = _invulnerableBeginDefault;

                if (entity.PresenceBlocks.IsInLiquid && entity.InFire())
                {
                    // Нахожусь в воде, это не лава надо тушить
                    entity.SetInFire(false);
                    _fireTakt = 0;
                    _ExtinguishFX(entity);
                }
            }

            _DrownServer(entity);
        }

        #region Fire

        /// <summary>
        /// Проверка, когда попали в огонь, на защиту, чтоб урон в каждом такте не наносился
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool CheckAttackInFire()
        {
            if (_invulnerable > 0) return false;
            _invulnerable = _invulnerableFire;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected void _UpdateInvulnerable()
        {
            if (_invulnerable > 0)
            {
                _invulnerable--;
            }
        }

        /// <summary>
        /// Погасить, звук, эффекты
        /// </summary>
        protected virtual void _ExtinguishFX(EntityLiving entity) { }

        /// <summary>
        /// Проверка атаки и импулса в огне только на сервере
        /// </summary>
        protected void _CheckAttackInFire(GroupBlocks group, EntityLiving entity)
        {
            if (!IsImmuneToFire() && CheckAttackInFire())
            {
                int count = group.ListBlock.Count;
                BlockLocation location;
                float height = entity.Size.GetHeight();
                int parts = 0;
                bool found = false;
                BlockLocation fire = default;

                for (int i = 0; i < count; i++)
                {
                    location = group.ListBlock[i];
                    if (location.State.GetBlock().Material.FireHazard)
                    {
                        // Атака
                        // В огне,

                        float lo = Mth.Max(location.Pos.Y, entity.PosY) - entity.PosY;
                        float hi = Mth.Min(location.Pos.Y + 1f, entity.PosY + height) - entity.PosY;

                        parts |= GetBodyParts(lo, hi);
                        if (!found || location.Pos.Y < fire.Pos.Y)
                        { 
                            fire = location; 
                            found = true;
                        }

                        
                    }
                }

                if (found)
                {
                    //Console.WriteLine("Fire " + parts);
                    if (OnAttack(DamageSource.InFire, parts, .5f))
                    {
                        // Поджигаем сущность
                        _SetFire(160); // огонь
                        //_SetFire(300); // лава
                    }

                    // Импульс 
                    if (entity.Physics != null)
                    {
                        Vector2 vec = GetImpulseFire(entity, fire.Pos);
                        entity.Physics.ImpulseX += vec.X;
                        entity.Physics.ImpulseZ += vec.Y;
                    }
                }
            }
        }

        public Vector2 GetImpulseFire(EntityLiving entity, BlockPos pos)
        {
            float dx = entity.PosX - (pos.X + .5f);
            float dz = entity.PosZ - (pos.Z + .5f);
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            if (len > .01f)
            {
                return new Vector2(dx / len * .2f, dz / len * .2f);
            }
            // Стоим точно в центре блока — назад от взгляда, как было
            return Glm.Ray2d(entity.RotationYaw) * -.2f;
        }

        /// <summary>
        /// Части тела, которых касается отрезок высоты (от ног сущности, в блоках)
        /// hight = -1 удар по всему телу, 
        /// hight = -2 удар по всему телу без урона по одежде
        /// </summary>
        public virtual int GetBodyParts(float low, float hight) => -1;

        /// <summary>
        /// Множитель урона по самой уязвимой из задетых частей
        /// </summary>
        protected virtual float _GetBodyMultiplier(int parts) => 1;

        /// <summary>
        /// Задать время сколько будет горет сущность в тактах
        /// </summary>
        private void _SetFire(int takt)
        {
            if (_fireTakt < takt)
            {
                // Сколько тактов до конца текущей секунды горения (0, если не горит)
                int phase = _fireTakt % 20;
                // Целые секунды от takt + сохранённая фаза
                int f = takt - takt % 20 + phase;
                // Но не меньше запрошенного
                _fireTakt = f < takt ? f + 20 : f;
            }
        }

        /// <summary>
        /// Оневой счётчик, когда сущность горит.
        /// Раз в секунду возвращает true если горит. При последнем горении тоже возвращает true
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected bool _UpdateFire()
        {
            if (_fireTakt > 0)
            {
                _fireTakt--;
                return _fireTakt % 20 == 0;
            }
            return false;
        }

        /// <summary>
        /// Сущность ещё находится ли в огне, по счётчику тактов огня
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        protected bool _IsFire() => _fireTakt > 0;

        #endregion

        #region Air

        /// <summary>
        /// Определяем тонем ли мы
        /// </summary>
        protected void _DrownServer(EntityLiving entity)
        {
            if (entity.PresenceBlocks.IsNoAir) 
            {
                // В Воде
                if (!IsImmuneToNoAir())
                {
                    entity.Condition.SetAir(_DecreaseAirSupply(entity));
                    if (entity.Condition.GetAir() == -20)
                    {
                        entity.Condition.SetAir(0);
                        OnAttack(DamageSource.Drown, 0, 1f);
                        // эффект раз в секунду, и урон
                        _ImDrowningFX();
                    }
                }
            }
            else
            {
                short air = entity.Condition.GetAir();
                short max = entity.Condition.GetAirMax();
                if (air < max)
                {
                    // Воссстановление кислорода в 2 раза быстрее
                    air += 2;
                    if (air > max) air = max;
                    entity.Condition.SetAir(air);
                }
            }   
        }

        /// <summary>
        /// Уменьшает подачу воздуха сущности под водой
        /// </summary>
        protected virtual short _DecreaseAirSupply(EntityLiving entity)
        {
            short air = entity.Condition.GetAir();
            air--;
            return air;
        }

        /// <summary>
        /// Я тону эффекты, раз в секунду
        /// </summary>
        protected virtual void _ImDrowningFX() { }

        #endregion
    }
}

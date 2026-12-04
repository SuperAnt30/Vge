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
        private int _invulnerableBegin = 0;
        /// <summary>
        /// Неуязвимость при уроне в тиках огня, лавы, кактуса и подобного
        /// </summary>
        private int _invulnerable;

        /// <summary>
        /// Имеется ли у сущности иммунитет от горения в огне и лаве
        /// </summary>
        public virtual bool IsImmuneToFire() => false;
        /// <summary>
        /// Имеется ли у сущности иммунитет к отсутствии воздуха
        /// </summary>
        public virtual bool IsImmuneToLackOfAir() => false;
        /// <summary>
        /// Имеется ли у сущности иммунитет к падению
        /// </summary>
        public virtual bool IsImmuneToFall() => false;
        /// <summary>
        /// Имеется ли у сущности иммунитет на всё
        /// </summary>
        public virtual bool IsImmuneToAll() => false;

        /// <summary>
        /// Обновление в игровом такте
        /// </summary>
        public virtual void Update()
        {
            _UpdateInvulnerable();
        }

        /// <summary>
        /// Сущность получает урон, только на сервере.
        /// hiyY = 0-n Высота удара по сущности. 
        /// hitY = -1 удар по всему телу, 
        /// hitY = -2 = удар повсему телу без урона по одежде
        /// </summary>
        /// <returns>true - урон был нанесён</returns>
        public virtual bool OnAttack(byte source, float hitY, float damage,
            EntityLiving entityAttack = null)
        {
            //Console.Write("OnAttack " + damage);
            if (IsImmuneToAll() && source != (byte)EnumDamageSource.OutOfWorld) return false;
            if (IsImmuneToFall() && source == (byte)EnumDamageSource.Fall) return false;
            if (IsImmuneToLackOfAir() && source == (byte)EnumDamageSource.Drown) return false;

            bool isLavaOrFire = source == (byte)EnumDamageSource.InFire
                || source == (byte)EnumDamageSource.OnFire
                || source == (byte)EnumDamageSource.Lava;

            if (IsImmuneToFire() && isLavaOrFire) return false;
            
            damage = _GetDamageFromBody(source, hitY, damage);
           // Console.WriteLine(" => " + damage);
            if (damage > 0)
            {
                bool result;
                if (isLavaOrFire && _invulnerableBegin > 0)
                {
                    _invulnerableBegin--;
                    result = false;
                    damage = 0;
                    Console.WriteLine("Zero");
                }
                else
                {
                    result = true;
                }
                _OnAttack(source, damage, entityAttack);
                return result;
            }
            return false;
        }

        /// <summary>
        /// Атака уже после проверок имунитетов
        /// </summary>
        /// <returns>true - урон был нанесён</returns>
        protected virtual void _OnAttack(byte source, float damage, EntityLiving entityAttack) { }

        /// <summary>
        /// Получить урон от расположения по телу.
        /// 1. Коэффицент в голову или другую чась тиела
        /// 2. Защита от брони
        /// 3. Защита от магии
        /// </summary>
        /// <param name="hitY">Высота удара по сущности. если -1 = удар по всему телу, если -2 = удар повсему телу без урона по одежде</param>
        protected virtual float _GetDamageFromBody(byte source, float hitY, float damage) => damage;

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
        /// Активировать стартувую неуязвимость
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void InvulnerableBeginReset() => _invulnerableBegin = 2;


        /// <summary>
        /// Проверка атаки и импулса в огне только на сервере
        /// </summary>
        public void CheckAttackInFire(GroupBlocks group, EntityLiving entity)
        {
            if (!IsImmuneToFire() && CheckAttackInFire())
            {
                int count = group.ListBlock.Count;
                BlockLocation location;

                for (int i = 0; i < count; i++)
                {
                    location = group.ListBlock[i];
                    if (location.State.GetBlock().Material.FireHazard)
                    {
                        // Атака
                        // В огне,
                        float hitY = location.Pos.Y + .5f - entity.PosY;

                        Console.WriteLine("Fire " + hitY);
                        OnAttack((byte)EnumDamageSource.InFire,
                            hitY, .5f);

                        // Импульс 
                        if (entity.Physics != null)
                        {
                            // Для сущностей где физика на сервере (Mob)
                            Vector2 vec = Glm.Ray2d(entity.RotationYaw);
                            entity.Physics.ImpulseX += vec.X * -.2f;
                            entity.Physics.ImpulseZ += vec.Y * -.2f;
                        }
                    }
                }
            }
        }
    }
}

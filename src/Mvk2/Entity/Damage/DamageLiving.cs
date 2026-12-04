using Mvk2.Entity.Particle;
using System;
using Vge.Entity;
using Vge.Entity.Particle;
using Vge.Entity.Player;
using Vge.World;
using WinGL.Util;

namespace Mvk2.Entity.Damage
{
    /// <summary>
    /// Класс урона для живых сущностей, мобов и игроков
    /// </summary>
    public class DamageLiving : DamageBase
    {
        /// <summary>
        /// Сколько тактов сущность будет видна, покуда не исчезнет
        /// </summary>
        private static int _tiktOfDeath = 60;
        /// <summary>
        /// Сущность к которой прекреплена физика
        /// </summary>
        protected readonly EntityLiving _entity;

        /// <summary>
        /// Оставшееся время эта сущность должна вести себя как «мертвая», то есть иметь в мире труп.
        /// </summary>
        public int DeathTime { get; protected set; } = 0;

        /// <summary>
        /// Счётчик огня, для частичек
        /// </summary>
        private int _fire;

        public DamageLiving(EntityLiving entity)
        {
            _entity = entity;
        }

        /// <summary>
        /// Обновление в игровом такте
        /// </summary>
        public override void Update()
        {
            _UpdateInvulnerable();

            if (_entity.IsDying())
            {
                if (_entity is EntityMob)
                {
                    // если нет хп обновлям смертельную картинку
                    if (DeathTime != -1)
                    {
                        DeathTime++;
                        if (DeathTime >= _tiktOfDeath)
                        {
                            WorldServer worldServer = _entity.GetWorldServer();
                            // Исчизновение сущности после смерти
                            Vector3 size = _entity.SizeLiving.GetSize();
                            int count = _entity.SizeLiving.GetCountVolume() * 20;

                            worldServer.SpawnParticle(EntitiesFXReg.PartColorId, count,
                                _entity.GetPositionCenterVec(), size, 10, 0x882222);
                            worldServer.SpawnParticle(EntitiesFXReg.PartColorId, count,
                                _entity.GetPositionCenterVec(), size * 2, 10, 0x1000000);

                            //World.SpawnParticle(EnumParticle.Test, 100, Position, new vec3(Width, .25f, Width), 0);
                            DeathTime = -1;
                            _entity.SetDead();
                        }
                    }
                }

                //DeathUpdate();
            }
            else
            {
                if (_entity.InFire() && ++_fire > 5)
                {
                    _fire = 0;
                    // Вынести на клиент!!! Это сервер
                    _entity.GetWorldServer().SpawnParticle(EntitiesFXRegMvk.FlameSmokeId,
                        _entity.SizeLiving.GetCountVolume(),
                        _entity.GetPositionCenterVec(), 
                        _entity.SizeLiving.GetSize(), 1, 0);
                }
            }
        }

        

        /// <summary>
        /// Сущность получает урон, только на сервере.
        /// hitY = -1 удар по всему телу, 
        /// hitY = -2 = удар повсему телу без урона по одежде
        /// </summary>
        /// <returns>true - урон был нанесён</returns>
        public override bool OnAttack(byte source, float hitY, float damage,
            EntityLiving entityAttack = null)
        {
            if (_entity is EntityMob entityMob) entityMob.EntityAge = 0;
            if (_entity.GetHealth() <= 0) return false;

            return base.OnAttack(source, hitY, damage, entityAttack);
        }

        /// <summary>
        /// Атака уже после проверок имунитетов
        /// </summary>
        protected override void _OnAttack(byte source, float damage, EntityLiving entityAttack)
        {
            float health = _entity.GetHealth() - damage;
            _entity.SetHealth(health);

            //Console.WriteLine("GetHealth" + _entity.GetHealth());
            // Анимация урона
            _entity.GetWorldServer().SpawnParticle(EntitiesFXReg.PartColorId,
                _entity.SizeLiving.GetCountVolume() * 10, 
                _entity.GetPositionCenterVec(), _entity.SizeLiving.GetSize(), 10, 0x882222);
            //worldServer.Tracker.SendToAllTrackingEntityCurrent(this, new PacketS0BAnimation(Id,
            //        PacketS0BAnimation.EnumAnimation.Hurt, (byte)enumBody));
            
            if (health <= 0)
            {
                // Звук смерти
               // _worldServer.PlaySound
                //World.PlaySound(GetDeathSound(), Position, 1, (rand.NextFloat() - rand.NextFloat()) * .2f + 1f);
               // _entity.OnDeath(source, entityAttack == null ? -1 : entityAttack.IndexEntity);

                if (_entity is PlayerServer playerServer)
                {
                    playerServer.OnDeathPlayerServer(source, entityAttack);
                }
            }
            else
            {
                // Звук урона
                //if (source != EnumDamageSource.OnFire && source != EnumDamageSource.Drown
                //    && source != EnumDamageSource.Fall)
                //{
                //    World.PlaySound(SampleHurt(), Position, 1, (rand.NextFloat() - rand.NextFloat()) * .2f + 1f);
                //}

                if (entityAttack != null && _entity is EntityMob entityMob)
                {
                    entityMob.SetLastAttacker(entityAttack);
                }
            }
        }

        /// <summary>
        /// Получить урон от расположения по телу.
        /// 1. Коэффицент в голову или другую чась тиела
        /// 2. Защита от брони
        /// 3. Защита от магии
        /// </summary>
        /// <param name="hitY">Высота удара по сущности. Если -1 = удар по всему телу, если -2 = удар повсему телу без урона по одежде</param>
        protected override float _GetDamageFromBody(byte source, float hitY, float damage)
        {
            // Определяем куда попали
            EnumBodyDamage enumBody;

            if (hitY == -1) enumBody = EnumBodyDamage.All;
            else if (hitY == -2) enumBody = EnumBodyDamage.Null;
            else
            {
                float height = _entity.Size.GetHeight();

                if (hitY < .1f) enumBody = EnumBodyDamage.Feet; // Стопы
                else if (hitY >= height * .75f)
                {
                    enumBody = EnumBodyDamage.Head; // Голова
                    damage *= 1.25f; // в голову урон на 25% больше
                }
                else if (hitY < height * .375f)
                {
                    enumBody = EnumBodyDamage.Legs; // Ноги
                    damage *= .85f; // в ноги на 15% меньше
                }
                else enumBody = EnumBodyDamage.Body; // Тело
            }

            Console.WriteLine("DamageFromBody " + enumBody);

            return damage;
        }
    }
}

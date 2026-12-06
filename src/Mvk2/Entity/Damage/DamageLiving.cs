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
        private int _fireParticles;

        public DamageLiving(EntityLiving entity)
        {
            _entity = entity;
        }

        /// <summary>
        /// Респавн сущности, сбросить все уронные параметры, и запустить доп иммунитет
        /// </summary>
        public override void Respawn()
        {
            base.Respawn();
            _entity.SetInFire(false);
        }

        /// <summary>
        /// Обновление в игровом такте
        /// </summary>
        public override void Update()
        {
            _UpdateInvulnerable();

            if (_UpdateFire())
            {
                _entity.SetInFire(_IsFire());
                // Урон огня и звук
                OnAttack(DamageSource.OnFire, BodyDamage.All, .5f);

                //World.PlaySound(World.SampleSoundDamageFireHurt(), Position, 1, (rand.NextFloat() - rand.NextFloat()) * .2f + 1f);
            }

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
                if (_entity.InFire() && ++_fireParticles > 5)
                {
                    _fireParticles = 0;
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
        /// parts = 0 удар повсему телу без урона по одежде
        /// parts = N удар по всему телу
        /// </summary>
        /// <returns>true - урон был нанесён</returns>
        public override bool OnAttack(byte source, int parts, float damage,
            EntityLiving entityAttack = null)
        {
            if (_entity is EntityMob entityMob) entityMob.EntityAge = 0;
            if (_entity.GetHealth() <= 0) return false;

            return base.OnAttack(source, parts, damage, entityAttack);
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
        /// Части тела, которых касается отрезок высоты (от ног сущности, в блоках)
        /// BodyDamage
        /// hight = -1 удар по всему телу, 
        /// hight = -2 удар по всему телу без урона по одежде
        /// </summary>
        public override int GetBodyParts(float low, float hight)
        {
            if (hight == -1) return BodyDamage.All;
            if (hight == -2) return BodyDamage.Null;
            float h = _entity.Size.GetHeight();
            int parts = BodyDamage.Null;
            if (low < .1f) parts |= BodyDamage.Feet;
            if (low < h * .375f && hight >= .1f) parts |= BodyDamage.Legs;
            if (low < h * .75f && hight >= h * .375f) parts |= BodyDamage.Body;
            if (hight >= h * .75f) parts |= BodyDamage.Head;
            return parts;
        }

        /// <summary>
        /// Множитель урона по самой уязвимой из задетых частей
        /// </summary>
        protected override float _GetBodyMultiplier(int parts)
        {
            // По всему телу или без указания места — обычный урон
            if (parts == BodyDamage.All || parts == BodyDamage.Null) return 1f;
            if ((parts & BodyDamage.Head) != 0) return 1.25f;
            if ((parts & BodyDamage.Body) != 0) return 1f;
            if ((parts & BodyDamage.Legs) != 0) return .85f;
            return 1f;
        }

        /// <summary>
        /// Я тону эффекты, раз в секунду
        /// </summary>
        protected override void _ImDrowningFX()
        {
            float health = _entity.GetHealth();
            _entity.GetWorldServer().SpawnParticle(EntitiesFXReg.PartColorId, 20,
                _entity.GetPositionCenterVec() + new Vector3(0, _entity.Size.GetHeight() / 2f, 0), 
                _entity.SizeLiving.GetSize() * 2, 10, 0x222288);
            
            //World.PlaySound(World.SampleSoundDamageDrown(), Position, 1, (rand.NextFloat() - rand.NextFloat()) * .2f + 1f);
        }
    }
}

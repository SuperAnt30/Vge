using System;
using System.Runtime.CompilerServices;
using Vge.Entity;
using Vge.Entity.Physics;
using Vge.Entity.Sizes;
using Vge.Util;
using Vge.World;
using Vge.World.Block;
using Vge.World.Block.List;
using WinGL.Util;

namespace Mvk2.Entity
{
    /// <summary>
    /// Наличия блоков в которой находится сущность
    /// </summary>
    public class PresenceBlocksMvk : IPresenceBlocks
    {
        private readonly EntityBase _entity;

        /// <summary>
        /// Находится ли в огне или лаве
        /// </summary>
        public bool IsOnFire { get; private set; }

        /// <summary>
        /// Находится ли в воде
        /// </summary>
      //  public bool IsInWater { get; private set; }

        /// <summary>
        /// Можно ли всплыть
        /// </summary>
        public bool IsSurface { get; private set; }
        /// <summary>
        /// Можно ли прыгнуть в жидкости
        /// </summary>
        public bool IsJumpLiquid { get; private set; }
        /// <summary>
        /// Находится ли в любой из жидкостей
        /// </summary>
        public bool IsInLiquid { get; private set; }
        /// <summary>
        /// Нет воздуха, задыхаемся
        /// </summary>
        public bool IsNoAir { get; private set; }
        /// <summary>
        /// Можно ли совершить авто прыжок
        /// </summary>
        public bool IsInAutoJump { get; private set; }
        /// <summary>
        /// Ускорение всплытия в жидкости
        /// </summary>
        public float AccelerationAscentInLiquid { get; private set; } = .048f;
        /// <summary>
        /// Ускорение для погружения в жидкости
        /// </summary>
        public float AccelerationToDiveInLiquid { get; private set; } = -.032f;

        /// <summary>
        /// Коэффициент трения в жидкости
        /// </summary>
        public float FactorInertiaInLiquid { get; private set; } = .8f;
        /// <summary>
        /// Коэффициент гравитации в жидкости
        /// </summary>
        public float FactorGravityInLiquid { get; private set; } = .01f;

        /// <summary>
        /// Состояние взбираться на лестнице, лиане, канат
        /// </summary>
        public bool IsClimb { get; private set; }
        /// <summary>
        /// Коэффициент гравитации взбираться
        /// </summary>
        public float FactorGravityClimb { get; private set; } = .04f;
        /// <summary>
        /// Ускорение поднятия взбираться 2,35 м/с  (майнкрафт)
        /// </summary>
        public float AccelerationUpClimb { get; private set; } = .1285f;
        /// <summary>
        /// Ускорение спуска взбираться 3,0 (майнкрафт)
        /// </summary> 
        public float AccelerationDownClimb { get; private set; } = -.1145f;

        /// <summary>
        /// Скользкость
        /// f = slipperiness * 0.91
        /// t = теряется за тик	/ тиков до остановки
        /// 0.6 обычная     f=0.546 t=45% / 2.2
        /// 0.8 слизь       f=0.728 t=27% / 3.7
        /// 0.98 лёд        f=0.892 t=11% / 9.2
        /// 0.989 синий лёд f=0.900 t=10% / 10
        /// </summary>
        public float Slipperiness { get; private set; } = Cp.DefaultSlipperiness;
        /// <summary>
        /// Мягкость, по умоляанию 1.0 жёсткий
        /// 0.0 очень мягкий, урона от падения не будет
        /// </summary>
        public float Softness { get; private set; } = Cp.DefaultSoftness;

        /// <summary>
        /// Имеются ли замедления
        /// </summary>
        public bool IsSlow { get; private set; }
        /// <summary>
        /// Коэффициент замедления по X и Z
        /// </summary>
        public float FactorSlowXZ { get; private set; }
        /// <summary>
        /// Коэффициент замедления по Y
        /// </summary>
        public float FactorSlowY { get; private set; }

        /// <summary>
        /// Имеется импульс
        /// </summary>
        public bool IsImpulse { get; private set; }
        /// <summary>
        /// Импульс по координате X
        /// </summary>
        public float ImpulseX { get; private set; }
        /// <summary>
        /// Импульс по координате X
        /// </summary>
        public float ImpulseY { get; private set; }
        /// <summary>
        /// Импульс по координате X
        /// </summary>
        public float ImpulseZ { get; private set; }
        /// <summary>
        /// Счётчик для авто прыжка из воды
        /// </summary>
        private int _numberAutoJump;

        private WorldBase _world;

        public PresenceBlocksMvk(EntityBase entity) => _entity = entity;

        /// <summary>
        /// Обновление перерасчёта в такте
        /// </summary>
        public void Update(WorldBase world)
        {
            _EmptyBlocks();
            _world = world;

            if (_entity.Size is ISizeEntityBox sizeBox 
                && _entity is EntityLiving entityLiving)
            {
                // Коробка
                AxisAlignedBB aabb = sizeBox.GetBoundingBox().Expand(-.2f, -.1f, -.2f);
                int x = Mth.Floor(_entity.PosX);
                int z = Mth.Floor(_entity.PosZ);
                int jumpLiquidY = Mth.Floor(_entity.Size.GetHeight() * PhysicsGround.FactorJumpLiquid + _entity.PosY);
                int jumpLiquid2Y = Mth.Floor(_entity.Size.GetHeight() * PhysicsGround.FactorJumpLiquid * .5f + _entity.PosY);
                float eye = entityLiving.GetEyeHeight() + _entity.PosY;
                int eyeY = Mth.Floor(eye);
                world.Group.StaticBoundingBoxes(aabb);
                int count = world.Group.ListBlock.Count;
                BlockLocation location;

                bool eyeFound = false;
                bool jumpLiquidFound = false;

                for (int i = 0; i < count; i++)
                {
                    location = world.Group.ListBlock[i];
                    _CheckBlock(location.Pos, location.State);

                    if (!eyeFound && location.Pos.Y == eyeY && location.Pos.X == x && location.Pos.Z == z)
                    {
                        IsNoAir = location.State.GetBlock().IsLiquidEye(location.State, eye, location.Pos, world);
                        eyeFound = true;
                    }
                    if (!jumpLiquidFound && location.Pos.Y == jumpLiquidY && location.Pos.X == x && location.Pos.Z == z)
                    {
                        jumpLiquidFound = true;
                        IsSurface = location.State.GetBlock().IsLiquid(location.State);

                        if (IsSurface)
                        {
                            IsJumpLiquid = false;
                        }
                        else
                        {
                            for (int j = 0; j < count; j++)
                            {
                                BlockLocation location2 = world.Group.ListBlock[j];
                                if (location2.Pos.Y == jumpLiquid2Y && location2.Pos.X == x && location2.Pos.Z == z)
                                {
                                    IsJumpLiquid = !location2.State.GetBlock().Material.Liquid;
                                }
                            }
                        }
                    }
                }
            }
            else
            {
                // Точка, проверяем по позиции
                BlockPos blockPos = new BlockPos(_entity.PosX, _entity.PosY, _entity.PosZ);
                _CheckBlock(blockPos, world.GetBlockState(blockPos));
                IsNoAir = IsJumpLiquid = IsSurface = IsInLiquid;
            }
            

            BlockBase block = world.GetBlockState(new BlockPos(
                    _entity.PosX, _entity.PosY - .5f, _entity.PosZ)).GetBlock();
            Slipperiness = block.Slipperiness;
            Softness = block.Softness;
        }

        private void _EmptyBlocks()
        {
            //IsInWater = false;
            IsOnFire = false;
            IsJumpLiquid = false;
            IsSurface = false;
            IsInLiquid = false;
            IsNoAir = false;
            IsImpulse = false;
            IsSlow = false;
            IsClimb = false;
            if (_numberAutoJump > 0)
            {
                _numberAutoJump--;
                if (_numberAutoJump == 0)
                {
                    IsInAutoJump = false;
                }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void _CheckBlock(BlockPos blockPos, BlockState blockState)
        {
            BlockBase block = blockState.GetBlock();
            MaterialBase material = block.Material;
            if (block.IsLiquid(blockState))
            {
                if (blockState.Met != 0)
                {
                    Vector3 vec = BlockLiquid.GetVectorFlow(_world, blockPos);
                    ImpulseX = vec.X * block.LiquidImpulse;// .026f;
                    ImpulseY = vec.Y * block.LiquidImpulse;
                    ImpulseZ = vec.Z * block.LiquidImpulse;
                    IsImpulse = true;
                }
                IsInLiquid = true;
                IsInAutoJump = true;
                _numberAutoJump = 5;
            }
            else if (material.Climb)
            {
                IsClimb = true;
                IsInAutoJump = true;
                _numberAutoJump = 5;
            }
            else if (block.IsSlow)
            {
                FactorSlowXZ = block.FactorSlowXZ;
                FactorSlowY = block.FactorSlowY;
                IsSlow = true;
            }

            if (material.FireHazard)
            {
                IsOnFire = true;
            }
        }

        public override string ToString()
        {
            return (IsInLiquid ? " Liquid" : "") 
                + (IsSlow ? " Slow" : "")
                + (IsImpulse ? " Impulse" : "")
                + (IsClimb ? " Climb" : "")
                //+ (IsSurface ? " Surface" : "")
                //+ (IsJumpLiquid ? " JumpLiquid" : "")
                //  + (IsOnFire ? " OnFire" : "")
                + (IsInAutoJump ? " AutoJump" : "");
        }
    }
}

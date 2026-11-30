using System;
using System.Runtime.CompilerServices;
using Vge.Entity;
using Vge.Util;
using Vge.World;
using Vge.World.Block;
using Vge.World.Chunk;

namespace Mvk2.World.Block.List
{
    /// <summary>
    /// Блок листвы
    /// </summary>
    public class BlockLeaves : BlockBase
    {
        /***
         * Met 0011 0000 1111
         * Для Leaves листва 4 bit форма 1 bit молодой?
         * 0 - вверх
         * 1 - низ
         * 2-5 бок
         * 6 - вверх 2
         * 7 - низ 2
         * 8-11 бок 2
         * 
         * +256 - Можно вешать плод
         * +512 - надо удалять
         */

        /// <summary>
        /// ID блок бревна текущего дерева
        /// </summary>
        protected int _idLog;
        /// <summary>
        /// ID блок ветки текущего дерева
        /// </summary>
        protected int _idBranch;
        /// <summary>
        /// ID блок плода текущего дерева
        /// </summary>
        protected int _idFetus;

        public BlockLeaves(MaterialBase material) : base(material) { }

        /// <summary>
        /// Массив сторон прямоугольных форм для рендера
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override QuadSide[] GetQuads(int met, int xb, int zb) => _quads[met & 0xF];

        /// <summary>
        /// Смена соседнего блока
        /// </summary>
        public override void NeighborBlockChange(WorldServer world, ChunkServer chunk,
            BlockPos blockPos, BlockState blockState)
        {
            base.NeighborBlockChange(world, chunk, blockPos, blockState);
            if (!CanBlockStay(world, chunk, blockPos, blockState.Met))
            {
                //DropBlockAsItem(worldIn, blockPos, state);
                world.SetBlockToAir(blockPos, BlockFlag.cParticle); // 1 2 4 8 32 без звука но с частичками
            }
        }

        /// <summary> 
        /// Проверка установи блока, можно ли его установить тут
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override bool CanBlockStay(WorldBase world, ChunkBase chunk, BlockPos blockPos, int met = 0)
        {
            if (met > 255) met = met & 0xF;
            if (met > 5) met -= 6;
            int id = world.GetBlockState(blockPos.OffsetReversal(met)).Id;
            return id == _idLog || id == _idBranch;
        }

        /// <summary>
        /// Случайный эффект блока, для сервера
        /// </summary>
        public override void RandomTick(WorldServer world, ChunkServer chunk,
            BlockPos blockPos, BlockState blockState, Rand random)
        {
            int met = blockState.Met;
            if ((met & 1 << 9) != 0) // 512
            {
                if (random.Next(3) == 0)
                {
                    // Удаляем
                    world.SetBlockToAir(blockPos);
                }
            }
            else if ((met & 1 << 8) != 0) // 256
            {
                if (random.Next(10) == 0)
                {
                    // Вешаем плод
                    HangTheFetus(chunk, blockPos);
                    chunk.SetBlockStateMet(blockPos, met - 256);
                }
            }
        }

        /// <summary>
        /// Установить плод если мет данные об этом разрешают
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool HangTheFetus(ChunkServer chunk, BlockPos blockPos)
        {
            if (chunk.GetBlockStateNotCheck(blockPos.OffsetDown()).Id == 0)
            {
                BlockState blockState = new BlockState(_idFetus);
                chunk.SetBlockState(blockPos.OffsetDown(), ref blockState, true); // 44
                return true;
            }
            return false;
        }

        /// <summary>
        /// Действие блока после его удаления, только на сервере
        /// </summary>
        /// <param name="entity">Сущность которая сломала этот блок</param>
        public override void OnBreakBlock(WorldServer world, ChunkServer chunk,
            BlockPos blockPos, BlockState stateOld, EntityLiving entity)
        {
            if ((stateOld.Met & 1 << 9) == 0) // 512
            {
                // Просто удалена листва, надо пометить ствол для регенерации листвы
                int met = stateOld.Met & 15;
                if (met > 5) met -= 6;
                if (met < 6)
                {
                    BlockPos blockPosSide = blockPos.OffsetReversal(met);
                    BlockState blockState = world.GetBlockState(blockPosSide);
                    met = blockState.GetMetBlock();
                    if (met < 512 &&
                        (blockState.Id == _idBranch || blockState.Id == _idLog))
                    {
                        // Верно, помечаем
                        world.SetBlockStateMet(blockPosSide, met + 512, false);
                    }
                }
            }
        }
    }
}

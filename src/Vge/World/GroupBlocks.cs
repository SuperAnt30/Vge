using System.Runtime.CompilerServices;
using Vge.Util;
using Vge.World.Block;
using Vge.World.Chunk;
using WinGL.Util;

namespace Vge.World
{
    /// <summary>
    /// Объект собирает в массив группу блоков, для логики сервера
    /// </summary>
    public class GroupBlocks
    {
        /// <summary>
        /// Результат запроса, списка для поиска блоков
        /// </summary>
        public readonly ListFast<BlockLocation> ListBlock = new ListFast<BlockLocation>();

        /// <summary>
        /// Сылка на объект мира
        /// </summary>
        public readonly WorldBase World;

        /// <summary>
        /// Количество блоков в чанке. NumberChunkSections * 16 - 1 (old COUNT_HEIGHT_BLOCK)
        /// </summary>
        private int _numberBlocks;

        public GroupBlocks(WorldBase world) => World = world;

        public void Init() => _numberBlocks = World.ChunkPr.Settings.NumberBlocks;

        /// <summary>
        /// Возвращает список статических (блоков) ограничивающих рамок, которые сталкиваются с aabb
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void StaticBoundingBoxes(AxisAlignedBB axis)
        {
            Vector3i min = axis.MinInt();
            Vector3i max = axis.MaxInt();
            StaticBoundingBoxes(min.X, min.Y, min.Z, max.X, max.Y, max.Z);
        }

        /// <summary>
        /// Возвращает список статических (блоков) ограничивающих рамок, которые сталкиваются с aabb
        /// </summary>
        public void StaticBoundingBoxes(int minX, int minY, int minZ, int maxX, int maxY, int maxZ)
        {
            ListBlock.Clear();

            int minCx = minX >> 4;
            int minCz = minZ >> 4;
            int maxCx = maxX >> 4;
            int maxCz = maxZ >> 4;
            if (minY < 0) minY = 0; else if (minY > _numberBlocks) minY = _numberBlocks;
            if (maxY < 0) maxY = 0; else if (maxY > _numberBlocks) maxY = _numberBlocks;

            int xb, zb, x, y, z, xcb, zcb;
            if (minCx == maxCx && minCz == maxCz)
            {
                xcb = minCx << 4;
                zcb = minCz << 4;
                ChunkBase chunk = World.GetChunk(minCx, minCz);
                if (chunk != null)
                {
                    for (x = minX; x <= maxX; x++)
                    {
                        xb = x & 15;
                        for (z = minZ; z <= maxZ; z++)
                        {
                            zb = z & 15;
                            for (y = minY; y <= maxY; y++)
                            {
                                ListBlock.Add(new BlockLocation(
                                    chunk.GetBlockStateNotCheckLight(xb, y, zb),
                                    new BlockPos(xcb | xb, y, zcb | zb)));
                            }
                        }
                    }
                }
            }
            else
            {
                int xc, zc, x0, x1, z0, z1;
                for (xc = minCx; xc <= maxCx; xc++)
                {
                    x0 = Mth.Max(minX, xc << 4);
                    x1 = Mth.Min(maxX, (xc << 4) | 15);

                    for (zc = minCz; zc <= maxCz; zc++)
                    {
                        ChunkBase chunk = World.GetChunk(xc, zc);
                        if (chunk != null)
                        {
                            z0 = Mth.Max(minZ, zc << 4);
                            z1 = Mth.Min(maxZ, (zc << 4) | 15);

                            xcb = xc << 4;
                            zcb = zc << 4;
                            for (x = x0; x <= x1; x++)
                            {
                                xb = x & 15;
                                for (z = z0; z <= z1; z++)
                                {
                                    zb = z & 15;
                                    for (y = minY; y <= maxY; y++)
                                    {
                                        ListBlock.Add(new BlockLocation(
                                            chunk.GetBlockStateNotCheckLight(xb, y, zb),
                                            new BlockPos(xcb | xb, y, zcb | zb)));
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
    }
}

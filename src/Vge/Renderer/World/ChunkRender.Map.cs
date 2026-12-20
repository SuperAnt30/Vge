using Vge.World.Block;

namespace Vge.Renderer.World
{
    /// <summary>
    /// Тайл мини-карты чанка: 16×16 цветов, по одному на столбец блоков.
    /// Строится в потоке рендера, только когда чанк изменился
    /// </summary>
    public partial class ChunkRender
    {
        /// <summary>
        /// Цвета тайла для загрузки в текстуру: [z * 16 + x], формат 0xAABBGGRR (RGBA в памяти)
        /// </summary>
        public readonly uint[] MapColors = new uint[256];
        /// <summary>
        /// Есть ли построенный тайл
        /// </summary>
        public bool HasMap { get; private set; }
        /// <summary>
        /// Тайл нужно перестроить
        /// </summary>
        public bool IsMapModified { get; private set; } = true;

        /// <summary>
        /// Высота верхнего видимого блока столбца, -1 — пусто. Нужна соседу для затенения
        /// </summary>
        private readonly short[] _mapHeights = new short[256];

        /// <summary>
        /// Временные массивы построения. Строится только в основном потоке, поэтому общие
        /// </summary>
        private static readonly int[] _mapBase = new int[256];
        private static readonly byte[] _mapDepth = new byte[256];

        /// <summary>
        /// Пометить тайл на перестройку (вызывать при смене меша чанка)
        /// </summary>
        public void MapModified() => IsMapModified = true;

        /// <summary>
        /// Построить тайл карты, можно в потоке где рендер
        /// </summary>
        /// <param name="chunkNorth">Чанк с меньшим Z (z - 1), для затенения первого ряда. Может быть null</param>
        private void _BuildMap(ChunkRender chunkNorth)
        {
            if (chunkNorth == null)
            {
                IsMapModified = false;
                return;
            }

            // Проход 1: верхний видимый блок каждого столбца
            for (int i = 0; i < 256; i++)
            {
                _mapHeights[i] = (short)_FindMapTop(i & 15, i >> 4, out _mapBase[i], out _mapDepth[i]);
            }

            // Проход 2: цвет с затенением по перепаду высоты к соседу с меньшим Z (как в Minecraft)
            for (int i = 0; i < 256; i++)
            {
                int y = _mapHeights[i];
                if (y < 0)
                {
                    MapColors[i] = 0xFF000000; // пустой столбец — чёрный
                    continue;
                }

                float shade;
                if (_mapDepth[i] > 0)
                {
                    // Жидкость: чем глубже, тем темнее
                    shade = 1f - (_mapDepth[i] > 8 ? 8 : _mapDepth[i]) * .06f;
                }
                else
                {
                    int z = i >> 4;
                    int yNorth;

                    if (z > 0) yNorth = _mapHeights[i - 16];
                    else if (chunkNorth != null)
                    {
                        if (chunkNorth.HasMap) yNorth = chunkNorth._mapHeights[240 | (i & 15)];
                        else
                        {
                            // Нижний чанк ещё не готов, по этому отдельно перепровиряю высоту. Дороже но красивее
                            yNorth = (short)chunkNorth._FindMapTop(240 | (i & 15), i >> 4, out _, out _);
                        }
                    }
                    else yNorth = y;

                    // Ранее было так. Есть переодически дефект горизонтальных переходов между чанками
                    // int yNorth = z > 0 ? yNorth = _mapHeights[i - 16]
                    //  : (chunkNorth != null && chunkNorth.HasMap ? chunkNorth._mapHeights[240 | (i & 15)] : y);
                    shade = y > yNorth ? 1f : (y < yNorth ? .71f : .86f);
                }

                uint c = (uint)_mapBase[i];
                uint r = (uint)(((c >> 16) & 0xFF) * shade);
                uint g = (uint)(((c >> 8) & 0xFF) * shade);
                uint b = (uint)((c & 0xFF) * shade);
                MapColors[i] = 0xFF000000 | (b << 16) | (g << 8) | r;
            }

            HasMap = true;
            IsMapModified = false;
        }

        /// <summary>
        /// Найти верхний видимый на карте блок столбца.
        /// Видимый — у которого MapColor != 0 (воздух, стекло, мелкие растения — 0, их пропускаем)
        /// </summary>
        /// <param name="color">Цвет 0xRRGGBB</param>
        /// <param name="depth">Глубина жидкости в блоках, 0 — не жидкость</param>
        /// <returns>Высота блока, -1 — столбец пуст</returns>
        private int _FindMapTop(int x, int z, out int color, out byte depth)
        {
            int zx = z << 4 | x;
            int yh = Light.HeightMap[zx];
            BlockState state;
            BlockBase block;
            for (int y = yh; y >= 0; y--)
            {
                state = GetBlockStateNotCheckLight(zx, y);
                block = state.GetBlock();
                int c = block.MapColor;
                if (c == 0 && LiquidMet.IsAddLiquid(state.Met))
                {
                    // Невидимый блок с доп. жидкостью (ветка в воде) — показываем жидкость
                    block = LiquidMet.GetAddLiquid(state.Met);
                    c = block.MapColor;
                }
                if (c != 0)
                {
                    color = c;
                    depth = 0;
                    if (block.Material.Liquid)
                    {
                        // Глубина: сколько жидкости вниз, до 12 блоков
                        depth = 1;
                        for (int yd = y - 1; yd >= 0 && depth < 12; yd--)
                        {
                            BlockState below = GetBlockStateNotCheckLight(zx, yd);
                            if (!below.GetBlock().Material.Liquid && !LiquidMet.IsAddLiquid(below.Met)) break;
                            depth++;
                        }
                    }
                    return y;
                }
            }

            color = 0;
            depth = 0;
            return -1;
        }
    }
}

using System.Runtime.CompilerServices;
using Vge.Network;
namespace Vge.World.Block
{
    /// <summary>
    /// Бинарные данные блока
    /// </summary>
    public struct BlockState
    {
        /// <summary>
        /// G — графика блока, биты 0..5
        /// </summary>
        public const int MaskMetG = 0x3F;
        /// <summary>
        /// Logic (M) — данные блока без влияния на внешний вид, биты 6..11
        /// </summary>
        private const int _MaskMetM = MaskMetG << 6;
        /// <summary>
        /// G + M — все met данные самого блока, биты 0..11
        /// </summary>
        private const int _MaskMetBlock = 0xFFF;
        /// <summary>
        /// L + m — вся доп. жидкость (индекс и met), биты 12..18
        /// </summary>
        private const int _MaskMetLiquid = 0x7F << 12;

        /// <summary>
        /// Пустой блок: id воздуха, но met 1. Метка «ничего не менять»
        /// </summary>
        private static readonly BlockState _EmptyState = new BlockState 
            { Id = 0, Met = 1, LightBlock = 0, LightSky = 15 };

        /// <summary>
        /// ID блока, используется только 12 bit = 0 - 4095
        /// </summary>
        public int Id;
        /// <summary>
        /// Дополнительные параметры блока 19 bit
        /// LLL mmmm MMMM MMGG GGGG
        /// L - id блока жидкости через доп массив индексов
        /// m - met данные жидкости
        /// M - met данные блока которые не зависят за внешний вид
        /// G - met данные блока которые отвечают за графику
        /// </summary>
        public int Met;
        /// <summary>
        /// Освещение блочное, 4 bit используется
        /// </summary>
        public byte LightBlock;
        /// <summary>
        /// Освещение небесное, 4 bit используется
        /// </summary>
        public byte LightSky;

        public BlockState(int idMet)
        {
            Id = idMet & 0xFFF;
            Met = idMet >> 12;
            LightBlock = 0;
            LightSky = 0;
        }

        public BlockState(int id, int met)
        {
            Id = id;
            Met = met;
            LightBlock = 0;
            LightSky = 0;
        }

        public BlockState(int idMet, byte light, bool isAll)
        {
            Id = idMet & 0xFFF;
            Met = idMet >> 12;
            LightBlock = (byte)(light >> 4);
            LightSky = (byte)(light & 15);
        }

        #region Детализация данных

        /// <summary>
        /// Получить индекс блока вместе с метданными
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetIndex() => Id | (Met << 12);

        /// <summary>
        /// Получить met данные блока, не влияющие на внешний вид (0..63)
        /// 6..11 bit, вернёт сразу со смещением
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetMetLogic() => (Met & _MaskMetM) >> 6;
        /// <summary>
        /// Задать met данные блока, не влияющие на внешний вид (0..63)
        /// 6..11 bit
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetMetLogic(int value)
            => Met = (Met & ~_MaskMetM) | ((value << 6) & _MaskMetM);

        /// <summary>
        /// Получить G + M — все met данные самого блока без жидкости (0..4095)
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetMetBlock() => Met & _MaskMetBlock;

        /// <summary>
        /// Задать G + M — все met данные самого блока без жидкости (0..4095)
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetMetBlock(int value)
            => Met = (Met & ~_MaskMetBlock) | (value & _MaskMetBlock);

        /// <summary>
        /// Получить данные доп жидкости без смещения
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetLiquidMet() => Met & _MaskMetLiquid;

        /// <summary>
        /// Задать данные доп жидкости без смещения
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetLiquidMet(int value)
            => Met = (Met & ~_MaskMetLiquid) | (value & _MaskMetLiquid);

        #endregion

        /// <summary>
        /// Блок воздуха
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsAir() => Id == 0;
        /// <summary>
        /// Пустой ли объект
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsEmpty() => Id == 0 && Met == 1;

        /// <summary>
        /// Получить кэш блока
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public BlockBase GetBlock() => Ce.Blocks.BlockObjects[Id];

        /// <summary>
        /// Пометить пустой блок
        /// </summary>
        public BlockState Empty()
        {
            // id воздуха, но мет данные 1
            this = _EmptyState;
            return this;
        }

        /// <summary>
        /// Веррнуть новый BlockState с новыйм мет данные
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public BlockState NewMet(int met) => new BlockState()
        {
            Id = Id, Met = met, LightBlock = LightBlock, LightSky = LightSky
        };

        /// <summary>
        /// Записать блок в буффер пакета
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteStream(WritePacket stream)
        {
            stream.Int(Id | Met << 12);
            stream.Byte((byte)(LightBlock << 4 | LightSky & 0xF));
        }

        /// <summary>
        /// Прочесть блок из буффер пакета и занести в чанк
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void ReadStream(ReadPacket stream)
        {
            int value = stream.Int();
            Id = value & 0xFFF;
            Met = value >> 12;
            value = stream.Byte();
            LightBlock = (byte)(value >> 4);
            LightSky = (byte)(value & 0xF);
        }

        #region Сравнение

        /// <summary>
        /// Совпадают ли блок и met данные, освещение не учитывается
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool EqualsIdMet(BlockState other) => Id == other.Id && Met == other.Met;

        /// <summary>
        /// Полное сравнение без упаковки (вызывается для BlockState напрямую)
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(BlockState other)
            => Id == other.Id && Met == other.Met
            && LightBlock == other.LightBlock && LightSky == other.LightSky;

        public override bool Equals(object obj) => obj is BlockState other && Equals(other);

        public static bool operator ==(BlockState a, BlockState b) => a.Equals(b);
        public static bool operator !=(BlockState a, BlockState b) => !a.Equals(b);

        public override int GetHashCode() 
            => (Id | (Met << 12)) ^ (LightBlock << 4 | LightSky) * 397;

        #endregion

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string ToInfo() => GetBlock().ToInfo(this);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string ToMet() => "G" + (Met & MaskMetG) + " L" + GetMetLogic();

        public override string ToString() => "#" + Id + " M:" + Met;
    }
}

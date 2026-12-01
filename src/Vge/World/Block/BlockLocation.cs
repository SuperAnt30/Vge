namespace Vge.World.Block
{
    /// <summary>
    /// Структура расположения статических данных блока
    /// </summary>
    public readonly struct BlockLocation
    {
        public readonly BlockState State;
        public readonly BlockPos Pos;

        public BlockLocation(BlockState state, BlockPos pos)
        {
            State = state;
            Pos = pos;
        }

        public override string ToString()
            => Pos.ToString() + " " + State.ToString(); 
    }
}

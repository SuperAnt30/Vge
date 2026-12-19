using Vge.Navigator;

namespace Vge.Network.Packets.Server
{
    /// <summary>
    /// Менеджер навигации
    /// </summary>
    public struct PacketS2CNavigatorManager : IPacket
    {
        public byte Id => 0x2C;

        public EnumAction Action { get; private set; }
        /// <summary>
        /// All - Количество, Clear - индекс который очистить
        /// </summary>
        public byte Count { get; private set; }
        /// <summary>
        /// All - Массив точек, One - одна точка для замены
        /// </summary>
        public NavigatorPoint[] Points { get; private set; }

        /// <summary>
        /// Заменить точку
        /// </summary>
        public PacketS2CNavigatorManager(NavigatorPoint point)
        {
            Action = EnumAction.One;
            Count = 0;
            Points = new NavigatorPoint[] { point };
        }

        /// <summary>
        /// Удалить точку
        /// </summary>
        public PacketS2CNavigatorManager(byte remove)
        {
            Action = EnumAction.Remove;
            Count = remove;
            Points = new NavigatorPoint[0];
        }

        /// <summary>
        /// Заменить все точки
        /// </summary>
        public PacketS2CNavigatorManager(NavigatorPoint[] points, int all)
        {
            Action = EnumAction.All;
            Count = 0;
            for (int i = 0; i < all; i++)
            {
                if (!points[i].IsEmpty) Count++;
            }
            Points = new NavigatorPoint[Count];
            int j = 0;
            for (int i = 0; i < all; i++)
            {
                if (!points[i].IsEmpty)
                {
                    Points[j] = points[i];
                    j++;
                }
            }
        }

        public void ReadPacket(ReadPacket stream)
        {
            Action = (EnumAction)stream.Byte();
            if (Action == EnumAction.One)
            {
                Points = new NavigatorPoint[1];
                Points[0] = new NavigatorPoint(stream.Byte());
                Points[0].SetPoint(stream.Int(), stream.Int(), stream.String());
            }
            else
            {
                Count = stream.Byte();
                if (Action == EnumAction.All)
                {
                    Points = new NavigatorPoint[Count];
                    for (int i = 0; i < Count; i++)
                    {
                        Points[i] = new NavigatorPoint(stream.Byte());
                        Points[i].SetPoint(stream.Int(), stream.Int(), stream.String());
                    }
                }
            }
        }

        public void WritePacket(WritePacket stream)
        {
            stream.Byte((byte)Action);
            if (Action == EnumAction.One)
            {
                stream.Byte(Points[0].TypeIndex);
                stream.Int(Points[0].X);
                stream.Int(Points[0].Z);
                stream.String(Points[0].Name);
            }
            else
            {
                stream.Byte(Count);
                if (Action == EnumAction.All)
                {
                    for (int i = 0; i < Count; i++)
                    {
                        stream.Byte(Points[i].TypeIndex);
                        stream.Int(Points[i].X);
                        stream.Int(Points[i].Z);
                        stream.String(Points[i].Name);
                    }
                }
            }
        }

        /// <summary>
        /// Варианты действия
        /// </summary>
        public enum EnumAction
        {
            /// <summary>
            /// Все точки заменить
            /// </summary>
            All,
            /// <summary>
            /// Одну точку добавить
            /// </summary>
            One,
            /// <summary>
            /// Одну точку убрать
            /// </summary>
            Remove
        }
    }
}

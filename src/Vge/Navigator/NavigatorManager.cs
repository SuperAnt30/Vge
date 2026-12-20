using Vge.Entity.Inventory;
using Vge.Entity.Player;
using Vge.Item;
using Vge.NBT;
using Vge.Network.Packets.Server;
using Vge.World;

namespace Vge.Navigator
{
    /// <summary>
    /// Объект мендержер навигации, хронит и контролирует точки навигации.
    /// Для каждого игрока свой
    /// </summary>
    public class NavigatorManager
    {
        /// <summary>
        /// Мощность в минутах
        /// </summary>
        public const int MaxPower = 60;

        /// <summary>
        /// Имеется ли навигатор в руке
        /// </summary>
        public bool IsNavigatorInHand { get; private set; }

        /// <summary>
        /// Мощность заряда из предмета
        /// </summary>
        public bool NoPower { get; private set; }

        /// <summary>
        /// Нет сигнала
        /// </summary>
        public bool NoConnect { get; private set; }

        /// <summary>
        /// Максимальное количество точек
        /// </summary>
        public readonly int PointMax;

        /// <summary>
        /// Массив всех точек
        /// </summary>
        public readonly NavigatorPoint[] Points;

        /// <summary>
        /// Объект инвенторя игрока
        /// </summary>
        private readonly InventoryPlayer _invPlayer;

        /// <summary>
        /// Интекс предмета навигатора
        /// </summary>
        private readonly int _indexItemNavigator;

        public NavigatorManager(InventoryPlayer inventoryPlayer, int indexItemNavigator, int pointMax)
        {
            PointMax = pointMax;
            Points = new NavigatorPoint[PointMax];
            _indexItemNavigator = indexItemNavigator;
            _invPlayer = inventoryPlayer;
            for (int i = 0; i < PointMax; i++)
            {
                Points[i] = new NavigatorPoint(i);
            }
        }

        /// <summary>
        /// Перепроверить наличие навигатора в руках
        /// </summary>
        public void CheckNavigator()
        {
            int power = 0;
            ItemStack itemStack = _invPlayer.GetCurrentItem();
            if (itemStack != null && itemStack.Item.IndexItem == _indexItemNavigator)
            {
                power = itemStack.Met;
                IsNavigatorInHand = true;
            }

            if (power == 0)
            {
                itemStack = _invPlayer.GetCurrentLeftItem();
                if (itemStack != null && itemStack.Item.IndexItem == _indexItemNavigator)
                {
                    if (power < itemStack.Met) power = itemStack.Met;
                    IsNavigatorInHand = true;
                }
                else
                {
                    IsNavigatorInHand = false;
                }
            }
            NoPower = power == MaxPower;
        }

        /// <summary>
        /// Каждый такт на клиенте определяем связь
        /// </summary>
        /// <param name="lightSky">.03125f - .96875f</param>
        public void UpdateClient(float lightSky)
        {
            NoConnect = lightSky < .0325f;
        }

        /// <summary>
        /// Каждый такт на сервере
        /// </summary>
        public void UpdateServer(WorldServer worldServer, PlayerServer player)
        {
            //if (IsNavigatorInHand && worldServer.TickCounter % 20 == 0)
            if (IsNavigatorInHand && worldServer.TickCounter % 1200 == 0)
            {
                _UpdateServer();
            }

            //if (IsNavigatorInHand && worldServer.TickCounter % 20 == 0)
            //{
            //    if (worldServer.Rnd.Next(2) == 0)
            //    {
            //        player.SendPacket(new PacketS2CNavigatorManager((byte)worldServer.Rnd.Next(4)));
            //    }
            //    else
            //    {
            //        player.SendPacket(new PacketS2CNavigatorManager(
            //            Points[(byte)worldServer.Rnd.Next(4)]));
            //    }
            //}
        }

        /// <summary>
        /// Обновление на сервере раз в минуту для разряжение батареи
        /// </summary>
        private void _UpdateServer()
        {
            ItemStack itemStack = _invPlayer.GetCurrentItem();
            if (itemStack != null && itemStack.Item.IndexItem == _indexItemNavigator
                && itemStack.Met < MaxPower)
            {
                itemStack.SetMet((byte)(itemStack.Met + 1));
                // SetCurrentLeftItem не отправит клиенту изменение, нужен SetInventorySlotContents
                _invPlayer.SetInventorySlotContents(_invPlayer.GetCurrentIndex(), itemStack);
            }
            else // Разряжается один, тот что в праваой руке
            {
                itemStack = _invPlayer.GetCurrentLeftItem();
                if (itemStack != null && itemStack.Item.IndexItem == _indexItemNavigator
                    && itemStack.Met < MaxPower)
                {
                    itemStack.SetMet((byte)(itemStack.Met + 1));
                    // SetCurrentItem не отправит клиенту изменение, нужен SetInventorySlotContents
                    _invPlayer.SetInventorySlotContents(_invPlayer.GetCurrentIndexLeft(), itemStack);
                }
            }
        }
        
        /// <summary>
        /// Получили пакет с сервера
        /// </summary>
        public void ReceivedPacket(PacketS2CNavigatorManager packet)
        {
            if (packet.Action == PacketS2CNavigatorManager.EnumAction.Remove)
            {
                // Удалить точку
                Points[packet.Count].Remove();
            }
            else if (packet.Action == PacketS2CNavigatorManager.EnumAction.One)
            {
                // Заменить точку
                NavigatorPoint point = packet.Points[0];
                Points[point.TypeIndex].SetPoint(point);
            }
            else
            {
                // Заменить все точки перед этим очистить все
                for (int i = 0; i < PointMax; i++)
                {
                    Points[i].Remove();
                }
                // Добавить которые имеются
                foreach (NavigatorPoint point in packet.Points)
                {
                    Points[point.TypeIndex].SetPoint(point);
                }
            }
        }

        

        #region NBT

        public void WriteToNBT(TagCompound nbt)
        {
            TagList tagList = new TagList();
            foreach (NavigatorPoint point in Points)
            {
                if (!point.IsEmpty)
                {
                    TagCompound tagPoint = new TagCompound();
                    tagPoint.SetByte("Index", point.TypeIndex);
                    tagPoint.SetInt("X", point.X);
                    tagPoint.SetInt("Z", point.Z);
                    if (point.Name != "")
                    {
                        tagPoint.SetString("Name", point.Name);
                    }
                    tagList.AppendTag(tagPoint);
                }
            }
            nbt.SetTag("Navigators", tagList);
        }

        public void ReadFromNBT(TagCompound nbt)
        {
            foreach (NavigatorPoint point in Points)
            {
                point.Remove();
            }

            TagList tagList = nbt.GetTagList("Navigators", 10);
            int count = tagList.TagCount();
            if (tagList.GetTagType() == 10)
            {
                for (int i = 0; i < count; i++)
                {
                    TagCompound tagPoint = tagList.Get(i) as TagCompound;
                    byte index = tagPoint.GetByte("Index");
                    Points[index].SetPoint(
                        tagPoint.GetInt("X"), tagPoint.GetInt("Z"),
                        tagPoint.HasKey("Name") ? tagPoint.GetString("Name") : "");
                }
            }

            CheckNavigator();
        }

        #endregion
    }
}

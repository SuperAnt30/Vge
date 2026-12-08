using Mvk2.Entity.List;
using Mvk2.Item;
using System.Runtime.CompilerServices;
using Vge.Entity.Inventory;
using Vge.Item;

namespace Mvk2.Entity.Inventory
{
    /// <summary>
    /// Инвентарь игрока
    /// </summary>
    public class InventoryPlayerMvk : InventoryPlayer
    {
        /// <summary>
        /// Количество ячеек карманов, не меньше 2 (_requiredPocket)
        /// </summary>
        public const byte PocketCount = 12;
        /// <summary>
        /// Количество ячеек одежды, первый слот это предмет левой руки 
        /// </summary>
        public const byte ClothCount = 8;
        /// <summary>
        /// Количество ячеек рюкзака
        /// </summary>
        public const byte BackpackCount = 35;

        public InventoryPlayerMvk(PlayerServerMvk playerServer)
            // Первый слот одеждый это ячейка левой руки
            : base(playerServer, PocketCount, ClothCount, BackpackCount)
        {
            // Левая рука находится всегда в первом слоте массива одежды
            // Это присвоение 0 надо для того чтоб любой предмет можно было брать в эту руку
            //_slotClothKeys[0] = 0; // (int)EnumCloth.HandLeft - 1
        }

        /// <summary>
        /// Возвращает стак слота, из инвентаря или хранилища выбранного блока
        /// </summary>
        protected override ItemStack _GetStackInSlotAndStorage(int slotIn)
        {
            if (slotIn > 99)
            {
                // слот склада
                if (_blockStorage != null)
                {
                    if (_isCreative && _blockStorage is ItemsCreative creative)
                    {
                        return creative.GetStackInSlot(_creativeTab, _creativePage, slotIn - 100);
                    }
                    return _blockStorage.GetStackInSlot(slotIn - 100);
                }
                return null;
            }
            // слот у игрока
            return GetStackInSlot(slotIn);
        }

        /// <summary>
        /// Получить текущий стак левой руки
        /// </summary>
        public override ItemStack GetCurrentLeftItem() 
            => GetStackInSlot(PocketCount);

        /// <summary>
        /// Задать в текущий стак левой руки
        /// </summary>
        public override void SetCurrentLeftItem(ItemStack stack)
        {
            if (PocketCount < _allCount) _items[PocketCount] = stack;
        }

        /// <summary>
        /// Получить стак одежды по слоту одежды
        /// </summary>
        /// <param name="slotClothId">[EnumCloth] 1 - правая рука, 2 - Шапка, 8 - Обувь</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public ItemStack GetCloth(int slotClothId)
            => GetStackInSlot(PocketCount + slotClothId - 1);

        /// <summary>
        /// Наносим урон предмету (инструменту) без попытки проверки магии и прочего
        /// </summary>
        /// <param name="slotClothId">[EnumCloth] 1 - правая рука, 2 - Шапка, 8 - Обувь</param>
        /// <param name="damage">Сила урона</param>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void DamageItemCloth(int slotClothId, int damage = 1)
        {
            int slotId = PocketCount + slotClothId - 1;
            GetStackInSlot(slotId)?.DamageItemCloth(_playerServer, damage, slotId);
        }

        /// <summary>
        /// Надламываем предмет одежды, к примеру рюкзак если прилетел предмет stack в слот рюкзака
        /// </summary>
        protected override void _DamageCaregory(int category, int amount)
        {
            if (!_playerServer.CreativeMode)
            {
                if (category == 1)
                {
                    // Рюкзак
                    DamageItemCloth((int)EnumCloth.Backpack);
                }
                else if (category == 2)
                {
                    // Пояс
                    DamageItemCloth((int)EnumCloth.Belt);
                }
            }
        }
    }
}

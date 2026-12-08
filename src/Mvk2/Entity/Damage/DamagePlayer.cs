using Mvk2.Entity.Inventory;
using Mvk2.Entity.List;
using Mvk2.Item;

namespace Mvk2.Entity.Damage
{
    /// <summary>
    /// Класс урона для игроков
    /// </summary>
    public class DamagePlayer : DamageLiving
    {
        private readonly PlayerServerMvk _playerServer;

        public DamagePlayer(PlayerServerMvk playerServer) : base(playerServer)
        {
            _playerServer = playerServer;
        }

        /// <summary>
        /// Имеется ли у сущности иммунитет на всё
        /// </summary>
        public override bool IsImmuneToAll() => _playerServer.CreativeMode;

        /// <summary>
        /// Броня на задетых частях: уменьшить урон и износить одежду
        /// </summary>
        protected override float _ApplyArmor(byte source, int parts, float damage)
        {
            if (parts == BodyDamage.Null)
            {
                // Игнарируем
                return damage;
            }

            if (!_playerServer.CreativeMode)
            {
                if (parts == BodyDamage.All)
                {
                    // Пробегаемся по всем предметам и их лавмаем на единицу
                    int count = InventoryPlayerMvk.ClothCount + 1;

                    // 0 - это предмет в левой руке, его не ламаем, это не одежда
                    for (int i = 2; i < count; i++)
                    {
                        _playerServer.InvPlayer.DamageItemCloth(i);
                    }
                }
                else
                {
                    // Проходим только в те какие попали
                    if ((parts & BodyDamage.Feet) != 0)
                    {
                        _playerServer.InvPlayer.DamageItemCloth((int)EnumCloth.Shoes);
                    }
                    if ((parts & BodyDamage.Legs) != 0)
                    {
                        _playerServer.InvPlayer.DamageItemCloth((int)EnumCloth.Pants);
                    }
                    if ((parts & BodyDamage.Body) != 0)
                    {
                        _playerServer.InvPlayer.DamageItemCloth((int)EnumCloth.Jacket);
                    }
                    if ((parts & BodyDamage.Head) != 0)
                    {
                        _playerServer.InvPlayer.DamageItemCloth((int)EnumCloth.Hat);
                    }
                }
            }
            return damage;
        }
    }
}

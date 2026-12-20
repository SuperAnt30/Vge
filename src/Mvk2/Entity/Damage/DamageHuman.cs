using Mvk2.Item;
using System;
using Vge.Entity;
using WinGL.Util;

namespace Mvk2.Entity.Damage
{
    /// <summary>
    /// Класс урона для человеко подобных
    /// </summary>
    public class DamageHuman : DamageLiving
    {
        /// <summary>
        /// Жёсткость защиты: чем больше, тем лучше одежда держит сильные удары.
        /// При ударе силой K защита работает ровно наполовину
        /// </summary>
        private const float _armorK = 10f;

        /// <summary>
        /// Веса частей по номеру бита: 0 Feet, 1 Legs, 2 Body, 3 Head.
        /// Объявлен выше _partShare: статические поля инициализируются по порядку в файле
        /// </summary>
        public static readonly float[] PartWeight = { .1f, .3f, .4f, .2f };
        /// <summary>
        /// Готовая доля урона каждой части для каждой маски: [parts * 4 + номер бита].
        /// Для незадетой части 0. Считается один раз при загрузке класса
        /// </summary>
        private readonly static float[] _partShare = _BuildPartShare();

        /// <summary>
        /// Конвертация чтоб получить индекс ячейки одежды при уроне части тела
        /// </summary>
        private readonly static int[] _partToCloth = new int[]
            {
                (int)EnumCloth.Shoes, // Feet Стопы
                (int)EnumCloth.Pants, // Legs Ноги
                (int)EnumCloth.Jacket, // Body Тело
                (int)EnumCloth.Hat // Head Голова
            };

        /// <summary>
        /// Конвертация чтоб получить индекс ячейки остальной одежды при уроне всех частей тела
        /// </summary>
        private readonly static int[] _partToClothOther = new int[]
            {
                (int)EnumCloth.HandLeft,
                (int)EnumCloth.Neck, // Шея
                (int)EnumCloth.Backpack, // Рюкзак
                (int)EnumCloth.Belt // Пояс
            };


        public DamageHuman(EntityLiving entity) : base(entity)
        {
        }

        private static float[] _BuildPartShare()
        {
            float[] shares = new float[16 * 4];
            for (int parts = 1; parts < 16; parts++)
            {
                float sum = 0f;
                for (int i = 0; i < 4; i++)
                {
                    if ((parts & (1 << i)) != 0) sum += PartWeight[i];
                }
                for (int i = 0; i < 4; i++)
                {
                    if ((parts & (1 << i)) != 0) shares[parts * 4 + i] = PartWeight[i] / sum;
                }
            }
            return shares;
        }

        /// <summary>
        /// Броня на задетых частях: уменьшить урон и износить одежду
        /// </summary>
        protected override float _ApplyArmor(DamageSource source, int parts, float damage)
        {
            if (parts == BodyDamage.Null)
            {
                // Игнарируем
                return damage;
            }

            int baseIndex = parts << 2;
            float result = 0f;
            for (int i = 0; i < 4; i++)
            {
                float k = _partShare[baseIndex + i];
                if (k == 0f) continue; // часть не задета

                float share = damage * k;
                int indexCloth = _partToCloth[i];
                float p = _entity.Inventory.GetClothProtection(indexCloth);
                if (p == 0f)
                {
                    // Нет одежды или её защиты
                    result += share;
                }
                else
                {
                    p *= source.ArmorFactor;
                    float reduction = p * _armorK / (_armorK + share * source.Penetration);
                    result += share * (1f - reduction);
                    _entity.Inventory.DamageItemCloth(indexCloth, Mth.Max(1, (int)(share / 2f)));
                }
                
            }
            if (parts == BodyDamage.All)
            {
                // Надо пробежаться по остальным вещам и нанести урон
                for (int i = 0; i < 4; i++)
                {
                    int indexCloth = _partToClothOther[i];
                    if (_entity.Inventory.GetCloth(indexCloth) != null)
                    {
                        _entity.Inventory.DamageItemCloth(indexCloth, Mth.Max(1, (int)(damage / 2f)));
                    }
                }
            }
            //Console.WriteLine("ApplyArmor " + damage + " => " + result);
            return result;
        }
    }
}

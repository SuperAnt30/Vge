using System.Collections.Generic;

namespace Vge.Entity
{
    /// <summary>
    /// Источник урона
    /// </summary>
    public sealed class DamageSource
    {
        #region Реестр

        /// <summary>
        /// Все зарегистрированные источники, индекс = Id.
        /// Объявлен ПЕРВЫМ: статические поля создаются по порядку в файле,
        /// и базовые источники ниже регистрируются уже в готовый список
        /// </summary>
        private static readonly List<DamageSource> _list = new List<DamageSource>();

        /// <summary>
        /// Зарегистрировать новый источник урона.
        /// Любой вызов из модуля сначала создаёт этот класс, а значит базовые источники
        /// движка всегда получают Id раньше модульных
        /// </summary>
        public static DamageSource Register(string name)
        {
            DamageSource source = new DamageSource((byte)_list.Count, name);
            _list.Add(source);
            return source;
        }

        /// <summary>
        /// Источник по Id (из сетевого пакета)
        /// </summary>
        public static DamageSource Get(byte id) => id < _list.Count ? _list[id] : null;

        /// <summary>
        /// Количество зарегистрированных источников
        /// </summary>
        public static int Count => _list.Count;

        #endregion

        #region Базовые источники движка

        /// <summary>
        /// Вне мира. Проходит сквозь любой иммунитет
        /// </summary>
        public static readonly DamageSource OutOfWorld = Register(L.T("DamageOutOfWorld")).SetIgnoreImmunity().SetArmor(0);
        /// <summary>
        /// Падение
        /// </summary>
        public static readonly DamageSource Fall = Register(L.T("DamageFall")).SetArmor(.5f);
        /// <summary>
        /// В огне, когда зашёл в него
        /// </summary>
        public static readonly DamageSource InFire = Register(L.T("DamageInFire")).SetFire().SetArmor(.5f);
        /// <summary>
        /// От огня, когда долго горел из-за огня
        /// </summary>
        public static readonly DamageSource OnFire = Register(L.T("DamageOnFire")).SetFire().SetArmor(.5f);
        /// <summary>
        /// Лава
        /// </summary>
        public static readonly DamageSource Lava = Register(L.T("DamageLava")).SetFire().SetArmor(.3f);
        /// <summary>
        /// Тонем
        /// </summary>
        public static readonly DamageSource Drown = Register(L.T("DamageDrown")).SetArmor(0);
        /// <summary>
        /// Игрок
        /// </summary>
        public static readonly DamageSource Player = Register(L.T("DamagePlayer"));

        #endregion

        /// <summary>
        /// Порядковый номер, для сети и сохранений
        /// </summary>
        public readonly byte Id;
        /// <summary>
        /// Имя, для сообщений о смерти и отладки
        /// </summary>
        public readonly string Name;

        /// <summary>
        /// Насколько помогает одежда: 1 — полностью, 0 — не помогает
        /// </summary>
        public float ArmorFactor { get; private set; } = 1f;
        /// <summary>
        /// Огненный урон: на него действует иммунитет к огню
        /// </summary>
        public bool IsFire { get; private set; }
        /// <summary>
        /// Проходит сквозь любой иммунитет (выпадение из мира, команда kill)
        /// </summary>
        public bool IsIgnoreImmunity { get; private set; }
        /// <summary>
        /// Пробитие одежды: 0.5 почти не пробивает, 1 обычно, 2–4 пуля
        /// </summary>
        public float Penetration { get; private set; } = 1f;

        private DamageSource(byte id, string name)
        {
            Id = id;
            Name = name;
        }

        #region Настройка при регистрации

        public DamageSource SetArmor(float factor)
        {
            ArmorFactor = factor;
            return this;
        }

        public DamageSource SetFire()
        {
            IsFire = true;
            return this;
        }

        public DamageSource SetIgnoreImmunity()
        {
            IsIgnoreImmunity = true;
            return this;
        }

        public DamageSource SetPenetration(float penetration)
        {
            Penetration = penetration;
            return this;
        }

        #endregion

        public override string ToString() => Name;
    }
}

///// <summary>
///// Перечень базовых источников урона
///// </summary>
//public static class DamageSource
//    {
//        /// <summary>
//        /// Вне мира
//        /// </summary>
//        public const byte OutOfWorld = 0;
//        /// <summary>
//        /// Падение
//        /// </summary>
//        public const byte Fall = 1;
//        /// <summary>
//        /// В огне, когда зашёл в него
//        /// </summary>
//        public const byte InFire = 2;
//        /// <summary>
//        /// От огня, когда долго горел из-за огня
//        /// </summary>
//        public const byte OnFire = 3;
//        /// <summary>
//        /// Лава
//        /// </summary>
//        public const byte Lava = 4;
//        /// <summary>
//        /// Тонем
//        /// </summary>
//        public const byte Drown = 5;
//        /// <summary>
//        /// Игрок
//        /// </summary>
//        public const byte Player = 6;

//        public readonly static string[] Names = new string[] {
//            "OutOfWorld",
//            "Fall",
//            "InFire",
//            "OnFire",
//            "Lava",
//            "Drown",
//            "Player"
//        };


        ///// <summary>
        ///// В стене
        ///// </summary>
        //InWall,
        ///// <summary>
        ///// Соприкосновение с кактусом
        ///// </summary>
        //Cactus,
        ///// <summary>
        ///// Источник взрыва
        ///// </summary>
        //ExplosionSource,
        ///// <summary>
        ///// Кусочек
        ///// </summary>
        //Piece,
        
        ///// <summary>
        ///// Нанести урон мобом
        ///// </summary>
        //CauseMobDamage,
        ///// <summary>
        ///// Принудительная смерть от команды
        ///// </summary>
        //Kill,
        ///// <summary>
        ///// Заноза в кровате
        ///// </summary>
        //Splinter,
        ///// <summary>
        ///// Мушкет
        ///// </summary>
        //Musket
//    }
//}

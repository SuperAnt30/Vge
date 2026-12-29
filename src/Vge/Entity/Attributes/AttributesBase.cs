using System;
using System.Runtime.CompilerServices;
using Vge.Entity.Player;
using Vge.NBT;
using Vge.Network.Packets.Server;
using Vge.Realms;

namespace Vge.Entity.Attributes
{
    /// <summary>
    /// Атрибуты для игрока с базовыми характеристиками
    /// </summary>
    public class AttributesBase
    {
        /// <summary>
        /// Сила
        /// </summary>
        private readonly AttributeProgress _strength;
        /// <summary>
        /// Ловкость
        /// </summary>
        private readonly AttributeProgress _agility;
        /// <summary>
        /// Интеллект
        /// </summary>
        private readonly AttributeProgress _intelligence;

        private int _bonusAir;
        private int _bonusStamina;
        private int _bonusEnergy;

        /// <summary>
        /// Локализация
        /// </summary>
        private static readonly string[] _local = new string[] {
            L.T("Strength{0}"),
            L.T("Agility{0}"),
            L.T("Intelligence{0}")
        };

        /// <summary>
        /// Локализация системного ответа
        /// </summary>
        private static readonly string[] _localLevel = new string[] {
            L.T("StrengthIncreased{0}"),
            L.T("AgilityIncreased{0}"),
            L.T("IntelligenceIncreased{0}")
        };

        /// <summary>
        /// Локализация системного ответа для всех
        /// </summary>
        private static readonly string[] _localStage = new string[] {
            L.T("Player{0}StrengthIncreased{1}"),
            L.T("Player{0}AgilityIncreased{1}"),
            L.T("Player{0}IntelligenceIncreased{1}")
        };

        public AttributesBase()
        {
            _strength = new AttributeProgress(2.5f);
            _agility = new AttributeProgress(1.5f); // 2.0f
            //_strength = new AttributeProgress(.025f);
            //_agility = new AttributeProgress(.025f); // 2.0f
            _intelligence = new AttributeProgress(1f);
        }

        #region Bonus

        /// <summary>
        /// Бонус для максимума здоровья
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetBonusHelath() => 0;

        /// <summary>
        /// Бонус для максимума кислорода
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetBonusAir() => _bonusAir;

        /// <summary>
        /// Бонус для максимума выносливости
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetBonusStamina() => _bonusStamina;

        /// <summary>
        /// Бонус для максимума энергии
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetBonusEnergy() => _bonusEnergy;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void _UpBonusAgility()
        {
            _bonusAir = (int)(_agility.Level * .1f) * 20;
            _bonusStamina = (int)(_agility.Level * .1f) * 30;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void _UpBonusStrength()
        {
            _bonusEnergy = (int)(_strength.Level * .1f) * 10;
        }

        #endregion

        #region Get

        /// <summary>
        /// Получить коэффициент Cилы
        /// По шагам кратно 10%
        /// 0-10 = 1.5
        /// 10-20 = 1.4
        /// 20-30 = 1.3
        /// 30-40 = 1.2
        /// 40-50 = 1.1
        /// 50-60 = 1.0
        /// 60-70 = 0.9
        /// 70-80 = 0.8
        /// 80-90 = 0.7
        /// 90-99 = 0.6
        /// 100   = 0.5
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetStrength() => 1.5f - (int)(_strength.Level * .1f) * .1f;

        /// <summary>
        /// Скорость восстановления выносливости и кислорода
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetAgilityStamina() => _agility.Level > 60 ? 2 : 1;

        /// <summary>
        /// Получить коэффициент Ловкости для паузы разрушения блока
        /// По шагам кратно 10%
        /// 0-10  = 1.1
        /// 10-20 = 1.04
        /// 20-30 = 0.98
        /// 30-40 = 0.92
        /// 40-50 = 0.86
        /// 50-60 = 0.80
        /// 60-70 = 0.74
        /// 70-80 = 0.68
        /// 80-90 = 0.62
        /// 90-99 = 0.56
        /// 100   = 0.50
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetAgilityPause() => 1.1f - (int)(_agility.Level * .1f) * .06f;

        /// <summary>
        /// Получить коэффициент Ловкости для перемещения вперёд
        /// 0-10  = 0.95   3.9 m/c
        /// 10-20 = 0.965 
        /// 20-30 = 0.980 
        /// 30-40 = 0.995 
        /// 40-50 = 1.010 
        /// 50-60 = 1.025 
        /// 60-70 = 1.040 
        /// 70-80 = 1.055 
        /// 80-90 = 1.070 
        /// 90-99 = 1.085 
        /// 100   = 1.1    4.85 m/c
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetAgilityForward() => .95f + (int)(_agility.Level * .1f) * .015f;

        /// <summary>
        /// Получить коэффициент Ловкости для вертикали
        /// 0-10  = 0.95
        /// 10-20 = 0.97
        /// 20-30 = 0.99
        /// 30-40 = 1.01
        /// 40-50 = 1.03
        /// 50-60 = 1.05
        /// 60-70 = 1.07
        /// 70-80 = 1.09
        /// 80-90 = 1.11
        /// 90-99 = 1.13
        /// 100   = 1.15
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetAgilityVertical() => .95f + (int)(_agility.Level * .1f) * .02f;

        /// <summary>
        /// Получить коэффициент Ловкости для падения
        /// 0-10  = 1.00
        /// 100   = 0.90
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float GetAgilityFall() => 1f - (int)(_agility.Level * .1f) * .01f;

        #endregion

        #region Set

        /// <summary>
        /// Изменить уровень Cилы
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void StrengthSet(PlayerServer player, int level)
        {
            _strength.SetLevel(level);
            player.SendPacket(new PacketS0APlayerAttributes(0, _strength.Total, true));
            _UpBonusStrength();
        }
        /// <summary>
        /// Изменить уровень Ловкость
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AgilitySet(PlayerServer player, int level)
        {
            _agility.SetLevel(level);
            player.SendPacket(new PacketS0APlayerAttributes(1, _agility.Total, true));
            _UpBonusAgility();
        }
        /// <summary>
        /// Изменить уровень Интелект
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void IntelligenceSet(PlayerServer player, int level)
        {
            _intelligence.SetLevel(level);
            player.SendPacket(new PacketS0APlayerAttributes(2, _intelligence.Total, true));
        }

        #endregion

        #region Add

        /// <summary>
        /// Увеличить Cилу
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void StrengthAdd(PlayerServer player, int points = 1)
        {
            if (!player.CreativeMode)
            {
                _SendMessage(player, _strength.Add(points), _strength, 0);
                player.SendPacket(new PacketS0APlayerAttributes(0, _strength.Total, true));
                _UpBonusStrength();
                //Console.WriteLine("StrengthAdd");
            }
        }
        /// <summary>
        /// Увеличить Ловкость
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void AgilityAdd(PlayerServer player, int points = 1)
        {
            if (!player.CreativeMode)
            {
                _SendMessage(player, _agility.Add(points), _agility, 1);
                player.SendPacket(new PacketS0APlayerAttributes(1, _agility.Total, true));
                _UpBonusAgility();
                //Console.WriteLine("AgilityAdd");
            }
        }
        /// <summary>
        /// Увеличить Интеллект
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void IntelligenceAdd(PlayerServer player, int points = 1)
        {
            if (!player.CreativeMode)
            {
                _SendMessage(player, _intelligence.Add(points), _intelligence, 2);
                player.SendPacket(new PacketS0APlayerAttributes(2, _intelligence.Total, true));
                //Console.WriteLine("IntelligenceAdd");
            }
        }

        /// <summary>
        /// Отправить сообщение если это необходимо
        /// </summary>
        private void _SendMessage(PlayerServer player, ResultAtProgress result, 
            AttributeProgress attribute, int index)
        {
            if (result == ResultAtProgress.Stage)
            {
                player.GetWorldServer().Tracker.SendToAllMessageEntity(player.Id,
                    string.Format(_localStage[index], player.GetName(), attribute.LevelInt));
            }
            if (result != ResultAtProgress.None)
            {
                player.SendMessage(string.Format(_localLevel[index], attribute.LevelInt));
            }
        }

        #endregion

        #region Progress

        /// <summary>
        /// Заполнение до следующего целого уровня 0..1. Сила
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float StrengthProgress() => _strength.Progress();
        /// <summary>
        /// Заполнение до следующего целого уровня 0..1. Ловкость
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float AgilityProgress() => _agility.Progress();
        /// <summary>
        /// Заполнение до следующего целого уровня 0..1. Интеллект
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float IntelligenceProgress() => _intelligence.Progress();

        #endregion

        /// <summary>
        /// Вернуть строку для подсказки
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string GetToolTip() =>
            string.Format(_local[0], _strength.LevelInt) + " " + _strength.ToProgress() + ChatStyle.Br +
            string.Format(_local[1], _agility.LevelInt) + " " + _agility.ToProgress() + ChatStyle.Br +
            string.Format(_local[2], _intelligence.LevelInt) + " " + _intelligence.ToProgress();

        /// <summary>
        /// Получили пакет с сервера
        /// </summary>
        public virtual void ReceivedPacket(PacketS0APlayerAttributes packet)
        {
            if (packet.Action == PacketS0APlayerAttributes.EnumAction.AttributAll)
            {
                _strength.SetTotal(packet.Attributes[0]);
                _agility.SetTotal(packet.Attributes[1]);
                _intelligence.SetTotal(packet.Attributes[2]);
                _UpBonusStrength();
                _UpBonusAgility();
            }
            else
            {
                // Один параметр
                switch (packet.Attributes[0])
                {
                    case 0: 
                        _strength.SetTotal(packet.Attributes[1]);
                        _UpBonusStrength(); 
                        break;
                    case 1: 
                        _agility.SetTotal(packet.Attributes[1]);
                        _UpBonusAgility(); 
                        break;
                    case 2: _intelligence.SetTotal(packet.Attributes[1]); break;
                }
            }
        }

        /// <summary>
        /// Сгенерировать массив всех параметров для передачи по сети
        /// </summary>
        public virtual int[] ToAllArray() => new int[]
        {
            _strength.Total, _agility.Total, _intelligence.Total
        };

        #region NBT

        public virtual void WriteToNBT(TagCompound nbt)
        {
            TagCompound tag = new TagCompound();
            tag.SetInt("Strength", _strength.Total);
            tag.SetInt("Agility", _agility.Total);
            tag.SetInt("Intelligence", _intelligence.Total);
            nbt.SetTag("Attributes", tag);
        }

        public virtual void ReadFromNBT(TagCompound nbt)
        {
            TagCompound tag = nbt.GetCompoundTag("Attributes");
            _strength.SetTotal(tag.GetInt("Strength"));
            _agility.SetTotal(tag.GetInt("Agility"));
            _intelligence.SetTotal(tag.GetInt("Intelligence"));

            //Strength.SetTotal(70);
            //Agility.SetTotal(0);
            //Agility.SetTotal(499000);
            //_strength.SetLevel(0);
            //_agility.SetLevel(0);
            //_intelligence.SetLevel(0);
            // _agility.SetLevel(100);

            //_agility.SetLevel(0);
            //Intelligence.SetTotal(2399);
        }

        #endregion
    }
}

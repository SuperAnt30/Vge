using System.Runtime.CompilerServices;
using WinGL.Util;

namespace Vge.Entity.Attributes
{
    /// <summary>
    /// Прокачка одного атрибута: копим очки, уровень 0..100 дробный.
    /// 5 вех по 20 уровней, внутри вехи цена 1 уровня постоянная = 1000 · k² (k — номер вехи 1..5):
    ///   0–20    1 000 за уровень,    всего на конец  20 000
    ///   20–40   4 000 за уровень,    всего на конец 100 000
    ///   40–60   9 000 за уровень,    всего на конец 280 000
    ///   60–80  16 000 за уровень,    всего на конец 600 000
    ///   80–100 25 000 за уровень,    всего на конец 1 100 000
    /// Хранится только Total — уровень всегда вычисляется из него
    /// </summary>
    public class AttributeProgress
    {
        /// <summary>
        /// Максимальный уровень
        /// </summary>
        private const int _maxLevel = 100;
        /// <summary>
        /// Уровней в одной вехе
        /// </summary>
        private const int _stageLevels = 20;

        /// <summary>
        /// Опыт для максимального уровня
        /// </summary>
        public readonly int MaxTotal = 1100000;

        /// <summary>
        /// Накопленный опыт — единственное, что сохраняется и передаётся по сети
        /// </summary>
        public int Total { get; private set; }
        /// <summary>
        /// Уровень с дробной частью 0..100. Пересчитывается при изменении, чтение бесплатное
        /// </summary>
        public float Level { get; private set; }
        /// <summary>
        /// Целый уровень 0..100
        /// </summary>
        public int LevelInt => (int)Level;
        /// <summary>
        /// Номер вехи 0..5: сколько полных вех по 20 уровней пройдено
        /// </summary>
        public int Stage => LevelInt / _stageLevels;
        /// <summary>
        /// Достигнут ли максимум
        /// </summary>
        public bool IsMax => Total >= MaxTotal;

        /// <summary>
        /// Опыт на начало каждой вехи
        /// </summary>
        private readonly int[] _stageStart = new int[5];
        /// <summary>
        /// Цена одного уровня внутри вехи
        /// </summary>
        private readonly int[] _stageCost = new int[5];

        public AttributeProgress(float speed)
        {
            //speed = 0.5            
            //20  200  4000
            //40  800  20000
            //60  1800 56000
            //80  3200 120000
            //100 5000 220000

            //speed = 2.0            
            //20  800   16000
            //40  3200  80000
            //60  7200  224000
            //80  12800 480000
            //100 20000 880000

            //speed = 2.5            
            //20  1000  20000
            //40  4000  100000
            //60  9000  280000
            //80  16000 600000
            //100 25000 1100000

            int total = 0;
            for (int i = 0; i < 5; i++)
            {
                int k = i + 1;
                _stageStart[i] = total;
                _stageCost[i] = Mth.Round(400f * speed * k * k);
                total += _stageLevels * _stageCost[i];
            }
            MaxTotal = total;
        }

        #region Изменение

        /// <summary>
        /// Добавить опыт. Возвращает число пройденных вех (каждые 20 уровней), обычно 0
        /// </summary>
        public ResultAtProgress Add(int points)
        {
            if (points <= 0 || Total >= MaxTotal) return 0;

            int levelOld = LevelInt;
            // Без переполнения int при больших наградах
            Total = points >= MaxTotal - Total ? MaxTotal : Total + points;
            Level = _LevelForTotal(Total);

            int levelNew = LevelInt;
            if (Crossed(levelOld, levelNew, 5))
            {
                // Сменился этап
                return ResultAtProgress.Stage;
            }
            if (levelNew != levelOld)
            {
                // сменился уровень
                return ResultAtProgress.Level;
            }
            return ResultAtProgress.None;
        }

        /// <summary>
        /// Задать опыт напрямую (загрузка сохранения, пакет с сервера)
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetTotal(int total)
        {
            Total = Mth.Min(Mth.Max(total, 0), MaxTotal);
            Level = _LevelForTotal(Total);
        }

        /// <summary>
        /// Задать уровень напрямую (команда, отладка)
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void SetLevel(float level) => SetTotal(_TotalForLevel(level));

        #endregion

        #region Отображение

        /// <summary>
        /// Заполнение до следующего целого уровня 0..1.
        /// Внутри вехи цена уровня постоянная, поэтому это просто дробная часть Level
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public float Progress() => IsMax ? 1f : Level - LevelInt;

        /// <summary>
        /// Сколько опыта осталось до следующего целого уровня
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int ToNextLevel() => IsMax ? 0 : _TotalForLevel(LevelInt + 1) - Total;

        /// <summary>
        /// Сколько опыта осталось до следующей вехи (20, 40, 60, 80, 100)
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int ToNextStage() => IsMax ? 0 : _TotalForLevel((Stage + 1) * _stageLevels) - Total;

        /// <summary>
        /// Прогресс текущего уровня в виде [сделано/нужно], например [25/3000]
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string ToProgress()
        {
            if (IsMax) return "";// [max]";
            int level = LevelInt;
            int from = _TotalForLevel(level);
            int need = _TotalForLevel(level + 1) - from;
            return "  " + (Total - from) + "/" + need + "";
        }

        #endregion

        #region Формулы

        /// <summary>
        /// Был ли переход кратно задоного шага
        /// </summary>
        public static bool Crossed(int levelOld, int levelNew, int step)
            => levelNew / step != levelOld / step;

        /// <summary>
        /// Сколько всего опыта нужно для уровня 0..100 (можно дробного)
        /// </summary>
        private int _TotalForLevel(float level)
        {
            if (level >= _maxLevel) return MaxTotal;
            if (level <= 0f) return 0;
            int k = (int)(level / _stageLevels);  // индекс вехи 0..4
            return _stageStart[k] + (int)((level - k * _stageLevels) * _stageCost[k]);
        }

        /// <summary>
        /// Уровень 0..100 (дробный) по накопленному опыту
        /// </summary>
        private float _LevelForTotal(int total)
        {
            if (total >= MaxTotal) return _maxLevel;
            if (total <= 0) return 0f;
            int k = _stageStart.Length - 1;
            while (total < _stageStart[k]) k--;  // не больше 4 проверок
            return k * _stageLevels + (total - _stageStart[k]) / (float)_stageCost[k];
        }

        #endregion

        public override string ToString() => Level.ToString("0.00") + " (" + Total + ")";
    }

    /// <summary>
    /// Вариант при добавлении опыта
    /// </summary>
    public enum ResultAtProgress
    {
        /// <summary>
        /// Нет значемого события
        /// </summary>
        None,
        /// <summary>
        /// Сменился уровень
        /// </summary>
        Level,
        /// <summary>
        /// Сменился этап (Вех)
        /// </summary>
        Stage
    }
}

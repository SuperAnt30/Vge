using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using Vge.Json;
using Vge.Util;
using Vge.World.Block.List;

namespace Vge.World.Block
{
    /// <summary>
    /// Регистрация блоков
    /// </summary>
    public sealed class BlocksReg
    {
        /// <summary>
        /// Псевдоним обязательного блока барьер
        /// </summary>
        // public const string Barrier = "Barrier";

        /// <summary>
        /// Таблица блоков для регистрации
        /// </summary>
        public static readonly BlockRegTable Table = new BlockRegTable();
        /// <summary>
        /// Объект генерации атласа блоков и предметов
        /// </summary>
        public static readonly GeneratingAtlas BlockItemAtlas = new GeneratingAtlas();

#if DEBUG
        /// <summary>
        /// Чёрный список параметров json, которые не пишутся в отладочную таблицу BlocksTable.txt.
        /// Регистр не учитывается. Пример: BlocksReg.DebugTableExclude.Add("Variants");
        /// Можно заполнять из игры до инициализации блоков, в Release сборке не используется
        /// </summary>
        public static readonly HashSet<string> DebugTableExclude = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
             "Variants"
        };
        /// <summary>
        /// Для отладки, json всех зарегистрированных блоков (с учётом Parent) для таблицы BlocksTable.txt
        /// </summary>
        private static readonly List<DebugJsonRow> _debugBlocks = new List<DebugJsonRow>();
#endif
        /// <summary>
        /// Справочник всех форм
        /// </summary>
        private static readonly Dictionary<string, JsonCompound> _shapes = new Dictionary<string, JsonCompound>();
        /// <summary>
        /// Справочник родлителей стат блока
        /// </summary>
        private static Dictionary<string, JsonCompound> _parentStats = new Dictionary<string, JsonCompound>();


        /// <summary>
        /// Инициализация блоков, если window не указывать, прорисовки о статусе не будет (для сервера)
        /// </summary>
        public static void Initialization(WindowMain window = null)
        {
            if (window != null)
            {
                window.LScreen.Process(L.T("CreateBlocks"));
                window.DrawFrame();
            }

            _InitializationBegin();
        }

        /// <summary>
        /// Перед инициализацией
        /// </summary>
        private static void _InitializationBegin()
        {
            // Создаём графический объект гдля генерации атласа блокоы
            BlockItemAtlas.CreateImage();
#if DEBUG
            _debugBlocks.Clear();
#endif

            // Очистить таблицы и вспомогательные данные json
            _Clear();
        }

        /// <summary>
        /// Инициализация атласа блоков и предметов, после инициализации блоков и предметов
        /// </summary>
        public static void InitializationAtlas(WindowMain window)
        {
            BlockItemAtlas.EndImage(window.Render.Texture);
#if DEBUG
            // Для отладки сохранить таблицы блоков и предметов в файлы
            DebugSaveTable("TableBlocks.txt", _debugBlocks, DebugTableExclude);
            Vge.Item.ItemsReg.DebugSaveTable();
#endif
        }

        /// <summary>
        /// Корректировка блоков после загрузки, если загрузки нет,
        /// всё равно надо, для активации
        /// </summary>
        public static void Correct(CorrectTable correct)
        {
            //Ce.Blocks = new BlockArrays(); // 2025-06-04 Не помню почему так было, но бывали нал, возможно до создание мира
            correct.CorrectRegLoad(Table);
            Ce.Blocks = new BlockArrays();

            // Очистить таблицы и вспомогательные данные json
            _Clear();
        }

        /// <summary>
        /// Очистить таблицы и вспомогательные данные json
        /// </summary>
        private static void _Clear()
        {
            // Очистить массивы регистрации
            Table.Clear();
            // Очистить вспомогательные данные json
            _parentStats.Clear();
            _shapes.Clear();
        }

        /// <summary>
        /// Зарегистрировать блок
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static BlockBase RegisterBlockClass(string alias, MaterialBase material, string path = "")
        {
            BlockBase block = new BlockBase(material);
            RegisterBlockClass(alias, block, path);
            return block;
        }

        /// <summary>
        /// Зарегистрировать полупрозрачными блок
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static BlockAlpha RegisterBlockClassAlpha(string alias, MaterialBase material)
        {
            BlockAlpha block = new BlockAlpha(material);
            RegisterBlockClass(alias, block);
            return block;
        }

        /// <summary>
        /// Зарегистрировать блок жидкости
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static BlockLiquid RegisterBlockClassLiquid(string alias, MaterialBase material, bool alphaSort)
        {
            BlockLiquid block = new BlockLiquid(material, alphaSort);
            RegisterBlockClass(alias, block);
            return block;
        }

        /// <summary>
        /// Зарегистрировать блок
        /// </summary>
        public static void RegisterBlockClass(string alias, BlockBase blockObject, string path = "")
        {
            if (path != "") path += Path.DirectorySeparatorChar;
            JsonRead jsonRead = new JsonRead(Options.PathBlocks + path + alias + ".json");
            
            if (jsonRead.IsThereFile)
            {
                JsonCompound state = _ParentState(jsonRead.Compound);
                List<JsonKeyValue> shapes = new List<JsonKeyValue>();
                if (state.IsKey(Ctb.Variants))
                {
                    JsonArray variants = state.GetArray(Ctb.Variants);
                    foreach (JsonCompound variant in variants.Items)
                    {
                        _ShapeAdd(variant.GetString(Ctb.Shape), shapes);
                    }
                }
                if (state.IsKey(Ctb.Liquid))
                {
                    string shapeName = state.GetString(Ctb.Liquid);
                    shapes.Add(new JsonKeyValue(shapeName, GetShape(shapeName)));
                }
                blockObject.InitAliasAndJoinN1(alias, state, new JsonCompound(shapes.ToArray()));
                Table.Add(alias, blockObject);
#if DEBUG
                _debugBlocks.Add(new DebugJsonRow(alias, path, state));
#endif
            }
            else
            {
                throw new Exception(Sr.GetString(Sr.FileMissingJsonBlock, alias));
            }
            
            //_window.LScreen.Process("Block init " + alias);
            //_window.DrawFrame();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void _ShapeAdd(string shapeName, List<JsonKeyValue> shapes)
        {
            foreach (JsonKeyValue shape in shapes)
            {
                if (shape.IsKey(shapeName))
                {
                    return;
                }
            }
            shapes.Add(new JsonKeyValue(shapeName, GetShape(shapeName)));
        }

        #region Shape

        /// <summary>
        /// Получить фигуру из кэша или сначала добавив в кэш и потом получим
        /// </summary>
        public static JsonCompound GetShape(string name)
        {
            if(name != "")
            {
                if (_shapes.ContainsKey(name))
                {
                    return _shapes[name];
                }
                // Добавляем фигуру
                JsonRead jsonRead = new JsonRead(Options.PathShapeBlocks + name + ".json");
                if (jsonRead.IsThereFile)
                {
                    return _ParentShape(jsonRead.Compound);
                }
            }
            return new JsonCompound(); 
        }

        /// <summary>
        /// Проверяем наличие парента для фигуры, если имеется то корректируем JsonCompound и возвращаем с его учётом
        /// </summary>
        private static JsonCompound _ParentShape(JsonCompound compound)
        {
            string parent = compound.GetString("Parent");
            if (parent != "")
            {
                // Имеется родитель
                if (_shapes.ContainsKey(parent))
                {
                    // Имеется в справочнике
                    return _SetChildState(_shapes[parent], compound);
                }
                else
                {
                    JsonRead jsonRead = new JsonRead(Options.PathShapeBlocks + parent + ".json");
                    if (jsonRead.IsThereFile)
                    {
                        JsonCompound state = _ParentShape(jsonRead.Compound);
                        _shapes.Add(parent, state);
                        return _SetChildState(state, compound);
                    }
                }
            }
            return compound;
        }

        #endregion

        #region State

        /// <summary>
        /// Проверяем наличие парента для стат, если имеется то корректируем JsonCompound и возвращаем с его учётом
        /// </summary>
        private static JsonCompound _ParentState(JsonCompound compound)
        {
            string parent = compound.GetString("Parent");
            if (parent != "")
            {
                // Имеется родитель
                if (_parentStats.ContainsKey(parent))
                {
                    // Имеется в справочнике
                    return _SetChildState(_parentStats[parent], compound);
                }
                else
                {
                    JsonRead jsonRead = new JsonRead(Options.PathBlocks + parent + ".json");
                    if (jsonRead.IsThereFile)
                    {
                        JsonCompound state = _ParentState(jsonRead.Compound);
                        _parentStats.Add(parent, state);
                        return _SetChildState(state, compound);
                    }
                }
            }
            return compound;
        }

        /// <summary>
        /// Склеить ребёнка к основе для стат блока
        /// </summary>
        private static JsonCompound _SetChildState(JsonCompound main, JsonCompound child)
        {
            bool add = true;
            int i, count;
            List<JsonKeyValue> list = new List<JsonKeyValue>(main.Items);

            foreach (JsonKeyValue json in child.Items)
            {
                count = main.Items.Length;
                for (i = 0; i < count; i++)
                {
                    if (main.Items[i].IsKey(json.Key))
                    {
                        list[i] = json;
                        add = false;
                        break;
                    }
                }
                if (add)
                {
                    list.Add(json);
                }
                else
                {
                    add = true;
                }
            }

            return new JsonCompound(list.ToArray());
        }

        #endregion

#if DEBUG

        #region Debug

        /// <summary>
        /// Максимальная длинна текста в ячейке Excel 32767, берём с запасом
        /// </summary>
        private const int _debugMaxCell = 32000;

        /// <summary>
        /// Данные блока или предмета для отладочной таблицы
        /// </summary>
        internal struct DebugJsonRow
        {
            public readonly string Alias;
            public readonly string Path;
            public readonly JsonCompound State;

            public DebugJsonRow(string alias, string path, JsonCompound state)
            {
                Alias = alias;
                Path = path.TrimEnd(System.IO.Path.DirectorySeparatorChar);
                State = state;
            }
        }

        /// <summary>
        /// Отладка, сохранить таблицу всех блоков (или предметов) со всеми атрибутами json.
        /// Колонки разделены табуляцией, первая строка заголовок, удобно открывать в Excel.
        /// Колонки это объединение всех ключей json всех строк, в порядке первого появления,
        /// кроме ключей из чёрного списка exclude.
        /// </summary>
        internal static void DebugSaveTable(string fileName, List<DebugJsonRow> rows, HashSet<string> exclude)
        {
            // Собираем все ключи (без учёта регистра, как и JsonKeyValue.IsKey)
            List<string> keys = new List<string>();
            Dictionary<string, int> keyIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (DebugJsonRow block in rows)
            {
                foreach (JsonKeyValue json in block.State.Items)
                {
                    if (!exclude.Contains(json.Key) && !keyIndex.ContainsKey(json.Key))
                    {
                        keyIndex.Add(json.Key, keys.Count);
                        keys.Add(json.Key);
                    }
                }
            }

            StringBuilder sb = new StringBuilder();
            // Заголовок
            sb.Append("Id\tAlias\tPath");
            foreach (string key in keys)
            {
                sb.Append('\t').Append(_DebugCell(key));
            }
            sb.Append("\r\n");

            // Строки блоков
            string[] row = new string[keys.Count];
            int index;
            for (int i = 0; i < rows.Count; i++)
            {
                DebugJsonRow block = rows[i];
                Array.Clear(row, 0, row.Length);
                foreach (JsonKeyValue json in block.State.Items)
                {
                    if (keyIndex.TryGetValue(json.Key, out index))
                    {
                        row[index] = _DebugJsonToString(json.Value);
                    }
                }
                sb.Append(i).Append('\t').Append(_DebugCell(block.Alias))
                    .Append('\t').Append(_DebugCell(block.Path));
                foreach (string cell in row)
                {
                    sb.Append('\t');
                    if (cell != null) sb.Append(_DebugCell(cell));
                }
                sb.Append("\r\n");
            }

            // UTF-8 с BOM, чтоб Excel корректно показал кириллицу
            using (StreamWriter file = new StreamWriter(fileName, false, new UTF8Encoding(true)))
            {
                file.Write(sb.ToString());
            }
        }

        /// <summary>
        /// Подготовить текст ячейки: убрать табуляцию и переносы, обрезать под лимит Excel,
        /// и не дать Excel принять значение за формулу
        /// </summary>
        private static string _DebugCell(string value)
        {
            value = value.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
            if (value.Length > _debugMaxCell)
            {
                value = value.Substring(0, _debugMaxCell) + "...";
            }
            if (value.Length > 0 && (value[0] == '=' || value[0] == '+'))
            {
                value = "'" + value;
            }
            return value;
        }

        /// <summary>
        /// Компактная строка json для ячейки: значение как есть, объект и массив в одну строку
        /// </summary>
        private static string _DebugJsonToString(object value)
        {
            StringBuilder sb = new StringBuilder();
            _DebugJsonAppend(sb, value, true);
            return sb.ToString();
        }

        private static void _DebugJsonAppend(StringBuilder sb, object value, bool root)
        {
            if (value is JsonValue)
            {
                string s = ((JsonValue)value).Value ?? "";
                double d;
                if (root || s == "true" || s == "false"
                    || double.TryParse(s, System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out d))
                {
                    sb.Append(s);
                }
                else
                {
                    sb.Append('"').Append(s.Replace("\"", "\\\"")).Append('"');
                }
            }
            else if (value is JsonArray)
            {
                JsonArray array = (JsonArray)value;
                sb.Append('[');
                int count = array.Items != null ? array.Items.Length : 0;
                for (int i = 0; i < count; i++)
                {
                    if (i > 0) sb.Append(',');
                    _DebugJsonAppend(sb, array.Items[i], false);
                }
                sb.Append(']');
            }
            else if (value is JsonCompound)
            {
                JsonCompound compound = (JsonCompound)value;
                sb.Append('{');
                int count = compound.Items != null ? compound.Items.Length : 0;
                for (int i = 0; i < count; i++)
                {
                    if (i > 0) sb.Append(',');
                    sb.Append(compound.Items[i].Key).Append(':');
                    _DebugJsonAppend(sb, compound.Items[i].Value, false);
                }
                sb.Append('}');
            }
            else if (value != null)
            {
                sb.Append(value.ToString());
            }
        }

        #endregion

#endif
    }
}

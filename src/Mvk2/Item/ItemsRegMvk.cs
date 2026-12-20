using Mvk2.Item.List;
using Mvk2.Item.List.Blocks;
using Mvk2.Item.List.Craft;
using Mvk2.Item.List.Tools;
using Mvk2.World.Block;
using Vge.Item;
using Vge.Item.List;

namespace Mvk2.Item
{
    /// <summary>
    /// Регистрация предметов для Малювек 2
    /// </summary>
    public sealed class ItemsRegMvk
    {
        private const string _Blocks = "Blocks";
        private const string _ItemsForBlock = "ItemsForBlock";
        private const string _Craft = "Craft";
        private const string _Tools = "Tools";
        private const string _Cloth = "Cloth";
        private const string _Food = "Food";


        #region Blocks - Блоки

        public static ItemBase Debug { get; private set; }
        /// <summary>
        /// Блок стоячей воды
        /// </summary>
        public static ItemLiquid Water { get; private set; }
        /// <summary>
        /// Блок стоячей лавы
        /// </summary>
        public static ItemLiquid Lava { get; private set; }

        /// <summary>
        /// Булыжник
        /// </summary>
        public static ItemBase Cobblestone { get; private set; }
        /// <summary>
        /// Песок
        /// </summary>
        public static ItemBase Sand { get; private set; }
        /// <summary>
        /// Стекло
        /// </summary>
        public static ItemBase Glass { get; private set; }
        /// <summary>
        /// Брол
        /// </summary>
        public static ItemBase Brol { get; private set; }


        #endregion

        #region ItemsForBlock - Предметы для блока

        /// <summary>
        /// Дверь из досок
        /// </summary>
        public static ItemBase DoorOfPlanks { get; private set; }
        /// <summary>
        /// Верёвка
        /// </summary>
        public static ItemRope Rope { get; private set; }
        /// <summary>
        /// Ведро
        /// </summary>
        public static ItemBucket Bucket { get; private set; }
        /// <summary>
        /// Ведро с водой
        /// </summary>
        public static ItemLiquid BucketWater { get; private set; }
        /// <summary>
        /// Ведро с лавой
        /// </summary>
        public static ItemLiquid BucketLava { get; private set; }

        /// <summary>
        /// Спички
        /// </summary>
        public static ItemIncendiary Matches { get; private set; }

        /// <summary>
        /// Саженец берёзы
        /// </summary>
        public static ItemBase SaplingBirch { get; private set; }
        /// <summary>
        /// Саженец елового
        /// </summary>
        public static ItemBase SaplingConifer { get; private set; }
        /// <summary>
        /// Саженец фруктового
        /// </summary>
        public static ItemBase SaplingFruit { get; private set; }
        /// <summary>
        /// Саженец дуба
        /// </summary>
        public static ItemBase SaplingOak { get; private set; }
        /// <summary>
        /// Саженец сухой
        /// </summary>
        public static ItemBase SaplingDry { get; private set; }

        /// <summary>
        /// Берёзовый плод, серёжки
        /// </summary>
        public static ItemBase FetusBirch { get; private set; }
        /// <summary>
        /// Хаойный плод, шишка
        /// </summary>
        public static ItemBase FetusConifer { get; private set; }
        /// <summary>
        /// Фруктовый плод, яблоко или апельсин, ещё не решил
        /// </summary>
        public static ItemBase FetusFruit { get; private set; }
        /// <summary>
        /// Дубовый плод, жёлудь
        /// </summary>
        public static ItemBase FetusOak { get; private set; }




        /// <summary>
        /// Цветок клевер белый
        /// </summary>
        public static ItemBase FlowerClover { get; private set; }

        #endregion

        #region Craft - Для крафта

        /// <summary>
        /// Сухая трава
        /// </summary>
        public static ItemBase DryGrass { get; private set; }
        /// <summary>
        /// Земляной кусочек
        /// </summary>
        public static ItemBase PieceDirt { get; private set; }
        /// <summary>
        /// Каменный кусочек
        /// </summary>
        public static ItemBase PieceStone { get; private set; }
        /// <summary>
        /// Батарейка
        /// </summary>
        public static ItemBattery Battery { get; private set; }

        #endregion

        #region Tools - Инструменты

        /// <summary>
        /// Техническая палочка, для отладки
        /// </summary>
        public static ItemStickTechnical StickTechnical { get; private set; }

        /// <summary>
        /// Планшет навигатор
        /// </summary>
        public static ItemNavigator Navigator { get; private set; }


        /// <summary>
        /// Каменный топор
        /// </summary>
        public static ItemAbTool AxeStone { get; private set; }
        /// <summary>
        /// Палка-копалка
        /// </summary>
        public static ItemAbTool DiggingStick { get; private set; }

        /// <summary>
        /// Железный топор
        /// </summary>
        public static ItemAbTool AxeIron { get; private set; }
        /// <summary>
        /// Железная лопата
        /// </summary>
        public static ItemAbTool ShovelIron { get; private set; }
        /// <summary>
        /// Железная кирка
        /// </summary>
        public static ItemAbTool PickaxeIron { get; private set; }

        /// <summary>
        /// Стальной топор
        /// </summary>
        public static ItemAbTool AxeSteel { get; private set; }
        /// <summary>
        /// Стальная лопата
        /// </summary>
        public static ItemAbTool ShovelSteel { get; private set; }
        /// <summary>
        /// Стальная кирка
        /// </summary>
        public static ItemAbTool PickaxeSteel { get; private set; }

        /// <summary>
        /// Красный фирменный топор
        /// </summary>
        public static ItemAbTool AxeRed { get; private set; }
        /// <summary>
        /// Красная фирменная лопата
        /// </summary>
        public static ItemAbTool ShovelRed { get; private set; }
        /// <summary>
        /// Красная фирменная кирка
        /// </summary>
        public static ItemAbTool PickaxeRed { get; private set; }


        #endregion

        #region Cloth - Одежда

        /// <summary>
        /// Галстук
        /// </summary>
        public static ItemCloth Tie { get; private set; }
        /// <summary>
        /// Фирменная рубашка
        /// </summary>
        public static ItemCloth ShirtBranded { get; private set; }
        /// <summary>
        /// Фирменные ботинки
        /// </summary>
        public static ItemCloth BootsBranded { get; private set; }
        /// <summary>
        /// Фирменный рюкзак
        /// </summary>
        public static ItemCloth BackpackBranded { get; private set; }
        /// <summary>
        /// Джинсовые брюки
        /// </summary>
        public static ItemCloth PantsJeans { get; private set; }
        /// <summary>
        /// Фирменный ремень
        /// </summary>
        public static ItemCloth BeltBranded { get; private set; }
        /// <summary>
        /// Кепка тёмная
        /// </summary>
        public static ItemCloth CapDark { get; private set; }

        public static ItemCloth StrawHat { get; private set; }
        public static ItemCloth CamouflageJacket { get; private set; }

        #endregion

        #region Food - Еда

        /// <summary>
        /// Консерва
        /// </summary>
        public static ItemBase CannedFood { get; private set; }

        #endregion

        

        /// <summary>
        /// Объект креативного инвентаря
        /// </summary>
        public static ItemsCreative Creative;

        public static void Initialization()
        {
            // В ядре нет регистрации обязательный предметов, только тут
            // Br - Браконьер, Bu - Бедуин, P - Игрок старт

            // === Одежда
            // - Шапка
            // Cap - Кепка (можно сделать несколько видов, текстур) [P]
            // Keffiyeh - Куфия [Bu]
            // BeretBlack - Чёрный берет [Br]
            // // DiverMask - Маска дайвера
            // StrawHat - Соломенная шляпа, крафт
            // LeatherHat - Кожаная шляпа, крафт

            // - Торс
            // Shirt - Рубашка (1) [P] 3
            // Tunic - Туника (1) [Bu] попробовать сделать вместе с ногами  3
            // CamouflageJacket - Куртка камуфляж (4) [Br] 5
            // JacketOfRags - Куртка из тряпок, крафт (1) 3
            // LeatherJacket - Кожаная куртка, крафт (2) 5

            // - Пояс
            // BrandedBelt - Фирменный ремень (2) [P]
            // TacticalBelt - Ремень тактический (2) [Br]
            // ClothBelt - Пояс тряпичный, крафт (1)
            // LeatherBelt - Кожаный ремень, крафт (2)

            // - Штаны
            // Jeans - Джинсы (4) [P]
            // Shorts - Шорты, крафт* (2) [P]
            // CamouflagePants - Брюки камуфляж (6) [Br]
            // StrawSkirt - Соломенная юбка, крафт (1)
            // LeatherPants - Кожаные штаны, крафт (4)

            // - Обувь
            // BrandedBelt - Фирменный ботинки [P]
            // TacticalBoots - Ботинки тактические [Br]
            // Shale - Сланцы [P, Bu]
            // BastShoes - Лапти, крафт
            // LeatherBoots - Ботинки кожаные, крафт [M]

            // - Руки
            // WristWatch - Наручные часы (Время)
            // SmartWatch - Смарт часы (Координаты и время)
            // ToolDropProtection - Защита от падения инструмента
            // FortuneBracelet - Браслет удачи (выподает дроп)
            // PowerBracelet - Браслет силы (быстре ломает)
            // BraceletSpeed - Браслет скорости (быстре перемещается)
            // BraceletAgility - Браслет ловкости (падение перса)

            // - Шея
            // Tablet - Планшет (Мини карта с координатами)
            // Tie - Галстук 
            // MascotDestroy - Талисман крушить (на части)
            // MascotCarefully - Талисман осторожно (шёлк)
            // MascotSpeed - Талисман скорости (быстре перемещается)

            // - Рюкзак
            // TacticalBackpack - Рюкзак тактический [Br] (35)
            // TouristBackpack - Рюкзак туристический (35)
            // LeatherBackpack - Рюкзак кожаный, крафт (28)
            // ClothBackpack - Рюкзак тряпичный, крафт (21)
            // StrawBackpack - Рюкзак из соломы, крафт (14)

            // - Глаза **
            // Очки, декор
            // Солнечные очки, декор + темнее
            // Очки ночного видения
            // Маска + Акваланг ?!
            // 

            // Blocks
            ItemsReg.RegisterItemClass("Debug", Debug = new ItemBlock(BlocksRegMvk.Debug));
            ItemsReg.RegisterItemClass("Water", Water = new ItemLiquid(BlocksRegMvk.Water, true), _Blocks);
            ItemsReg.RegisterItemClass("Lava", Lava = new ItemLiquid(BlocksRegMvk.Lava, true), _Blocks);
            ItemsReg.RegisterItemClass("Cobblestone", Cobblestone = new ItemBlock(BlocksRegMvk.Cobblestone));
            ItemsReg.RegisterItemClass("Sand", Sand = new ItemBlock(BlocksRegMvk.Sand));
            ItemsReg.RegisterItemClass("Glass", Glass = new ItemBlock(BlocksRegMvk.Glass));
            ItemsReg.RegisterItemClass("Brol", Brol = new ItemBlock(BlocksRegMvk.Brol));
            

            // ItemsForBlock
            ItemsReg.RegisterItemClass("DoorOfPlanks", DoorOfPlanks = new ItemDoor(BlocksRegMvk.DoorOfPlanks), _ItemsForBlock);
            ItemsReg.RegisterItemClass("Rope", Rope = new ItemRope(BlocksRegMvk.Rope), _ItemsForBlock);
            // - вёдра
            ItemsReg.RegisterItemClass("Bucket", Bucket = new ItemBucket(), _ItemsForBlock);
            ItemsReg.RegisterItemClass("BucketWater", BucketWater = new ItemLiquid(BlocksRegMvk.Water, false), _ItemsForBlock);
            ItemsReg.RegisterItemClass("BucketLava", BucketLava = new ItemLiquid(BlocksRegMvk.Lava, false, .25f), _ItemsForBlock);
            // - поджигательные
            ItemsReg.RegisterItemClass("Matches", Matches = new ItemIncendiary(BlocksRegMvk.Fire), _ItemsForBlock);

            ItemsReg.RegisterItemClass("FlowerClover", FlowerClover = new ItemBlock(BlocksRegMvk.Fire), _ItemsForBlock);

            // - саженцы
            ItemsReg.RegisterItemClass("SaplingBirch", SaplingBirch = new ItemBlock(BlocksRegMvk.SaplingBirch), _ItemsForBlock + "/Tree");
            ItemsReg.RegisterItemClass("SaplingConifer", SaplingConifer = new ItemBlock(BlocksRegMvk.SaplingConifer), _ItemsForBlock + "/Tree");
            ItemsReg.RegisterItemClass("SaplingFruit", SaplingFruit = new ItemBlock(BlocksRegMvk.SaplingFruit), _ItemsForBlock + "/Tree");
            ItemsReg.RegisterItemClass("SaplingOak", SaplingOak = new ItemBlock(BlocksRegMvk.SaplingOak), _ItemsForBlock + "/Tree");
            ItemsReg.RegisterItemClass("SaplingDry", SaplingDry = new ItemBlock(BlocksRegMvk.SaplingDry), _ItemsForBlock + "/Tree");
            // - плоды
            ItemsReg.RegisterItemClass("FetusBirch", FetusBirch = new ItemBlock(BlocksRegMvk.FetusBirch), _ItemsForBlock + "/Tree");
            ItemsReg.RegisterItemClass("FetusConifer", FetusConifer = new ItemBlock(BlocksRegMvk.FetusConifer), _ItemsForBlock + "/Tree");
            ItemsReg.RegisterItemClass("FetusFruit", FetusFruit = new ItemBlock(BlocksRegMvk.FetusFruit), _ItemsForBlock + "/Tree");
            ItemsReg.RegisterItemClass("FetusOak", FetusOak = new ItemBlock(BlocksRegMvk.FetusOak), _ItemsForBlock + "/Tree");

            
            // Craft
            ItemsReg.RegisterItemClass("DryGrass", DryGrass = new ItemBase());
            ItemsReg.RegisterItemClass("PieceDirt", PieceDirt = new ItemSpawn());
            ItemsReg.RegisterItemClass("PieceStone", PieceStone = new ItemPiece());
            ItemsReg.RegisterItemClass("Battery", Battery = new ItemBattery(), _Craft);

            // Tools
            ItemsReg.RegisterItemClass("StickTechnical", StickTechnical = new ItemStickTechnical(), _Tools);
            ItemsReg.RegisterItemClass("Navigator", Navigator = new ItemNavigator(), _Tools);

            ItemsReg.RegisterItemClass("AxeStone", AxeStone = new ItemAxeStone(), _Tools);
            ItemsReg.RegisterItemClass("AxeIron", AxeIron = new ItemAxe(), _Tools);
            ItemsReg.RegisterItemClass("AxeSteel", AxeSteel = new ItemAxe(), _Tools);
            ItemsReg.RegisterItemClass("AxeRed", AxeRed = new ItemAxe(), _Tools);

            ItemsReg.RegisterItemClass("DiggingStick", DiggingStick = new ItemShovel(), _Tools);
            ItemsReg.RegisterItemClass("ShovelIron", ShovelIron = new ItemShovel(), _Tools);
            ItemsReg.RegisterItemClass("ShovelSteel", ShovelSteel = new ItemShovel(), _Tools);
            ItemsReg.RegisterItemClass("ShovelRed", ShovelRed = new ItemShovel(), _Tools);

            ItemsReg.RegisterItemClass("PickaxeIron", PickaxeIron = new ItemPickaxe(), _Tools);
            ItemsReg.RegisterItemClass("PickaxeSteel", PickaxeSteel = new ItemPickaxe(), _Tools);
            ItemsReg.RegisterItemClass("PickaxeRed", PickaxeRed = new ItemPickaxe(), _Tools);

            // Cloth
            ItemsReg.RegisterItemClass("PantsJeans", PantsJeans = new ItemCloth(), _Cloth);
            //PantsJeans = ItemsReg.RegisterItemClothClass("PantsJeans");
            ShirtBranded = ItemsReg.RegisterItemClothClass("ShirtBranded");
            BootsBranded = ItemsReg.RegisterItemClothClass("BootsBranded");
            BackpackBranded = ItemsReg.RegisterItemClothClass("BackpackBranded");
            BeltBranded = ItemsReg.RegisterItemClothClass("BeltBranded");
            Tie = ItemsReg.RegisterItemClothClass("Tie");
            CapDark = ItemsReg.RegisterItemClothClass("CapDark");

            StrawHat = ItemsReg.RegisterItemClothClass("StrawHat");
            CamouflageJacket = ItemsReg.RegisterItemClothClass("CamouflageJacket");

            // Food
            ItemsReg.RegisterItemClass("CannedFood", CannedFood = new ItemFood());

            // Объект регистрации и данных креативного инвентаря
            Creative = new ItemsCreative();
        }
    }
}

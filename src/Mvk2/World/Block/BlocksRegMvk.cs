using Mvk2.Util;
using Mvk2.World.Block.List;
using System.IO;
using Vge.Util;
using Vge.World;
using Vge.World.Block;
using Vge.World.Block.List;

namespace Mvk2.World.Block
{
    /// <summary>
    /// Регистрация блоков для Малювеки 2
    /// </summary>
    public sealed class BlocksRegMvk
    {
        public static BlockAir Air { get; private set; }

        public static BlockDebug Debug { get; private set; }

        #region Жидкие блоки

        public static BlockLiquid Water { get; private set; }
        public static BlockLiquid Lava { get; private set; }

        #endregion

        /// <summary>
        /// Огонь
        /// </summary>
        public static BlockFire Fire { get; private set; }

        #region Твёрдые каменные блоки

        /// <summary>
        /// Коренная порода
        /// </summary>
        public static BlockBase Bedrock { get; private set; }
        /// <summary>
        /// Известняк
        /// </summary>
        public static BlockBase Limestone { get; private set; }
        /// <summary>
        /// Камень
        /// </summary>
        public static BlockBase Stone { get; private set; }
        /// <summary>
        /// Булыжника
        /// </summary>
        public static BlockBase Cobblestone { get; private set; }
        /// <summary>
        /// Гранит
        /// </summary>
        public static BlockBase Granite { get; private set; }
        /// <summary>
        /// Керамика
        /// </summary>
        public static BlockBase Terracotta { get; private set; }

        #endregion

        #region Сыпучие блоки

        /// <summary>
        /// Глина
        /// </summary>
        public static BlockBase Clay { get; private set; }
        /// <summary>
        /// Песок
        /// </summary>
        public static BlockBase Sand { get; private set; }
        /// <summary>
        /// Суглинок
        /// </summary>
        public static BlockBase Loam { get; private set; }
        /// <summary>
        /// Чернозём
        /// </summary>
        public static BlockBase Humus { get; private set; }
        /// <summary>
        /// Дёрн
        /// </summary>
        public static BlockBase Turf { get; private set; }
        /// <summary>
        /// Дёрн на суглинке
        /// </summary>
        public static BlockBase TurfLoam { get; private set; }
        /// <summary>
        /// Гравий
        /// </summary>
        public static BlockBase Gravel { get; private set; }

        #endregion

        #region Руды

        /// <summary>
        /// Угольная руда
        /// </summary>
        public static BlockBase OreCoal { get; private set; }
        /// <summary>
        /// Железная руда
        /// </summary>
        public static BlockBase OreIron { get; private set; }
        /// <summary>
        /// Золотая руда
        /// </summary>
        public static BlockBase OreGold { get; private set; }
        /// <summary>
        /// Руда серы
        /// </summary>
        public static BlockBase OreSulfur { get; private set; }
        /// <summary>
        /// Руда алмаза
        /// </summary>
        public static BlockBase OreDiamond { get; private set; }
        /// <summary>
        /// Руда изумруда
        /// </summary>
        public static BlockBase OreEmerald { get; private set; }
        /// <summary>
        /// Руда рубина
        /// </summary>
        public static BlockBase OreRuby { get; private set; }
        /// <summary>
        /// Руда сапфира
        /// </summary>
        public static BlockBase OreSapphire { get; private set; }

        #endregion

        #region Растительность

        /// <summary>
        /// Блок травы
        /// </summary>
        public static BlockBase Grass { get; private set; }
        /// <summary>
        /// Цветок одуванчик
        /// </summary>
        public static BlockBase FlowerDandelion { get; private set; }
        /// <summary>
        /// Цветок клевер белый
        /// </summary>
        public static BlockBase FlowerClover { get; private set; }
        /// <summary>
        /// Блок высокой травы
        /// </summary>
        public static BlockTallGrass TallGrass { get; private set; }
        /// <summary>
        /// Блок пустой травы, эмитация для взаимодействия без прорисовки
        /// </summary>
        public static BlockGrassNull GrassNull { get; private set; }
        /// <summary>
        /// Блок тины
        /// </summary>
        public static BlockBase Tina { get; private set; }

        #endregion

        #region Древесина

        /// <summary>
        /// Блок сухого саженца
        /// </summary>
        public static BlockBase SaplingDry { get; private set; }
        /// <summary>
        /// Блок корня древесины
        /// </summary>
        public static BlockRoot TreeRoot { get; private set; }

        /// <summary>
        /// Блок бревна берёзы
        /// </summary>
        public static BlockTree LogBirch { get; private set; }
        /// <summary>
        /// Блок ветки берёзы
        /// </summary>
        public static BlockBranch BranchBirch { get; private set; }
        /// <summary>
        /// Блок листвы берёзы
        /// </summary>
        public static BlockLeaves LeavesBirch { get; private set; }
        /// <summary>
        /// Блок саженца берёзы
        /// </summary>
        public static BlockTree SaplingBirch { get; private set; }
        /// <summary>
        /// Берёзовый плод, серёжки
        /// </summary>
        public static BlockFetus FetusBirch { get; private set; }

        /// <summary>
        /// Блок бревна дуба
        /// </summary>
        public static BlockTree LogOak { get; private set; }
        /// <summary>
        /// Блок ветки дуба
        /// </summary>
        public static BlockBranch BranchOak { get; private set; }
        /// <summary>
        /// Блок листвы дуба
        /// </summary>
        public static BlockLeaves LeavesOak { get; private set; }
        /// <summary>
        /// Блок саженца дуба
        /// </summary>
        public static BlockTree SaplingOak { get; private set; }
        /// <summary>
        /// Дубовый плод, жёлудь
        /// </summary>
        public static BlockFetus FetusOak { get; private set; }

        /// <summary>
        /// Блок бревна фруктовых
        /// </summary>
        public static BlockTree LogFruit { get; private set; }
        /// <summary>
        /// Блок ветки фруктовых
        /// </summary>
        public static BlockBranch BranchFruit { get; private set; }
        /// <summary>
        /// Блок листвы фруктовых
        /// </summary>
        public static BlockLeaves LeavesFruit { get; private set; }
        /// <summary>
        /// Блок саженца фруктовых
        /// </summary>
        public static BlockTree SaplingFruit { get; private set; }
        /// <summary>
        /// Фруктовый плод, яблоко или апельсин, ещё не решил
        /// </summary>
        public static BlockFetus FetusFruit { get; private set; }

        /// <summary>
        /// Блок бревна хаойных
        /// </summary>
        public static BlockTree LogConifer { get; private set; }
        /// <summary>
        /// Блок ветки хаойных
        /// </summary>
        public static BlockBranch BranchConifer { get; private set; }
        /// <summary>
        /// Блок листвы хаойных
        /// </summary>
        public static BlockLeaves LeavesConifer { get; private set; }
        /// <summary>
        /// Блок саженца хаойных
        /// </summary>
        public static BlockTree SaplingConifer { get; private set; }
        /// <summary>
        /// Хаойный плод, шишка
        /// </summary>
        public static BlockFetus FetusConifer { get; private set; }

        #endregion

        #region Вещи-предметы

        /// <summary>
        /// Дверь из досок
        /// </summary>
        public static BlockDoor DoorOfPlanks { get; private set; }
        /// <summary>
        /// Верёвка
        /// </summary>
        public static BlockRope Rope { get; private set; }

        #endregion

        public static BlockBase Glass { get; private set; }
        public static BlockAlpha GlassRed { get; private set; }
        public static BlockAlpha GlassGreen { get; private set; }
        public static BlockAlpha GlassBlue { get; private set; }
        public static BlockAlpha GlassPurple { get; private set; }
        
        public static BlockBase Brol { get; private set; }
        
        

        public static void Initialization()
        {
            // Регестрируем материалы
            MaterialsMvk materials = new MaterialsMvk();

            // Регистрация обязательных блоков Воздух
            Air = new BlockAir(materials.Air);
            Air.InitAir();
            BlocksReg.Table.Add("Air", Air);

            // Отладочный
            BlocksReg.RegisterBlockClass("Debug", Debug = new BlockDebug(materials.Debug));

            Water = BlocksReg.RegisterBlockClassLiquid("Water", materials.Water, true);
            Lava = BlocksReg.RegisterBlockClassLiquid("Lava", materials.Lava, false);
            BlocksReg.RegisterBlockClass("Fire", Fire = new BlockFire(materials.Fire));

            Bedrock = BlocksReg.RegisterBlockClass("Bedrock", materials.Bedrock);
            Limestone = BlocksReg.RegisterBlockClass("Limestone", materials.Solid);
            Granite = BlocksReg.RegisterBlockClass("Granite", materials.Solid);
            Terracotta = BlocksReg.RegisterBlockClass("Terracotta", materials.Solid);
            Clay = BlocksReg.RegisterBlockClass("Clay", materials.Loose);
            Sand = BlocksReg.RegisterBlockClass("Sand", materials.Loose);
            Loam = BlocksReg.RegisterBlockClass("Loam", materials.Loose);
            Humus = BlocksReg.RegisterBlockClass("Humus", materials.Loose);
            Turf = BlocksReg.RegisterBlockClass("Turf", materials.Loose);
            TurfLoam = BlocksReg.RegisterBlockClass("TurfLoam", materials.Loose);
            Gravel = BlocksReg.RegisterBlockClass("Gravel", materials.Loose);
            OreCoal = BlocksReg.RegisterBlockClass("OreCoal", materials.Ore, "Ore");
            OreIron = BlocksReg.RegisterBlockClass("OreIron", materials.Ore, "Ore");
            OreGold = BlocksReg.RegisterBlockClass("OreGold", materials.Ore, "Ore");
            OreSulfur = BlocksReg.RegisterBlockClass("OreSulfur", materials.Ore, "Ore");
            OreDiamond = BlocksReg.RegisterBlockClass("OreDiamond", materials.Ore, "Ore");
            OreEmerald = BlocksReg.RegisterBlockClass("OreEmerald", materials.Ore, "Ore");
            OreRuby = BlocksReg.RegisterBlockClass("OreRuby", materials.Ore, "Ore");
            OreSapphire = BlocksReg.RegisterBlockClass("OreSapphire", materials.Ore, "Ore");

            BlocksReg.RegisterBlockClass("Grass", Grass = new BlockGrass(materials.Plant));
            BlocksReg.RegisterBlockClass("TallGrass", TallGrass = new BlockTallGrass(materials.Plant));
            BlocksReg.RegisterBlockClass("GrassNull", GrassNull = new BlockGrassNull(materials.Plant));

            Tina = BlocksReg.RegisterBlockClass("Tina", materials.Plant);

            BlocksReg.RegisterBlockClass("FlowerDandelion", FlowerDandelion = new BlockGrass(materials.Plant));
            BlocksReg.RegisterBlockClass("FlowerClover", FlowerClover = new BlockGrass(materials.Plant));

            Stone = BlocksReg.RegisterBlockClass("Stone", materials.Solid);
            Cobblestone= BlocksReg.RegisterBlockClass("Cobblestone", materials.Solid);

            SaplingDry = BlocksReg.RegisterBlockClass("SaplingDry", materials.Plant, "Tree");
            BlocksReg.RegisterBlockClass("TreeRoot", TreeRoot = new BlockRoot(materials.Wood), "Tree");

            BlocksReg.RegisterBlockClass("LogBirch", LogBirch = new BlockTree(materials.Wood, BlockTree.TypeTree.Log, 0), "Tree");
            BlocksReg.RegisterBlockClass("BranchBirch", BranchBirch = new BlockBranch(materials.Branch, BlockTree.TypeTree.Branch, 0), "Tree");
            BlocksReg.RegisterBlockClass("LeavesBirch", LeavesBirch = new BlockLeavesBirch(materials.Leaves), "Tree");
            BlocksReg.RegisterBlockClass("SaplingBirch", SaplingBirch = new BlockTree(materials.Plant, BlockTree.TypeTree.Sapling, 0), "Tree");
            BlocksReg.RegisterBlockClass("FetusBirch", FetusBirch = new BlockFetusBirch(materials.Plant), "Tree");

            BlocksReg.RegisterBlockClass("LogOak", LogOak = new BlockTree(materials.Wood, BlockTree.TypeTree.Log, 1), "Tree");
            BlocksReg.RegisterBlockClass("BranchOak", BranchOak = new BlockBranch(materials.Branch, BlockTree.TypeTree.Branch, 1), "Tree");
            BlocksReg.RegisterBlockClass("LeavesOak", LeavesOak = new BlockLeavesOak(materials.Leaves), "Tree");
            BlocksReg.RegisterBlockClass("SaplingOak", SaplingOak = new BlockTree(materials.Plant, BlockTree.TypeTree.Sapling, 1), "Tree");
            BlocksReg.RegisterBlockClass("FetusOak", FetusOak = new BlockFetusOak(materials.Plant), "Tree");

            BlocksReg.RegisterBlockClass("LogFruit", LogFruit = new BlockTree(materials.Wood, BlockTree.TypeTree.Log, 2), "Tree");
            BlocksReg.RegisterBlockClass("BranchFruit", BranchFruit = new BlockBranch(materials.Branch, BlockTree.TypeTree.Branch, 2), "Tree");
            BlocksReg.RegisterBlockClass("LeavesFruit", LeavesFruit = new BlockLeavesFruit(materials.Leaves), "Tree");
            BlocksReg.RegisterBlockClass("SaplingFruit", SaplingFruit = new BlockTree(materials.Plant, BlockTree.TypeTree.Sapling, 2), "Tree");
            BlocksReg.RegisterBlockClass("FetusFruit", FetusFruit = new BlockFetusFruit(materials.Plant), "Tree");

            BlocksReg.RegisterBlockClass("LogConifer", LogConifer = new BlockTree(materials.Wood, BlockTree.TypeTree.Log, 3), "Tree");
            BlocksReg.RegisterBlockClass("BranchConifer", BranchConifer = new BlockBranch(materials.Branch, BlockTree.TypeTree.Branch, 3), "Tree");
            BlocksReg.RegisterBlockClass("LeavesConifer", LeavesConifer = new BlockLeavesConifer(materials.Leaves), "Tree");
            BlocksReg.RegisterBlockClass("SaplingConifer", SaplingConifer = new BlockTree(materials.Plant, BlockTree.TypeTree.Sapling, 3), "Tree");
            BlocksReg.RegisterBlockClass("FetusConifer", FetusConifer = new BlockFetusConifer(materials.Plant), "Tree");

            Glass = BlocksReg.RegisterBlockClass("Glass", materials.Glass);
            GlassRed = BlocksReg.RegisterBlockClassAlpha("GlassRed", materials.Glass);
            GlassGreen = BlocksReg.RegisterBlockClassAlpha("GlassGreen", materials.Glass);
            GlassBlue = BlocksReg.RegisterBlockClassAlpha("GlassBlue", materials.Glass);
            GlassPurple = BlocksReg.RegisterBlockClassAlpha("GlassPurple", materials.Glass);
            
            
            //Brol = BlocksReg.RegisterBlockClass("Brol", materials.Ore);

            BlocksReg.RegisterBlockClass("Brol", Brol = new BlockBrol(materials.Ore));

            BlocksReg.RegisterBlockClass("DoorOfPlanks", DoorOfPlanks = new BlockDoor(materials.Door));
            BlocksReg.RegisterBlockClass("Rope", Rope = new BlockRope(materials.Rope));
            

            // Регистрация текстуры разрушения блока
            Gi.DestroyBlock.Registration(8, "Blocks" + Path.DirectorySeparatorChar + "Destroy");
            Gi.DestroyBlockSecond.Registration(8, "Blocks" + Path.DirectorySeparatorChar + "DestroySecond");

            return;
            //for (int i = 0; i < 500; i++)
            //{
            //    BlocksReg.RegisterBlockClass("Clay" + i, new BlockUniSolid(70));
            //}
        }
    }
}

using System;
using System.Runtime.CompilerServices;
using Vge.Json;
using Vge.Realms;

namespace Vge.Item.List
{
    /// <summary>
    /// Предмет одежды, либо то что может одеть сущность
    /// </summary>
    public class ItemCloth : ItemBase
    {
        /// <summary>
        /// Ячейки кармана
        /// </summary>
        public byte CellsPocket { get; protected set; }
        /// <summary>
        /// Ячейки рюкзака
        /// </summary>
        public byte CellsBackpack { get; protected set; }
        /// <summary>
        /// Защита, от 0 до 0.8
        /// 0 нет защиты, 0.8 сильно защищает
        /// K = 10
        /// Одежда         Защита Удар 0.5    Удар 2      Удар 3.5    Удар 4.5    Удар 6
        /// Рубашка          0.05 0.48 (−5%)  1.92 (−4%)  3.37 (−4%)  4.34 (−3%)  5.81 (−3%)
        /// Кожаная куртка   0.15 0.43 (−14%) 1.75 (−12%) 3.11 (−11%) 4.03 (−10%) 5.44 (−9%)
        /// Плотная рабочая  0.25 0.38 (−24%) 1.58 (−21%) 2.85 (−19%) 3.72 (−17%) 5.06 (−16%)
        /// Военная куртка   0.35 0.33 (−33%) 1.42 (−29%) 2.59 (−26%) 3.41 (−24%) 4.69 (−22%)
        /// Бронежилет(тело) 0.6  0.21 (−57%) 1.00 (−50%) 1.94 (−44%) 2.64 (−41%) 3.75 (−38%)
        /// </summary>
        public float Protection { get; protected set; } = 0;

        /// <summary>
        /// Имя на что надеть на тело, указываем на какую часть тело может одеваться предмет
        /// </summary>
        public string PutOnBody { get; protected set; }

        /// <summary>
        /// Массив имён слоёв, название слоя одежды из модели
        /// </summary>
        private string[] _nameLayer;

        /// <summary>
        /// Получить имя слоя в конкретном слоте
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public virtual string GetNameLayer(byte slotKey)
        {
            if (_nameLayer.Length == 1 || _slotClothIndex.Length == 1)
            {
                return _nameLayer[0];
            }
            for (int i = 0; i < _slotClothIndex.Length; i++)
            {
                if (_slotClothIndex[i] == slotKey)
                {
                    return _nameLayer[i];
                }
            }
            return _nameLayer[0];
        }

        /// <summary>
        /// Прочесть состояние блока из Json формы
        /// </summary>
        protected override void _ReadStateFromJson(JsonCompound state)
        {
            base._ReadStateFromJson(state);
            if (state.Items != null)
            {
                if (state.IsKey(Cti.PutOnBody) && state.IsKey(Cti.NameLayer))
                {
                    PutOnBody = state.GetString(Cti.PutOnBody);

                    foreach (JsonKeyValue json in state.Items)
                    {
                        if (json.IsKey(Cti.NameLayer))
                        {
                            if (json.IsValue()) _nameLayer = new string[] { json.GetString() };
                            else if (json.IsArray()) _nameLayer = json.GetArray().ToArrayString();
                        }
                    }
                    if (_nameLayer == null || _nameLayer.Length == 0)
                    {
                        throw new Exception(Sr.GetString(Sr.RequiredParameterIsMissingItem, Alias, Cti.NameLayer));
                    }
                }
                else
                {
                    throw new Exception(Sr.GetString(Sr.RequiredParameterIsMissingItem, Alias,
                        Cti.PutOnBody + "," + Cti.NameLayer));
                }

                if (state.IsKey(Cti.CellsBackpack))
                {
                    CellsBackpack = (byte)state.GetInt(Cti.CellsBackpack);
                }
                if (state.IsKey(Cti.CellsPocket))
                {
                    CellsPocket = (byte)state.GetInt(Cti.CellsPocket);
                }
                if (state.IsKey(Cti.Protection))
                {
                    Protection = state.GetFloat(Cti.Protection);
                }
            }
        }

        /// <summary>
        /// Не используемый метод глушилка, для поиска локализации
        /// </summary>
        private void _L()
        {
            L.T("ClothHat");
            L.T("ClothNeck");
            L.T("ClothJacket");
            L.T("ClothBackpack");
            L.T("ClothPants");
            L.T("ClothBelt");
            L.T("ClothShoes");
        }

        /// <summary>
        /// Задать подсказку
        /// </summary>
        public override void SetToolTipLang(string toolTip)
        {
            base.SetToolTipLang(toolTip);
            _toolTip = _toolTip + ChatStyle.Br + "-" + ChatStyle.Br 
                + L.T("Cloth" + PutOnBody) + ChatStyle.Br;

            if (CellsPocket != 0) 
                _toolTip += L.T("CellsPocket") + " " + CellsPocket + ChatStyle.Br;
            if (CellsBackpack != 0) 
                _toolTip += L.T("CellsBackpack") + " " + CellsBackpack + ChatStyle.Br;
            if (Protection != 0) 
                _toolTip += L.T("Protection") + " " + (int)(Protection * 100) + "%" + ChatStyle.Br;

            _toolTip += "{0}";
        }

        /// <summary>
        /// Текст в подсказке для GUI
        /// </summary>
        public override string GetToolTip(ItemStack stack) 
            => string.Format(_toolTip, stack.ToStringDamaged());
    }
}

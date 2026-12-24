using System;
using System.Runtime.CompilerServices;
using Vge.Entity;
using Vge.Entity.Physics;
using Vge.Entity.Player;
using Vge.Entity.Sizes;
using Vge.Util;
using Vge.World;
using Vge.World.Block;
using Vge.World.Block.List;
using WinGL.Util;

namespace Mvk2.Entity
{
    /// <summary>
    /// Наличия блоков в которой находится игрок
    /// </summary>
    public class PresenceBlocksPlayer : PresenceBlocksMvk
    {
        private readonly PlayerBase _player;


        /// <summary>
        /// Ускорение всплытия в жидкости
        /// </summary>
        private readonly float _accelerationAscentInLiquid;
        /// <summary>
        /// Ускорение для погружения в жидкости
        /// </summary>
        private readonly float _accelerationToDiveInLiquid;


        /// <summary>
        /// Ускорение поднятия взбираться 2,35 м/с  (майнкрафт)
        /// </summary>
        private readonly float _accelerationUpClimb;
        /// <summary>
        /// Ускорение спуска взбираться 3,0 (майнкрафт)
        /// </summary> 
        private readonly float _accelerationDownClimb;

        /// <summary>
        /// Ускорение всплытия в жидкости
        /// </summary>
        public override float AccelerationAscentInLiquid
        {
            get { return _accelerationAscentInLiquid * _player.Attributes.GetAgilityVertical(); }
        }
        /// <summary>
        /// Ускорение для погружения в жидкости
        /// </summary>
        public override float AccelerationToDiveInLiquid
        {
            get { return _accelerationToDiveInLiquid * _player.Attributes.GetAgilityVertical(); }
        }

        /// <summary>
        /// Ускорение поднятия взбираться
        /// </summary>
        public override float AccelerationUpClimb
        {
            get { return _accelerationUpClimb * _player.Attributes.GetAgilityVertical(); }
        }

        /// <summary>
        /// Ускорение спуска взбираться
        /// </summary> 
        public override float AccelerationDownClimb
        {
            get { return _accelerationDownClimb * _player.Attributes.GetAgilityVertical(); }
        }

        public PresenceBlocksPlayer(PlayerBase player) : base(player)
        {
            _player = player;

            _accelerationAscentInLiquid = base.AccelerationAscentInLiquid;
            _accelerationToDiveInLiquid = base.AccelerationToDiveInLiquid;
            _accelerationUpClimb = base.AccelerationUpClimb;
            _accelerationDownClimb = base.AccelerationDownClimb;

            return;
        }
    }
}

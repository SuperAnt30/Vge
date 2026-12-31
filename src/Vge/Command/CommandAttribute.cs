using Vge.Entity.Player;
using Vge.Games;
using Vge.Realms;

namespace Vge.Command
{
    /// <summary>
    /// Команда характеристики игроку
    /// </summary>
    public class CommandAttribute : CommandBase
    {
        public CommandAttribute(GameServer server) : base(server)
        {
            Name = "at";
        }

        /// <summary>
        /// Возвращает true, если отправителю данной команды разрешено использовать эту команду
        /// </summary>
        public override string UseCommand(CommandSender sender)
        {
            PlayerServer player = sender.GetPlayer();
            if (player == null)
            {
                return ChatStyle.Red + L.S("CommandsAtNotPlayer");
            }
            string[] commandParams = sender.GetCommandParams();
            if (commandParams.Length == 2)
            {
                string param = commandParams[0].ToLower();
                int level;

                if (int.TryParse(commandParams[1].ToLower(), out level) && 
                    level >= 0 && level <= 100)
                {
                    if (param.Equals("strength") || param.Equals("s"))
                    {
                        // Сила
                        player.Attributes.StrengthSet(player, level);
                        player.GetWorldServer().Tracker.SendToAllMessage(ChatStyle.Yellow
                            + L.S("CommandsAtStrength{0}{1}", player.GetName(), level));
                        return "";
                    }
                    else if (param.Equals("agility") || param.Equals("a"))
                    {
                        // Ловкость
                        player.Attributes.AgilitySet(player, level);
                        player.GetWorldServer().Tracker.SendToAllMessage(ChatStyle.Yellow
                            + L.S("CommandsAtAgility{0}{1}", player.GetName(), level));
                        return "";
                    }
                    else if (param.Equals("intelligence") || param.Equals("i"))
                    {
                        // Интелект
                        player.Attributes.IntelligenceSet(player, level);
                        player.GetWorldServer().Tracker.SendToAllMessage(ChatStyle.Yellow
                            + L.S("CommandsAtIntelligence{0}{1}", player.GetName(), level));
                        return "";
                    }
                    else if (param.Equals("charisma") || param.Equals("c"))
                    {
                        // Интелект
                        player.Attributes.CharismaSet(player, level);
                        player.GetWorldServer().Tracker.SendToAllMessage(ChatStyle.Yellow
                            + L.S("CommandsAtCharisma{0}{1}", player.GetName(), level));
                        return "";
                    }
                    return ChatStyle.Red + L.S("CommandsAtErrorParmaType");
                }
                return ChatStyle.Red + L.S("CommandsAtErrorParmaLevel");
            }
            return ChatStyle.Red + L.S("CommandsAtErrorParmas");
        }
    }
}

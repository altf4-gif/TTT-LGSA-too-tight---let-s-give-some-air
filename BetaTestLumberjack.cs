using System.Collections.Generic;
using UnityEngine;
using Oxide.Core.Plugins;

namespace Oxide.Plugins
{
    [Info("BetaTestLumberjack", "ТвойНик", "1.0.0")]
    [Description("Игрок рубит деревья взглядом (Beta Test)")]
    public class BetaTestLumberjack : RustPlugin
    {
        // Храним список игроков, у которых активен режим
        private HashSet<BasePlayer> activePlayers = new HashSet<BasePlayer>();

        #region Команды

        // Команда для включения режима
        [ChatCommand("startbetatest")]
        private void CmdStartBetaTest(BasePlayer player, string command, string[] args)
        {
            // Разрешаем использовать только админам сервера
            if (player == null || !player.IsAdmin) return;

            if (args.Length < 1)
            {
                SendReply(player, "<color=red>Использование:</color> /startbetatest <ник_игрока>");
                return;
            }

            // Ищем игрока по нику
            BasePlayer target = BasePlayer.Find(args[0]);
            if (target == null)
            {
                SendReply(player, "<color=red>Игрок не найден или не в сети.</color>");
                return;
            }

            // Добавляем в список (если его там еще нет)
            if (activePlayers.Add(target))
            {
                SendReply(player, $"<color=green>✅ Режим BetaTest включен для {target.displayName}!</color>");
                SendReply(target, "<color=yellow>🪓 Режим BetaTest активирован! Смотри на деревья, чтобы рубить их.</color>");
            }
            else
            {
                SendReply(player, "<color=orange>Этот игрок уже в режиме BetaTest.</color>");
            }
        }

        // Команда для выключения режима (на всякий случай)
        [ChatCommand("stopbetatest")]
        private void CmdStopBetaTest(BasePlayer player, string command, string[] args)
        {
            if (player == null || !player.IsAdmin) return;

            if (args.Length < 1) return;

            BasePlayer target = BasePlayer.Find(args[0]);
            if (target != null && activePlayers.Remove(target))
            {
                SendReply(player, $"<color=red>🛑 Режим BetaTest отключен для {target.displayName}.</color>");
                SendReply(target, "<color=red>Режим BetaTest деактивирован.</color>");
            }
        }

        #endregion

        #region Логика (Каждый кадр)

        private void OnTick()
        {
            // Если никого нет в списке, пропускаем, чтобы не грузить сервер
            if (activePlayers.Count == 0) return;

            foreach (BasePlayer player in activePlayers)
            {
                // Проверяем, что игрок в сети и жив
                if (player == null || !player.IsConnected || !player.IsAlive()) continue;

                RaycastHit hit;
                // Пускаем луч из глаз игрока на 15 метров вперед
                if (Physics.Raycast(player.eyes.HeadRay(), out hit, 15f))
                {
                    // Проверяем, является ли объект, на который смотрим, деревом
                    if (hit.GetEntity() is TreeEntity tree)
                    {
                        // Наносим дереву 100 урона каждый тик (рубит почти мгновенно)
                        tree.TakeDamage(new HitInfo
                        {
                            damageTypes = { { DamageType.Generic, 100f } },
                            Initiator = player
                        });
                    }
                }
            }
        }

        #endregion

        #region Очистка

        // Удаляем игрока из списка, если он вышел с сервера
        private void OnPlayerDisconnected(BasePlayer player, string reason)
        {
            activePlayers.Remove(player);
        }

        #endregion
    }
}
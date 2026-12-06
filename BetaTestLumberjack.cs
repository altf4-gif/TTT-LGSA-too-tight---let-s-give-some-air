using System.Collections.Generic;
using UnityEngine;
using Oxide.Core.Plugins;
using Rust;

namespace Oxide.Plugins
{
    [Info("BetaTestLumberjack", "ТвойНик", "1.0.5")]
    [Description("Игрок рубит деревья взглядом + фикс спавна")]
    public class BetaTestLumberjack : RustPlugin
    {
        private HashSet<BasePlayer> activePlayers = new HashSet<BasePlayer>();

        #region Команды

        [ChatCommand("startbetatest")]
        private void CmdStartBetaTest(BasePlayer player, string command, string[] args)
        {
            if (player == null || !player.IsAdmin) return;

            if (args.Length < 1)
            {
                SendReply(player, "<color=red>Использование:</color> /startbetatest <ник_игрока>");
                return;
            }

            BasePlayer target = BasePlayer.Find(args[0]);
            if (target == null)
            {
                SendReply(player, "<color=red>Игрок не найден или не в сети.</color>");
                return;
            }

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

        #region Фикс спавна под землёй

        private void OnPlayerSpawn(BasePlayer player)
        {
            if (player == null) return;

            // Получаем текущую позицию
            Vector3 pos = player.transform.position;
            
            // Проверяем, не под землёй ли игрок
            float terrainHeight = TerrainMeta.HeightMap.GetHeight(pos);
            
            if (pos.y < terrainHeight + 1f)
            {
                // Телепортируем на поверхность + 2 метра
                pos.y = terrainHeight + 2f;
                player.Teleport(pos);
                SendReply(player, "<color=yellow>⚠️ Исправлен спавн под землёй!</color>");
            }
        }

        #endregion

        #region Логика рубки деревьев

        private void OnTick()
        {
            if (activePlayers.Count == 0) return;

            foreach (BasePlayer player in activePlayers)
            {
                if (player == null || !player.IsConnected || !player.IsAlive()) continue;

                RaycastHit hit;
                if (Physics.Raycast(player.eyes.HeadRay(), out hit, 15f))
                {
                    var entity = hit.GetEntity();
                    if (entity is TreeEntity)
                    {
                        var combatEntity = entity as BaseCombatEntity;
                        if (combatEntity != null)
                        {
                            combatEntity.Hurt(100f, DamageType.Generic);
                        }
                    }
                }
            }
        }

        #endregion

        #region Очистка

        private void OnPlayerDisconnected(BasePlayer player, string reason)
        {
            activePlayers.Remove(player);
        }

        #endregion
    }
}
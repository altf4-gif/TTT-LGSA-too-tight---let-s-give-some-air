using System.Collections.Generic;
using UnityEngine;
using Oxide.Core.Plugins;
using Rust;

namespace Oxide.Plugins
{
    [Info("BetaTestLumberjack", "ТвойНик", "1.2.0")]
    [Description("Игрок рубит деревья взглядом + фикс спавна")]
    public class BetaTestLumberjack : RustPlugin
    {
        private HashSet<BasePlayer> activePlayers = new HashSet<BasePlayer>();

        #region Поиск игрока

        private BasePlayer FindPlayer(string nameOrId)
        {
            if (string.IsNullOrEmpty(nameOrId)) return null;

            ulong steamId;
            if (ulong.TryParse(nameOrId, out steamId))
            {
                BasePlayer byId = BasePlayer.FindByID(steamId);
                if (byId != null) return byId;
            }

            return BasePlayer.Find(nameOrId);
        }

        #endregion

        #region Команды

        [ChatCommand("startbetatest")]
        private void CmdStartBetaTest(BasePlayer player, string command, string[] args)
        {
            if (player == null) return;

            if (!player.IsAdmin)
            {
                SendReply(player, "<color=red>❌ Только для админов!</color>");
                return;
            }

            BasePlayer target = args.Length < 1 ? player : FindPlayer(args[0]);

            if (target == null)
            {
                SendReply(player, "<color=red>Игрок не найден.</color>");
                return;
            }

            if (activePlayers.Add(target))
            {
                SendReply(player, $"<color=green>✅ BetaTest включен для {target.displayName}!</color>");
                SendReply(target, "<color=yellow>🪓 Смотри на деревья — они будут рубиться!</color>");
            }
            else
            {
                SendReply(player, "<color=orange>Уже включен.</color>");
            }
        }

        [ChatCommand("stopbetatest")]
        private void CmdStopBetaTest(BasePlayer player, string command, string[] args)
        {
            if (player == null || !player.IsAdmin) return;

            BasePlayer target = args.Length < 1 ? player : FindPlayer(args[0]);

            if (target != null && activePlayers.Remove(target))
            {
                SendReply(player, $"<color=red>🛑 BetaTest отключен для {target.displayName}.</color>");
            }
        }

        #endregion

        #region Фикс спавна

        private void OnPlayerConnected(BasePlayer player)
        {
            if (player == null) return;
            timer.Once(0.5f, () => FixSpawn(player));
        }

        private void OnPlayerSpawn(BasePlayer player)
        {
            if (player == null) return;
            FixSpawn(player);
        }

        private void FixSpawn(BasePlayer player)
        {
            if (player == null || !player.IsConnected) return;

            Vector3 pos = player.transform.position;
            float terrainHeight = TerrainMeta.HeightMap.GetHeight(pos);

            if (pos.y < terrainHeight + 2f)
            {
                pos.y = terrainHeight + 5f;
                player.Teleport(pos);
            }
        }

        #endregion

        #region Рубка деревьев

        private void OnTick()
        {
            if (activePlayers.Count == 0) return;

            foreach (BasePlayer player in activePlayers)
            {
                if (player == null || !player.IsConnected || !player.IsAlive()) continue;

                RaycastHit hit;
                if (Physics.Raycast(player.eyes.HeadRay(), out hit, 20f))
                {
                    // ✅ Работаем с TreeEntity напрямую
                    TreeEntity tree = hit.GetEntity() as TreeEntity;
                    if (tree == null) continue;

                    // Наносим урон напрямую через health
                    tree.health -= 100f;

                    if (tree.health <= 0f)
                    {
                        tree.health = 0f;
                        tree.Kill();
                    }

                    tree.SendNetworkUpdate();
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
using RestoreMonarchy.RespawnProtection.Components;
using Rocket.API;
using Rocket.API.Collections;
using Rocket.Core.Logging;
using Rocket.Core.Plugins;
using Rocket.Core.Utils;
using Rocket.Unturned;
using Rocket.Unturned.Chat;
using Rocket.Unturned.Player;
using SDG.Unturned;
using System;
using System.Linq;
using UnityEngine;
using RocketLogger = Rocket.Core.Logging.Logger; // 👈 ADD THIS

namespace RestoreMonarchy.RespawnProtection
{
    public class RespawnProtectionPlugin : RocketPlugin<RespawnProtectionConfiguration>
    {
        public static RespawnProtectionPlugin Instance { get; private set; }
        public Color MessageColor { get; set; }

        protected override void Load()
        {
            Instance = this;
            MessageColor = UnturnedChat.GetColorFromName(Configuration.Instance.MessageColor, Color.green);

            U.Events.OnPlayerConnected += OnPlayerConnected;
            U.Events.OnPlayerDisconnected += OnPlayerDisconnected;
            DamageTool.damagePlayerRequested += DamagedPlayerRequested;
            PlayerLife.OnSelectingRespawnPoint += OnSelectRespawnPoint;

            RocketLogger.Log($"{Name} {Assembly.GetName().Version.ToString(3)} has been loaded!", ConsoleColor.Yellow);
            RocketLogger.Log("Check out more Unturned plugins at restoremonarchy.com");
        }

        protected override void Unload()
        {
            U.Events.OnPlayerConnected -= OnPlayerConnected;
            U.Events.OnPlayerDisconnected -= OnPlayerDisconnected;
            DamageTool.damagePlayerRequested -= DamagedPlayerRequested;
            PlayerLife.OnSelectingRespawnPoint -= OnSelectRespawnPoint;

            RocketLogger.Log($"{Name} has been unloaded!", ConsoleColor.Yellow);
        }

        public override TranslationList DefaultTranslations =>
#if CHINESE
        new()
        {
            { "SpawnProtectionEnabled", "已为[[b]]{0}[[/b]]秒启用出生点保护。" },
            { "SpawnProtectionDisabledExpired", "你的出生点保护已过期。" },
            { "SpawnProtectionDisabledOnMove", "由于移动距离过远，出生点保护已禁用。" },
            { "SpawnProtectionDisabledOnEquipGun", "由于装备枪支，出生点保护已禁用。" },
            { "SpawnProtectionDisabledOnEquipMelee", "由于装备近战武器，出生点保护已禁用。" },
            { "SpawnProtectionDisabledOnEquipThrowable", "由于装备投掷物，出生点保护已禁用。" },
            { "SpawnProtectionDisabledOnAttack", "由于进行攻击，出生点保护已禁用。" },
            { "SpawnProtectionDisabledWithCommand", "已通过指令禁用出生点保护。" },
            { "PlayerHasProtection", "[[b]]{0}[[/b]] 还有 [[b]]{1}[[/b]] 秒的出生点保护。" },
            { "SpawnProtectionCommandFormat", "你必须指定玩家名称。" },
            { "PlayerNotFound", "未找到玩家。" },
            { "SpawnProtectionCommandDisabled", "已为[[b]]{0}[[/b]]禁用出生点保护。" },
            { "SpawnProtectionCommandEnabled", "已为[[b]]{0}[[/b]]启用出生点保护，持续[[b]]{1}[[/b]]秒。" }
        };
#else
        new()
        {
            { "SpawnProtectionEnabled", "Spawn protection enabled for [[b]]{0}[[/b]] seconds." },
            { "SpawnProtectionDisabledExpired", "Your spawn protection has expired." },
            { "SpawnProtectionDisabledOnMove", "Spawn protection disabled because you moved too far." },
            { "SpawnProtectionDisabledOnEquipGun", "Spawn protection disabled because you equipped a gun." },
            { "SpawnProtectionDisabledOnEquipMelee", "Spawn protection disabled because you equipped a melee weapon." },
            { "SpawnProtectionDisabledOnEquipThrowable", "Spawn protection disabled because you equipped a throwable." },
            { "SpawnProtectionDisabledOnAttack", "Spawn protection disabled because you attacked." },
            { "SpawnProtectionDisabledWithCommand", "Spawn protection disabled by command." },
            { "PlayerHasProtection", "[[b]]{0}[[/b]] has spawn protection for [[b]]{1}[[/b]] more second(s)." },
            { "SpawnProtectionCommandFormat", "You must specify player name." },
            { "PlayerNotFound", "Player not found." },
            { "SpawnProtectionCommandDisabled", "Spawn protection disabled for [[b]]{0}[[/b]]." },
            { "SpawnProtectionCommandEnabled", "Spawn protection enabled for [[b]]{0}[[/b]] for [[b]]{1}[[/b]] seconds." }
        };
#endif

        private void OnPlayerConnected(UnturnedPlayer player)
        {
            RespawnProtectionComponent component = player.Player.gameObject.AddComponent<RespawnProtectionComponent>();
            if (Configuration.Instance.EnableJoinSpawnProtection)
            {
                component.EnableProtection();
                if (Configuration.Instance.SendProtectionEnabledMessage)
                {
                    string duration = Configuration.Instance.ProtectionDuration.ToString("N0");
                    if (Configuration.Instance.ProtectionEnabledMessageDelay > 0)
                    {
                        TaskDispatcher.QueueOnMainThread(() =>
                        {
                            SendMessageToPlayer(player, "SpawnProtectionEnabled", duration);
                        }, Configuration.Instance.ProtectionEnabledMessageDelay);

                    }
                    else
                    {
                        SendMessageToPlayer(player, "SpawnProtectionEnabled", duration);
                    }
                }
            }
        }

        private void OnPlayerDisconnected(UnturnedPlayer player)
        {
            RespawnProtectionComponent component = player.Player.gameObject.GetComponent<RespawnProtectionComponent>();
            if (component != null)
            {
                Destroy(component);
            }
        }

        private void DamagedPlayerRequested(ref DamagePlayerParameters parameters, ref bool shouldAllow)
        {
            Player killer = PlayerTool.getPlayer(parameters.killer);

            if (killer == parameters.player)
            {
                return;
            }

            RespawnProtectionComponent component = parameters.player.gameObject.GetComponent<RespawnProtectionComponent>();
            if (component != null && component.IsProtected)
            {
                if (killer == null)
                {
                    if (Configuration.Instance.ProtectFromPVE)
                    {
                        shouldAllow = false;
                    }
                }
                else
                {
                    // Optimized: Dictionary lookup instead of List.Any() scan
                    bool recentlyNotified = component.LastAttackMessages.TryGetValue(killer, out DateTime lastMessage)
                        && (DateTime.Now - lastMessage) <= TimeSpan.FromSeconds(Configuration.Instance.AttackMessageRate);

                    if (!recentlyNotified)
                    {
                        component.LastAttackMessages[killer] = DateTime.Now;

                        string victimName = parameters.player.channel.owner.playerID.characterName;
                        int remainingSeconds = (int)Math.Ceiling(component.RemainingSeconds);
                        SendMessageToPlayer(UnturnedPlayer.FromPlayer(killer), "PlayerHasProtection", victimName, remainingSeconds);
                    }
                    shouldAllow = false;
                }
            }

            if (killer != null && Configuration.Instance.DisableOnAttack)
            {
                RespawnProtectionComponent killerComponent = killer.gameObject.GetComponent<RespawnProtectionComponent>();
                if (killerComponent != null && killerComponent.IsProtected)
                {
                    killerComponent.DisableProtection();
                    if (Configuration.Instance.SendProtectionDisabledOtherMessage)
                    {
                        SendMessageToPlayer(UnturnedPlayer.FromPlayer(killer), "SpawnProtectionDisabledOnAttack");
                    }
                }
            }
        }

        private void OnSelectRespawnPoint(PlayerLife sender, bool wantsToSpawnAtHome, ref Vector3 position, ref float yaw)
        {
            RespawnProtectionComponent component = sender.gameObject.GetComponent<RespawnProtectionComponent>();
            if (component != null)
            {
                // Only set IsHomeSpawn from here if it's not already set to true by another plugin (e.g. DeathMenu)
                if (!component.IsHomeSpawn)
                {
                    component.IsHomeSpawn = wantsToSpawnAtHome;
                }
            }
        }

        internal void SendMessageToPlayer(IRocketPlayer player, string translationKey, params object[] placeholder)
        {
            if (player == null)
            {
                return;
            }

            string msg = Translate(translationKey, placeholder);
            msg = msg.Replace("[[", "<").Replace("]]", ">");
            if (player is ConsolePlayer)
            {
                RocketLogger.Log(msg);
                return;
            }

            UnturnedPlayer unturnedPlayer = (UnturnedPlayer)player;
            if (unturnedPlayer != null)
            {
                ChatManager.serverSendMessage(msg, MessageColor, null, unturnedPlayer.SteamPlayer(), EChatMode.SAY, Configuration.Instance.MessageIconUrl, true);
            }
        }
    }
}

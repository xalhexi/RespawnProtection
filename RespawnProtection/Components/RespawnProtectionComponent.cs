using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Logger = Rocket.Core.Logging.Logger;

namespace RestoreMonarchy.RespawnProtection.Components
{
    public class RespawnProtectionComponent : MonoBehaviour
    {
        private RespawnProtectionPlugin pluginInstance => RespawnProtectionPlugin.Instance;
        private RespawnProtectionConfiguration configuration => pluginInstance.Configuration.Instance;

        public Player Player { get; private set; }
        public bool IsProtected { get; private set; }
        public bool IsHomeSpawn { get; set; }
        private CSteamID SteamID => Player.channel.owner.playerID.steamID;

        // Optimized: O(1) lookup per attacker instead of O(n) list scan
        public Dictionary<Player, DateTime> LastAttackMessages { get; private set; } = new();

        private Vector3 respawnPosition;
        private float protectionEndTime;

        // Remaining seconds of active protection (0 if not protected)
        public float RemainingSeconds => IsProtected ? Mathf.Max(0f, protectionEndTime - Time.time) : 0f;

        void Awake()
        {
            Player = gameObject.GetComponent<Player>();
        }

        void Start()
        {
            Player.life.onLifeUpdated += OnLifeUpdated;
            Player.equipment.onEquipRequested += OnEquipRequested;
            Player.onPlayerTeleported += OnPlayerTeleported;
        }

        void OnDestroy()
        {
            Player.life.onLifeUpdated -= OnLifeUpdated;
            Player.equipment.onEquipRequested -= OnEquipRequested;
            Player.onPlayerTeleported -= OnPlayerTeleported;
            StopAllCoroutines();
        }

        private void OnPlayerTeleported(Player player, Vector3 point)
        {
            if (!configuration.EnableArenaSpawnProtection)
            {
                return;
            }
            if (!LevelManager.isArenaMode || LevelManager.arenaState != EArenaState.SPAWN)
            {
                return;
            }

            EnableProtection();
            if (configuration.SendProtectionEnabledMessage)
            {
                string duration = configuration.ProtectionDuration.ToString("N0");
                pluginInstance.SendMessageToPlayer(UnturnedPlayer.FromPlayer(Player), "SpawnProtectionEnabled", duration);
            }
        }

        public Coroutine ProtectionCoroutine { get; private set; }
        public Coroutine EffectCoroutine { get; private set; }

        private void OnLifeUpdated(bool isDead)
        {
            if (LevelManager.isArenaMode)
            {
                return;
            }

            if (isDead)
            {
                DisableProtection();
                IsHomeSpawn = false;
            }
            else
            {
                bool wasHomeSpawn = IsHomeSpawn;
                IsHomeSpawn = false;

                if (!configuration.EnableHomeSpawnProtection && wasHomeSpawn)
                {
                    return;
                }

                EnableProtection();
                if (configuration.SendProtectionEnabledMessage)
                {
                    string duration = configuration.ProtectionDuration.ToString("N0");
                    pluginInstance.SendMessageToPlayer(UnturnedPlayer.FromPlayer(Player), "SpawnProtectionEnabled", duration);
                }
            }
        }

        public void EnableProtection()
        {
            if (IsProtected)
            {
                return;
            }

            IsProtected = true;
            respawnPosition = Player.transform.position;
            protectionEndTime = Time.time + configuration.ProtectionDuration;
            ProtectionCoroutine = StartCoroutine(ProtectionTimer());
            EffectCoroutine = StartCoroutine(EffectTimer());
            LastAttackMessages.Clear();
        }

        public void DisableProtection()
        {
            if (!IsProtected)
            {
                return;
            }

            if (ProtectionCoroutine != null)
            {
                StopCoroutine(ProtectionCoroutine);
            }

            if (EffectCoroutine != null)
            {
                StopCoroutine(EffectCoroutine);
            }

            IsProtected = false;
            LastAttackMessages.Clear();
        }

        private IEnumerator ProtectionTimer()
        {
            yield return new WaitForSeconds(configuration.ProtectionDuration);

            if (configuration.SendProtectionDisabledExpiredMessage && Player != null)
            {
                UnturnedPlayer unturnedPlayer = UnturnedPlayer.FromPlayer(Player);
                pluginInstance.SendMessageToPlayer(unturnedPlayer, "SpawnProtectionDisabledExpired");
            }

            DisableProtection();
        }

        private IEnumerator EffectTimer()
        {
            if (configuration.EffectId == 0)
            {
                yield break;
            }

            EffectAsset effectAsset = (EffectAsset)Assets.find(EAssetType.EFFECT, configuration.EffectId);
            if (effectAsset == null)
            {
                Logger.Log($"Effect with ID {configuration.EffectId} not found.", ConsoleColor.Yellow);
                yield break;
            }

            while (IsProtected)
            {
                TriggerEffectParameters parameters = new(effectAsset)
                {
                    position = Player.transform.position
                };
                EffectManager.triggerEffect(parameters);

                yield return new WaitForSeconds(configuration.EffectTriggerRate);
            }
        }

        private float lastCheckTime = 0f;
        void FixedUpdate()
        {
            if (IsProtected && configuration.DisableOnMove)
            {
                // check every 0.25 seconds
                if (Time.time - lastCheckTime >= 0.25f)
                {
                    lastCheckTime = Time.time;

                    if (Vector3.Distance(respawnPosition, Player.transform.position) > configuration.MaxMoveDistance)
                    {
                        DisableProtection();
                        if (configuration.SendProtectionDisabledOtherMessage)
                        {
                            pluginInstance.SendMessageToPlayer(UnturnedPlayer.FromPlayer(Player), "SpawnProtectionDisabledOnMove");
                        }
                    }
                }
            }
        }

        private void OnEquipRequested(PlayerEquipment equipment, ItemJar jar, ItemAsset asset, ref bool shouldAllow)
        {
            // FIX: outer guard was wrongly gating on DisableOnEquipGun, preventing
            // melee/throwable checks from ever running when DisableOnEquipGun was false.
            if (!IsProtected || asset == null)
            {
                return;
            }

            if (configuration.DisableOnEquipGun && asset.type == EItemType.GUN)
            {
                DisableProtection();
                if (configuration.SendProtectionDisabledOtherMessage)
                {
                    pluginInstance.SendMessageToPlayer(UnturnedPlayer.FromPlayer(Player), "SpawnProtectionDisabledOnEquipGun");
                }
            }
            else if (configuration.DisableOnEquipMelee && asset.type == EItemType.MELEE)
            {
                DisableProtection();
                if (configuration.SendProtectionDisabledOtherMessage)
                {
                    pluginInstance.SendMessageToPlayer(UnturnedPlayer.FromPlayer(Player), "SpawnProtectionDisabledOnEquipMelee");
                }
            }
            else if (configuration.DisableOnEquipThrowable && asset.type == EItemType.THROWABLE)
            {
                DisableProtection();
                if (configuration.SendProtectionDisabledOtherMessage)
                {
                    pluginInstance.SendMessageToPlayer(UnturnedPlayer.FromPlayer(Player), "SpawnProtectionDisabledOnEquipThrowable");
                }
            }
        }
    }
}

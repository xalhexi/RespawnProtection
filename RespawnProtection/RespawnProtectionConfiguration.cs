using Rocket.API;
using System.Xml.Serialization;


namespace RestoreMonarchy.RespawnProtection
{
    public class RespawnProtectionConfiguration : IRocketPluginConfiguration
    {
#if CHINESE
    [XmlElement("消息颜色")]
#endif
        public string MessageColor { get; set; } = "yellow";
#if CHINESE
        [XmlElement("消息图标链接")]
#endif
        public string MessageIconUrl { get; set; } = "https://i.imgur.com/Di3NWF0.png";
#if CHINESE
        [XmlElement("保护持续时间")]
#endif
        public float ProtectionDuration { get; set; }
#if CHINESE
        [XmlElement("启用家园出生点保护")]
#endif
        public bool EnableHomeSpawnProtection { get; set; }
#if CHINESE
        [XmlElement("启用加入出生点保护")]
#endif
        public bool EnableJoinSpawnProtection { get; set; }
#if CHINESE
        [XmlElement("启用竞技场出生点保护")]
#endif
        public bool EnableArenaSpawnProtection { get; set; } = true;
#if CHINESE
        [XmlElement("最大移动距离")]
#endif
        public float MaxMoveDistance { get; set; }
#if CHINESE
        [XmlElement("保护PVE")]
#endif
        public bool ProtectFromPVE { get; set; }
#if CHINESE
        [XmlElement("装备枪支时禁用")]
#endif
        public bool DisableOnEquipGun { get; set; }
#if CHINESE
        [XmlElement("装备近战武器时禁用")]
#endif
        public bool DisableOnEquipMelee { get; set; }
#if CHINESE
        [XmlElement("装备投掷物时禁用")]
#endif
        public bool DisableOnEquipThrowable { get; set; }
#if CHINESE
        [XmlElement("攻击时禁用")]
#endif
        public bool DisableOnAttack { get; set; }
#if CHINESE
        [XmlElement("移动时禁用")]
#endif
        public bool DisableOnMove { get; set; }
#if CHINESE
        [XmlElement("效果ID")]
#endif
        public ushort EffectId { get; set; }
#if CHINESE
        [XmlElement("效果触发率")]
#endif
        public float EffectTriggerRate { get; set; }
#if CHINESE
        [XmlElement("攻击消息率")]
#endif
        public float AttackMessageRate { get; set; }
#if CHINESE
        [XmlElement("发送保护启用消息")]
#endif
        public bool SendProtectionEnabledMessage { get; set; } = true;
#if CHINESE
        [XmlElement("保护启用消息延迟")]
#endif
        public float ProtectionEnabledMessageDelay { get; set; } = 0f;
#if CHINESE
        [XmlElement("发送保护禁用到期消息")]
#endif
        public bool SendProtectionDisabledExpiredMessage { get; set; } = true;
#if CHINESE
        [XmlElement("发送保护禁用消息")]
#endif
        public bool SendProtectionDisabledOtherMessage { get; set; } = true;

        public void LoadDefaults()
        {
            MessageColor = "yellow";
            MessageIconUrl = "https://i.imgur.com/Di3NWF0.png";
            ProtectionDuration = 10;
            EnableHomeSpawnProtection = false;
            EnableJoinSpawnProtection = false;
            EnableArenaSpawnProtection = true;
            MaxMoveDistance = 10f;
            ProtectFromPVE = true;
            DisableOnEquipGun = true;
            DisableOnEquipMelee = true;
            DisableOnEquipThrowable = true;
            DisableOnAttack = true;
            DisableOnMove = true;
            EffectId = 132;
            EffectTriggerRate = 0.1f;
            AttackMessageRate = 2f;
            SendProtectionEnabledMessage = true;
            SendProtectionDisabledExpiredMessage = true;
            SendProtectionDisabledOtherMessage = true;
        }
    }
}

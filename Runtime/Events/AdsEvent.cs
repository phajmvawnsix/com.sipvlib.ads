using System;
using SiPVLib.Ads.Configs;

namespace SiPVLib.Ads.Events
{
    [Serializable]
    public class AdsEvent
    {
        public AdsPlatform platform;
        public AdsGroup group;
        public AdsType type;
        public string adsUnitId;
        public AdsEventType eventType;
        
        public AdsEvent(AdsPlatform platform, AdsGroup group, AdsType type, string adsUnitId, AdsEventType eventType)
        {
            this.platform = platform;
            this.group = group;
            this.type = type;
            this.adsUnitId = adsUnitId;
            this.eventType = eventType;
        }
    }
}
using SiPVLib.Ads.Configs;

namespace SiPVLib.Ads.Events
{
    public class AdsEventFailed : AdsEvent
    {
        public int code;
        public string message;
        
        public AdsEventFailed(AdsPlatform platform, AdsGroup group, AdsType type, string adsUnitId, AdsEventType eventType, int code, string message)
        : base(platform, group, type, adsUnitId, eventType)
        {
            this.code = code;
            this.message = message;
        }
    }
}
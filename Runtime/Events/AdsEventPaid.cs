using SiPVLib.Ads.Configs;

namespace SiPVLib.Ads.Events
{
    public class AdsEventPaid : AdsEvent
    {
        public string currency;
        public double value;
        
        public AdsEventPaid(AdsPlatform platform, AdsGroup group, AdsType type, string adsUnitId, AdsEventType eventType, string currency, double value)
        : base(platform, group, type, adsUnitId, eventType)
        {
            this.currency = currency;
            this.value = value;
        }
    }
}
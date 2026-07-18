using SiPVLib.Ads.Configs;
using SiPVLib.Config.Configs;

namespace SiPVLib.Ads.Events
{
    public class AdsEventRewarded : AdsEvent
    {
        public GameItem[] rewards;

        public AdsEventRewarded(AdsPlatform platform, AdsGroup group, AdsType type, string adsUnitId,
            AdsEventType eventType, GameItem[] rewards)
            : base(platform, group, type, adsUnitId, eventType)
        {
            this.rewards = rewards;
        }
    }
}
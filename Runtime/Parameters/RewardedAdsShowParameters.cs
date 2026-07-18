using SiPVLib.Ads.Configs;
using SiPVLib.Ads.Events;
using SiPVLib.Config.Configs;
using UnityEngine.Events;

namespace SiPVLib.Ads.Parameters
{
    public class RewardedAdsShowParameters : AdsShowParameters
    {
        public GameItem[] rewards;
        public UnityAction<AdsEventRewarded> onRewarded;

        public RewardedAdsShowParameters(AdsType type, string adsPlacement, GameItem[] rewards,
            UnityAction<AdsEvent> onDisplayed = null,
            UnityAction<AdsEventFailed> onDisplayFailed = null, UnityAction<AdsEvent> onClose = null,
            UnityAction<AdsEventPaid> onPaid = null, UnityAction<AdsEventRewarded> onRewarded = null)
            : base(type, adsPlacement, onDisplayed, onDisplayFailed, onClose, onPaid)
        {
            this.rewards = rewards;
            this.onRewarded = onRewarded;
        }
    }
}
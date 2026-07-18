using SiPVLib.Ads.Configs;
using SiPVLib.Ads.Events;
using UnityEngine.Events;

namespace SiPVLib.Ads.Parameters
{
    public class AdsShowParameters
    {
        public AdsType type;
        public string adsPlacement;
        public UnityAction<AdsEvent> onDisplayed;
        public UnityAction<AdsEventFailed> onDisplayFailed;
        public UnityAction<AdsEvent> onClose;
        public UnityAction<AdsEventPaid> onPaid;

        public AdsShowParameters(AdsType type, string adsPlacement, UnityAction<AdsEvent> onDisplayed = null,
            UnityAction<AdsEventFailed> onDisplayFailed = null, UnityAction<AdsEvent> onClose = null,
            UnityAction<AdsEventPaid> onPaid = null)
        {
            this.type = type;
            this.adsPlacement = adsPlacement;
            this.onDisplayed = onDisplayed;
            this.onDisplayFailed = onDisplayFailed;
            this.onClose = onClose;
            this.onPaid = onPaid;
        }
    }
}
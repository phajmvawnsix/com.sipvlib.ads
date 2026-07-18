using SiPVLib.Ads.Configs;
using SiPVLib.Ads.Events;
using UnityEngine;
using UnityEngine.Events;

namespace SiPVLib.Ads.Parameters
{
    public class BannerAdsShowParameters : AdsShowParameters
    {
        public TextAnchor anchor;
        public Vector2 position;
        
        public BannerAdsShowParameters(AdsType type, string adsPlacement, TextAnchor anchor, Vector2 position,
            UnityAction<AdsEvent> onDisplayed = null,
            UnityAction<AdsEventFailed> onDisplayFailed = null, UnityAction<AdsEvent> onClose = null,
            UnityAction<AdsEventPaid> onPaid = null) : base(type, adsPlacement, onDisplayed, onDisplayFailed, onClose, onPaid)
        {
            this.anchor = anchor;
            this.position = position;
        }
    }
}
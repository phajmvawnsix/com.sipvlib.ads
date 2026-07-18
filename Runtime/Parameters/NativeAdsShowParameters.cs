using SiPVLib.Ads.Configs;
using SiPVLib.Ads.Events;
using UnityEngine;
using UnityEngine.Events;

namespace SiPVLib.Ads.Parameters
{
    public class NativeAdsShowParameters : BannerAdsShowParameters
    {
        public int width;
        public int height;
        
        public NativeAdsShowParameters(AdsType type, string adsPlacement, TextAnchor anchor, Vector2 position, int width, int height,
            UnityAction<AdsEvent> onDisplayed = null,
            UnityAction<AdsEventFailed> onDisplayFailed = null, UnityAction<AdsEvent> onClose = null,
            UnityAction<AdsEventPaid> onPaid = null) : base(type, adsPlacement, anchor, position, onDisplayed, onDisplayFailed, onClose, onPaid)
        {
            this.width = width;
            this.height = height;
        }
    }
}
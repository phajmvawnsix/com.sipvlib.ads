using SiPVLib.Ads.Events;
using SiPVLib.Ads.Parameters;
using UnityEngine.Events;

namespace SiPVLib.Ads.Platforms
{
    internal static class AdsCallbackWrapper
    {
        public static void ShowAdWithCallbacks(AdsPlatformController controller, IAd ad, AdsShowParameters parameters)
        {
            var adsType = controller.GetAdsTypeFromAd(ad);

            var onDisplayedCallback = new UnityAction(() =>
            {
                var displayedEvent = new AdsEvent(
                    ad.GetPlatform(), ad.GetAdsGroup(), adsType,
                    ad.AdUnitId, AdsEventType.DisplaySuccess
                );
                parameters.onDisplayed?.Invoke(displayedEvent);
                AdsManager.DispatchAdsDisplayed(displayedEvent);
            });

            var onFailedCallback = new UnityAction<string>(error =>
            {
                var failedEvent = new AdsEventFailed(
                    ad.GetPlatform(), ad.GetAdsGroup(), adsType,
                    ad.AdUnitId, AdsEventType.DisplayFail, -1, error
                );
                parameters.onDisplayFailed?.Invoke(failedEvent);
                AdsManager.DispatchAdsDisplayFailed(failedEvent);
            });

            var onClosedCallback = new UnityAction(() =>
            {
                var closeEvent = new AdsEvent(
                    ad.GetPlatform(), ad.GetAdsGroup(), adsType,
                    ad.AdUnitId, AdsEventType.Close
                );
                parameters.onClose?.Invoke(closeEvent);
                AdsManager.DispatchAdsClose(closeEvent);
            });

            var onPaidCallback = new UnityAction<string, double>((currency, value) =>
            {
                var paidEvent = new AdsEventPaid(
                    ad.GetPlatform(), ad.GetAdsGroup(), adsType,
                    ad.AdUnitId, AdsEventType.Paid, currency, value
                );
                parameters.onPaid?.Invoke(paidEvent);
                AdsManager.DispatchAdsPaid(paidEvent);
            });

            if (ad is IRewardedAd rewardedAd && parameters is RewardedAdsShowParameters rewardedParams)
            {
                var onRewardedCallback = new UnityAction<AdsEventRewarded>(rewardedEvent =>
                {
                    rewardedParams.onRewarded?.Invoke(rewardedEvent);
                    AdsManager.DispatchAdsRewarded(rewardedEvent);
                });

                rewardedAd.ShowAd(
                    parameters.adsPlacement,
                    onDisplayedCallback,
                    onRewardedCallback,
                    onFailedCallback,
                    onClosedCallback,
                    onPaidCallback
                );
            }
            else if (ad is IInterstitialAd interstitialAd)
            {
                interstitialAd.ShowAd(
                    parameters.adsPlacement,
                    onDisplayedCallback,
                    onClosedCallback,
                    onFailedCallback,
                    onPaidCallback
                );
            }
            else if (ad is IAppOpenAd appOpenAd)
            {
                appOpenAd.ShowAd(
                    parameters.adsPlacement,
                    onDisplayedCallback,
                    onClosedCallback,
                    onFailedCallback,
                    onPaidCallback
                );
            }
            else if (ad is IBannerAd bannerAd && parameters is BannerAdsShowParameters bannerParams)
            {
                bannerAd.ShowAd(
                    parameters.adsPlacement,
                    bannerParams.anchor,
                    bannerParams.position,
                    onDisplayedCallback,
                    onClosedCallback,
                    onFailedCallback,
                    onPaidCallback
                );
            }
            else if (ad is INativeAd nativeAd && parameters is NativeAdsShowParameters nativeParams)
            {
                nativeAd.ShowAd(
                    parameters.adsPlacement,
                    nativeParams.anchor,
                    nativeParams.position,
                    nativeParams.width / (float)nativeParams.height,
                    onDisplayedCallback,
                    onClosedCallback,
                    onFailedCallback,
                    onPaidCallback
                );
            }
        }
    }
}

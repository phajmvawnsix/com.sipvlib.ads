# SiPV.Ads

Mediation-agnostic facade over 4 ad networks (AdMob, AppLovin MAX, Unity LevelPlay, and a
MAX-backed AppLovin fallback), so gameplay code shows/hides ads through one API
(`AdsManager`) regardless of which network is active, with rate-limiting, unlock-condition
gating, and reward-fraud checks built in.

Depends on `SiPV.Config` (`ConfigManager` supplies `ConfigAdsType`/`ConfigAdsPlatform`
assets), `SiPV.UserData` (`UserDataManager` persists last-watched timestamps and daily
counters used for cooldown/max-amount checks), `SiPV.AntiCheat` (`GameTime` supplies
server-trusted time for cooldown checks instead of the device clock; `IntegrityChecker`
blocks rewarded payout on a compromised device), `SiPV.Event` (`EventManager` broadcasts
every init/load/display/close/reward/paid event), `SiPV.Debugging` (`CustomLog`),
`SiPV.Utilities` (`MonoSingleton<T>`), and `UniTask` for async init/load orchestration.
Real network SDK calls additionally depend on whichever of `GoogleMobileAds`,
`MaxSdk`, and `Unity.Services.LevelPlay` are installed — see **Scripting define symbols**
below.

---

## Scripting define symbols

Each platform's real SDK calls are compiled only when its define is set, so this module
compiles cleanly in a project that hasn't installed every ad SDK — the platform just falls
back to a stub (logs a warning, simulates success) instead of failing to build.

| Define | Set automatically when... | Real SDK used |
|---|---|---|
| `SIPV_ADS_ADMOB` | package `com.google.ads.mobile` is installed | `GoogleMobileAds.Api` |
| `SIPV_ADS_MAX` | package `com.applovin.max.unity` is installed | `MaxSdk` (AppLovin MAX) |
| `SIPV_ADS_LEVELPLAY` | package `com.unity.services.levelplay` is installed | `Unity.Services.LevelPlay` |
| `SIPV_ADS_APPLOVIN` | never — must be added manually in **Player Settings → Scripting Define Symbols** | `MaxSdk` (see below) |

The first three are wired via `versionDefines` in `SiPV.Ads.asmdef`, so they turn on/off
automatically as those packages are added/removed — no manual step needed. `AdsPlatform.AppLovin`
is the exception: AppLovin discontinued its standalone SDK years ago in favor of MAX, so
there's no separate package to auto-detect. If you want that platform active anyway (e.g.
to run it against a different MAX SDK key than `AdsPlatform.Max`), add `SIPV_ADS_APPLOVIN`
by hand once the MAX SDK is installed — its controller reuses `MaxSdk` under the hood.

---

## Quick start

`AdsManager` is a `MonoSingleton<AdsManager>` — it initializes itself automatically on
`Awake()` by reading every `ConfigAdsType` asset from `ConfigManager`, grouping them by
platform, and activating the first platform that initializes successfully (or whichever
platform matches the `_preferredPlatform` inspector field).

```csharp
using SiPVLib.Ads;
using SiPVLib.Ads.Configs;
using SiPVLib.Ads.Parameters;

// Optional — Awake() already does this; call manually only if you need
// to know when init finishes, or to retry after a failure.
await AdsManager.Instance.Init(
    onSuccess: () => CustomLog.Log("Ads ready"),
    onError: err => CustomLog.LogWarning($"Ads init failed: {err}")
);

AdsManager.Instance.ShowInterstitialAd(
    new AdsShowParameters(AdsType.Interstitial, adsPlacement: "level_complete")
);

AdsManager.Instance.ShowRewardedAd(
    new RewardedAdsShowParameters(
        AdsType.Rewarded, adsPlacement: "double_coins", rewards: myRewardItems,
        onRewarded: rewardedEvent => GrantRewards(rewardedEvent.rewards),
        onDisplayFailed: failedEvent => CustomLog.LogWarning(failedEvent.message)
    )
);

AdsManager.Instance.ShowBannerAd(
    new BannerAdsShowParameters(AdsType.Banner, "main_menu", TextAnchor.LowerCenter, Vector2.zero)
);
AdsManager.Instance.HideBannerAd();
```

Every `Show*Ad` call is gated by `AdsManager.IsInitialized`, then by
`AdsPlatformController.CanShowAd` — ad must be loaded (`IsAdReady()`), the ad's
`ConfigAdsType.MaxAmountSettings` cap must not be reached, its `Interval` cooldown must
have elapsed (measured with `GameTime`, not the device clock), and its `UnlockConditions`
must be met. A call that fails any check is silently skipped (logged via `CustomLog`);
if a rewarded ad passes those checks but the device is flagged by
`IntegrityChecker.IsCompromised`, it's refused and `onDisplayFailed`/`Ads.DisplayFailed`
fire instead.

## Configuration

Two `GameConfig` asset types (see [Config module](../Config/README.md)) drive the module:

**`ConfigAdsType`** — one asset per `(Platform, AdsType)` pair:

| Field | Meaning |
|---|---|
| `Platform` | Which network this rule applies to (`AdMob`/`Max`/`UnityAds`/`AppLovin`) |
| `AdsGroup` | `Forced` / `Voluntary` / `Passive` — categorize for analytics/UX gating |
| `AdsType` | `Rewarded` / `Banner` / `Interstitial` / `AppOpen` / `Native` |
| `MaxAmountSettings` | Daily/session cap, enforced via `UserDataManager.ReachedMaxAmount` |
| `Interval` | Cooldown in seconds between shows of this ad type |
| `UnlockConditions` | `GameConditionGroup` — must be met before the ad can show |

**`ConfigAdsPlatform`** — one asset per platform, holding `AppId` and the ad unit ids
(`AdUnitRewarded`/`AdUnitInterstitial`/`AdUnitBanner`/`AdUnitAppOpen`/`AdUnitNative`).

`AdsManager` picks the active platform from whichever `ConfigAdsType` assets exist; a
platform with no `ConfigAdsType` entries is never initialized.

## Events

`AdsManager` dispatches every lifecycle event through `SiPVLib.Event.EventManager`, so any
system (UI, analytics, quests) can observe ad activity without touching `AdsManager`
directly:

| Const | Fired | Payload |
|---|---|---|
| `AdsManager.EventAdsInitialized` | A platform finishes initializing successfully | `AdsEvent` |
| `AdsManager.EventAdsInitializeFailed` | Init fails (no config, or no platform initialized) | `AdsEventFailed` |
| `AdsManager.EventAdsAdLoaded` | An ad unit starts loading / finishes loading | `AdsEvent` (`eventType` = `Load`/`LoadSuccess`) |
| `AdsManager.EventAdsAdLoadFailed` | An ad unit fails to load | `AdsEventFailed` |
| `AdsManager.EventAdsDisplayed` | An ad is shown on screen | `AdsEvent` |
| `AdsManager.EventAdsDisplayFailed` | A show attempt fails (not ready, or integrity-blocked) | `AdsEventFailed` |
| `AdsManager.EventAdsClose` | An ad is dismissed | `AdsEvent` |
| `AdsManager.EventAdsRewarded` | A rewarded ad grants its reward | `AdsEventRewarded` (adds `rewards`) |
| `AdsManager.EventAdsPaid` | Ad revenue/impression-value callback fires | `AdsEventPaid` (adds `currency`, `value`) |

```csharp
using SiPVLib.Event;

EventManager.Add<AdsEventRewarded>(AdsManager.EventAdsRewarded, OnAdRewarded);
void OnAdRewarded(AdsEventRewarded e) { GrantRewards(e.rewards); }

// Or from a MonoBehaviour, with automatic cleanup on OnDestroy:
this.ListenEvent<AdsEventPaid>(AdsManager.EventAdsPaid, OnAdPaid);
```

These events fire in addition to (not instead of) the per-call `AdsShowParameters`
callbacks (`onDisplayed`/`onDisplayFailed`/`onClose`/`onPaid`, and `onRewarded` on
`RewardedAdsShowParameters`) — use the callbacks for placement-specific logic, use
`EventManager` for cross-cutting concerns.

## Known limitations

- **No standalone IronSource platform.** Unity's LevelPlay SDK (`AdsPlatform.UnityAds`)
  replaced both the classic ironSource SDK and the classic Unity Ads SDK — there's nothing
  distinct left for a separate `IronSource` platform to wrap, so it was removed from the
  `AdsPlatform` enum.
- **`AdsPlatform.AppLovin` reuses the MAX SDK, not a discrete AppLovin SDK** — AppLovin
  discontinued its standalone SDK in favor of MAX; see **Scripting define symbols** above.
- **Native ads remain stubs on every platform** — `AdNativeAd*` classes still simulate
  success rather than calling `GoogleMobileAds`/`MaxSdk`/`LevelPlay` native ad APIs, because
  rendering a native ad requires an app-specific view/template (layout, fonts, CTA button)
  that this generic wrapper can't reasonably own. Wire native ads directly against the
  network SDK in your game if you need them.
- **AppOpen ads are emulated via the interstitial format on MAX, AppLovin, and LevelPlay** —
  none of those three SDKs have a dedicated app-open ad type (only AdMob does); this is the
  documented workaround from AppLovin's own integration guide, extended to LevelPlay here
  for consistency.
- **No app-open/interstitial frequency capping beyond `ConfigAdsType.Interval`** — there's
  no session-start suppression window (e.g. "don't show an interstitial in the first N
  seconds after app open") built in; add that in calling code if needed.
- **`IntegrityChecker.IsCompromised` gates rewarded ads only** — interstitial/banner/native/
  app-open ads are not gated, since they carry no payout to protect.
- **Ads auto-reload after being shown** — every real-SDK ad instance calls `LoadAd()` again
  from its network's "ad closed/hidden" callback, so `IsAdReady()` becomes accurate for the
  next call without the caller having to manage reloading manually.

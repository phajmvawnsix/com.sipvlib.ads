# com.sipvlib.ads

Part of [SiPVLib](https://github.com/phajmvawnsix/SiPVLib). A mediation-agnostic facade (`AdsManager`/`AdsPlatformController`) over AdMob, AppLovin MAX, and Unity LevelPlay ad networks, so gameplay code shows/hides ads through one API regardless of which network is active, with config-driven rate-limiting, unlock-condition gating, and reward-fraud checks built in.

## Install

Add to your project's `Packages/manifest.json`:

```json
"com.sipvlib.ads": "https://github.com/phajmvawnsix/com.sipvlib.ads.git",
"com.sipvlib.anticheat": "https://github.com/phajmvawnsix/com.sipvlib.anticheat.git",
"com.sipvlib.config": "https://github.com/phajmvawnsix/com.sipvlib.config.git",
"com.sipvlib.debugging": "https://github.com/phajmvawnsix/com.sipvlib.debugging.git",
"com.sipvlib.event": "https://github.com/phajmvawnsix/com.sipvlib.event.git",
"com.sipvlib.providers": "https://github.com/phajmvawnsix/com.sipvlib.providers.git",
"com.sipvlib.userdata": "https://github.com/phajmvawnsix/com.sipvlib.userdata.git",
"com.sipvlib.utilities": "https://github.com/phajmvawnsix/com.sipvlib.utilities.git",
"com.cysharp.unitask": "https://github.com/Cysharp/UniTask.git?path=src/UniTask/Assets/Plugins/UniTask"
```

UPM does not automatically resolve nested git dependencies — you must add the `com.sipvlib.*` and UniTask entries above yourself alongside this package.

## Ad network SDKs (optional, conditionally compiled)

`SiPV.Ads.asmdef` declares `versionDefines` for each supported network, so this module compiles cleanly even if none of their SDKs are installed — the platform whose SDK is missing just falls back to a stub controller (logs a warning, simulates success) instead of failing the build:

| Define | Set automatically when... | Real SDK used |
|---|---|---|
| `SIPV_ADS_ADMOB` | package `com.google.ads.mobile` is installed | `GoogleMobileAds.Api` |
| `SIPV_ADS_MAX` | package `com.applovin.max.unity` is installed | `MaxSdk` (AppLovin MAX) |
| `SIPV_ADS_LEVELPLAY` | package `com.unity.services.levelplay` is installed | `Unity.Services.LevelPlay` |

Install whichever of those ad SDK packages you actually intend to use; the corresponding define turns on automatically and no manual setup is required. `AdsPlatform.AppLovin` is the exception — it reuses the MAX SDK under the hood and requires `SIPV_ADS_APPLOVIN`, since AppLovin discontinued its standalone SDK in favor of MAX.

Use **SiPV > Providers** (from `com.sipvlib.providers`) to add/remove these packages and toggle `SIPV_ADS_APPLOVIN` instead of editing `manifest.json`/Player Settings by hand.

## No Odin Inspector usage

This module does not use Sirenix/Odin Inspector anywhere in its source — no gating was necessary.

## Documentation
- [Usage guide](USAGE.md) — original module documentation carried over from the SiPVLib monolith

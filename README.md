# GLOBI TEAM — ПОБЕГ ОТ ЦУНАМИ (Unity)

Unity 2022.3 LTS project porting the browser game into a native 3D runner prototype.

## Implemented
- Three-lane 3D runner scene.
- Keyboard, touch swipe and on-screen controls.
- Lane switching, jump and slide.
- Procedurally spawned obstacles and coins.
- Score, speed, game-over and restart.
- Approaching tsunami chase.
- Local best-score and total-coin persistence using PlayerPrefs.

## Not yet ported
The full HTML game features are not all implemented yet: shop, full character/skin collection, quests, achievements, GLOBI PASS, daily rewards, promo codes, friends/chat, clans and extra modes (chase, boss, etc.). This repository is a playable prototype, not a feature-complete recreation.

## Open in Unity
Use Unity 2022.3 LTS. Install Android Build Support with Android SDK & NDK Tools and OpenJDK. Add this repository folder in Unity Hub and open the project.

## Build Android APK
In Unity: File → Build Settings → Android → Switch Platform → Build. Test the resulting APK on a physical Android device before release.

## Build status
No APK is included yet. Unity Editor and Android Build Support were not available in the authoring environment, so the project has not been compiled or device-tested.
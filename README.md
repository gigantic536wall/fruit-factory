# Fruit Factory

**A casual 2D merge puzzle with meta progression for web and mobile browsers, built with Unity 6 (URP 2D) for
Yandex Games.**

**Play in the browser:** https://gigantic536wall.github.io/fruit-factory/ (desktop and mobile)

<p>
  <img src="docs/screenshot-1.jpg" width="260" alt="Factory screen">
  <img src="docs/screenshot-2.jpg" width="260" alt="Level">
</p>

## About the game

Fruits lie on a board. Dragging one fruit onto an identical one merges them into the next fruit of a ten-step chain,
from a cherry and a strawberry up to a watermelon. If a third identical fruit stands next to the pair, it joins the
merge as a bonus. New fruits come from a crate that uses "pity" odds, so the player does not wait forever for the
fruit they need.

Every level is a set of customer orders built from recipes such as juice, jam, smoothie or compote, and it has to be
finished within a limited number of moves. Some levels add pests: worms that crawl over the board and eat fruits,
so the player has to clear them away in time. The first five levels are hand-made tutorials, after them the
difficulty follows a tuned curve, and some levels come as a hard variant with stricter orders.

Between levels the player develops a fruit factory with five stations: the garden, the greenhouse, the juice bar,
the shop and the store. Every station has several states and gives passive bonuses for the next levels. Around the
factory there is a fruit collection, unlockable backgrounds and a daily bonus.

## Platform features

**Saves.** Progress is saved locally and to the Yandex cloud. The two copies are merged on start and migrated to the
current save version, so progress survives switching devices and game updates.

**Ads.** A rewarded video gives extra moves when a level is almost lost, or multiplies the level reward.
Interstitials follow a frequency policy with cooldowns and are never shown during play.

**Pause, sound and quality.** The game pauses when the platform asks for it, for an ad or a hidden tab. Music, sound
effects and vibration can be switched in the settings, and there are quality presets for phones and computers.

**Localization.** Russian and English, picked from the platform language.

## Architecture

| Layer | Assembly | Responsibility |
|---|---|---|
| Core | `FruitFactory.Core` | Tick runner, tweening, pooling, seeded random, storage and platform interfaces |
| Gameplay | `FruitFactory.Gameplay` | Pure game logic: board model, commands, merge rules, orders, economy, factory, saves |
| UI | `FruitFactory.UI` | Screens, popups, HUD, tutorial, localization |
| Platform | `FruitFactory.Platform` | Platform simulation for the editor |
| App | `FruitFactory.App` | Composition root (`GameBootstrap`) with an explicit initialization order |

**Model and view are separate.** The board is a plain C# model that changes only through commands: merge, move,
swap, spawn, deliver, open crate and eat. Views display the state and play animations, but never make game decisions.
This keeps the rules testable without a scene.

**Data-driven design.** Fruits, recipes, stations, levels, the economy, ads and audio are ScriptableObject configs,
so the balance can be tuned without code changes.

**Deterministic randomness.** The crate and level generation use `SeededRandom`, so every level can be reproduced
exactly in tests and in the balance simulator.

**Platform behind an interface.** Game code only knows `IPlatformService`. The Yandex adapter registers itself at
startup, and in the editor a simulated platform is used, so ads and saves work without the SDK. Moving to another
web portal (CrazyGames, Poki, GameDistribution) means writing one new adapter class.

**Smooth in the browser.** The project has its own light tween and tick systems with pooling, so there are no GC
spikes in WebGL. Assembly definitions keep the layer boundaries, and a test checks that they are not broken.

## Testing and tooling

**193 tests** in 26 files (EditMode and PlayMode): board invariants, every command, merge and crate rules, orders,
level generation, saves and save migration, the ads policy, localization, the tutorial and the balance.

Editor tools: a Balance Simulator window to tune the economy and the difficulty curve without manual playtesting,
a Data Validator that checks every config before a build, and a one-click WebGL build (`Tools > Build WebGL
(Release)`) that checks the size budget and file names and prepares a zip for the Yandex Games console.

The `Tools` folder has Python scripts for the asset pipeline that need only the standard library: placeholder sprite
and sound generators and two helpers that clean transparency and trim imported artwork.

## Tech stack

Unity 6 (6000.6) · C# · URP 2D · WebGL · uGUI and TextMesh Pro · Unity Test Framework · Python (asset tools) ·
Yandex Games SDK through PluginYG2

## Running the project

Open the folder in Unity 6000.6 (Unity Hub, Add project from disk), open `Assets/_Project/Scenes/Main.unity` and press
Play. The platform is simulated in the editor, so ads and saves work without the Yandex SDK. To build for the web,
use `Tools > Build WebGL (Release)`; the result is written to `Builds/WebGL-Release`.

## Credits

Fonts: Rubik and Nunito (SIL Open Font License 1.1).
Yandex Games integration: [PluginYG2](https://github.com/JustPlay-Max/Unity-PluginYG-2) (CC0).

## License

© 2026 gigantic536wall. The source code is published for review; all rights reserved. Third-party fonts and the
plugin keep their own licences.

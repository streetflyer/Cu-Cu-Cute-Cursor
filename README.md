# Cu-Cu-Cute-Cursor

A fan-made 3D sticker desktop buddy app for **Windows 10 & 11** and **macOS** + a real-time **WebGL2** interactive web playground.

- **Live Web Playground & Download:** [thethingcursor.pages.dev](https://thethingcursor.pages.dev)
- **Inspired by the Original:** [Cat Cursor](https://www.catcursor.space/) by **Bitan Paul** ([@bitan_builds](https://x.com/bitan_builds)) — the public build and website intentionally exclude the classic Cat so you can support the original creator (+ 25+ adorable animals across Windows, Mac & Linux).
- **Author:** Made with ♥ by [@0xbobaa](https://x.com/0xbobaa) · [Ko-fi](https://ko-fi.com/boba5000)

---

## Characters

| Character | Highlights |
| --- | --- |
| **Usagi • Link** *(Default in Public)* | Master Sword & Hylian Shield, left-click sword slash, one-click **Dark Link** (red eyes) alternate skin |
| **Chiikawa** | Timid waddle with flailing arms & classic panic/crying faces |
| **Hachiware** | Energetic trot, wagging blue tail & sparkle eyes |
| **Usagi** | Springy bunny bound, streaming ears, `u-una-na-ya-ha` idle dance + real voice |
| **Nyaoha** | Agile 4-legged grass kitten with 360° draped leaf capelet & glossy pink eyes |
| **Rowlet** | Round owl orb, unfolding emerald wings in flight & 180° head swivel |
| **Pikachu** | Pika steps & bouncing Poké Ball dance |
| **Momonga** | Fluffy 6-bone tail, `iya yada yada` wiggle + voice, startled, peace signs & cry |
| **Shin-chan** | Continuous scroll-wheel somersaults, Hip Dance, hero pose & wave |
| **Ciko** | Cool lilac cat in a red bow tie: walks tall, stalks on all fours, waves a paw & cheers |
| **Iora** | Girl in a pearly bunny raincoat: giggles, sneaks up and says boo, has bright ideas, huddles by your cursor after dark & flees strong smells |
| **Rera** | Young witch who loves making things: follows you on a flying broom, casts spells, turns into a raven, draws, crafts, knits & keeps a scrapbook, and squeals at bugs. Your pointer becomes a pencil while Rera is chosen |
| **Ditto (Metamon)** | Pokopia jelly that transforms into any checked buddy while keeping Ditto's `• ‿ •` face |

---

## Key Features

- **Full Monitor Refresh Rate:** Live OpenGL 3.3 skinning, smooth spring-driven head/tail physics, pose blending, and die-cut sticker outlines synced to DWM.
- **Customise Tab:** Give Ciko, Iora and Rera a new costume, hairstyle, eyes, eyebrows, eyelashes, nose and mouth, resize each part of the face, and recolour them. Every other buddy can be recoloured. Each look is remembered per buddy, with one click back to the original.
- **Pointers:** A red laser dot, a little pencil or the normal arrow. Rera brings the pencil along by default; pick another buddy and your own choice is back. Windows' normal pointer always returns when the app closes, even if it is killed.
- **Low-Lag Mode (`Shading` toggle):** Enabled by default (`ON`) for soft cel-shading and floor shadows. Turn `Shading` **OFF** in Behaviour or the tray menu to skip shadow/blur passes and cut GPU load dramatically while keeping crisp outlines and full refresh rate.
- **Reliable `Ctrl+Alt+M` Hotkey:** Instant hide/summon toggle with automatic zero-hook fallback when other apps (such as NVIDIA Overlay or Discord) claim the global shortcut.
- **Options for Text:** In the `Options` tab, let a character jump away when there is text underneath (it notices, is a little surprised and jumps to a clear spot once the cursor rests), or turn see-through at the opacity you choose. Both are off by default, and either way it follows the cursor at once.
- **Taking Turns:** In the `Options` tab, let the app change the character by itself, every 1 to 120 minutes. Off by default.
- **Interactive Toys & Voices:** Yarn ball (pick up & throw), wind-up mouse, butterfly, cardboard box, and cushion; auto-mutes and hides during full-screen games/video.
- **100% Offline & Private:** Zero telemetry, zero network requests, never records keystrokes. Only when one of the text options is on, the app looks at small parts of the screen in memory for the *pattern* of text; it never recognises letters and never saves or sends any of it.
- **Settings Migration:** Stored in `%APPDATA%\Cu-Cu-Cute-Cursor\settings.ini` (auto-migrates from earlier `TheThingCursor` / `MeowCursor` / `MeowCursorGreen` folders).

---

## On a Mac

The same buddies, moods, toys, sounds and settings, as a menu bar app. There is one zip for Apple silicon (M1 and later) and one for Intel.

1. Unzip it and move **Cu-Cu-Cute-Cursor** into Applications.
2. Open it. macOS stops it the first time, because the app is not registered with Apple.
3. Go to System Settings > Privacy & Security, scroll down to Security and choose **Open Anyway**. This is only needed once.

- Hide and summon with `Ctrl+Option+M`. Quit from the icon in the menu bar.
- The two text options need the Screen Recording permission; macOS asks when you turn one on. Nothing else needs a permission.
- The pencil and the laser dot use a private part of macOS. Should a future version drop it, the normal pointer simply stays.
- A Mac doesn't tell other apps when it is busy, so the loading move only shows in the Poses tab.
- Settings are in `~/Library/Application Support/Cu-Cu-Cute-Cursor/settings.ini`.

Build it on a Mac with the .NET 10 SDK: `mac/build.sh`. The `Mac` workflow does the same on GitHub, tries the app on real macOS desktops with a scripted mouse, and leaves the zips and pictures in a draft release.

---

## Build & Test (Windows)

Pure C# 5 on **.NET Framework 4.8** — compiles directly with Windows' built-in `csc.exe` (zero SDKs or NuGet packages required):

```powershell
# Build dist\Cu-Cu-Cute-Cursor.exe (13 buddies)
.\build.ps1

# Run automated test suite (behaviour, 100 Hz smoothness, all 13 buddies, Ditto transforms, Shading)
.\build.ps1 -Test

# Build helper tools (Tools.exe, LiveCheck.exe)
.\build.ps1 -Tools
```

---

## Project Structure

| Path | Description |
| --- | --- |
| `src/Brain.cs` | Autonomous behaviour state machine (pure logic, no Windows API calls) |
| `src/Motion.cs` | Continuous pose blending, stride matching, spring head/tail physics |
| `src/Live.cs` | OpenGL 3.3 sticker renderer, `Shading` ON/OFF shaders, raycast 3D Ditto face |
| `src/Overlay.cs` | Click-through layered desktop windows, Raw Input, DWM frame loop, `Ctrl+Alt+M` |
| `src/MainWindow.xaml` / `.cs` | WPF settings UI, character/Ditto picker, Shading switch & credits |
| `src/Look.cs`, `src/LookPage.cs` | Looks: which costume, hair and face parts a buddy wears, and the Customise tab |
| `src/Program.cs`, `src/Settings.cs` | Single-instance launcher, tray menu, `PUBLIC_RELEASE` config & INI persistence |
| `src/Reading.cs` | Finds where text is on the screen (pattern only, no letters) and keeps a coarse map of it |
| `src/Toys.cs`, `src/Voice.cs`, `src/Fx.cs`, `src/Pointer.cs` | Toys, embedded audio playback, particle effects & the red laser and pencil pointers |
| `src/Words.cs` | Names and descriptions shared by both settings windows |
| `mac/` | The Mac version: compiles the shared files from `src/` with its own window, drawing, sound and pointer code (.NET 10, Avalonia, SkiaSharp) |
| `web/` | Zero-dependency static WebGL2 Bento showcase (deploy directly to Cloudflare Pages) |
| `art/ciko/` | Ciko, built with plain Node and no Blender: shape (`model.mjs`), movements (`poses.mjs`), and costumes, hair and face choices (`wardrobe.mjs`). Run `node art/ciko/build.mjs` |
| `art/iora/`, `art/kit/` | Iora, built the same way (`node art/iora/build.mjs`), and the tools the two share, including the face parts (`kit/face.mjs`) and the wardrobe format (`kit/look.mjs`) |
| `art/rera/` | Rera, built with the same tools (`node art/rera/build.mjs`): shape, things and raven (`model.mjs`, `props.mjs`), bones (`rig.mjs`), movements (`poses.mjs`), costumes and hair (`wardrobe.mjs`) |
| `art/` | Blender `.blend` models & Python build/export scripts |
| `assets/` | Compressed `CAT3` 3D models (`*3d.bin`), sound banks (`voice.bin`, `momonga-iyada.wav`) & Usagi • Link icon (`app.ico`) |
| `tests/` | Automated C# tests (`Tests.cs`, `Tools.cs`, `LiveCheck.cs`) & Python model checks (`check_*.py`) |

---

## Web Playground (`web/`)

A self-contained static site porting the exact `CAT3` shader & motion engine to **WebGL2** (zero external JS libraries):

```powershell
# Preview locally
python -m http.server 8765 --directory web
```

Edit `web/config.js` to set `downloadUrl` (e.g., `TheThingCursor-Windows.zip`) and `coffeeUrl`, then deploy `web/` directly to Cloudflare Pages.

---

## Notice

This is a non-commercial fan-made project kept in a **private repository**. Please support the original creator of Cat Cursor at [catcursor.space](https://www.catcursor.space/).

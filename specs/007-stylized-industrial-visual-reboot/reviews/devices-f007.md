# F007 device record (T601)

Recorded by the parent orchestrator (Opus) on 2026-11-29. Owner input: the phone is a Google Pixel 11 Pro with Android 17; no tablet is available (OD7-9, owner 2026-11-27). Every value below was read from the device through `adb -s 192.168.2.181:46769` (WiFi debugging; the port changes whenever wireless debugging restarts) under the `emulator` lease (owner `f007-b4-parent`), with no emulator attached.

## Identity

| Field | Value | Source |
|---|---|---|
| Model | Pixel 11 Pro (`grizzly`) | `getprop ro.product.model`, `ro.product.device` |
| SoC | Google Tensor G6 (board platform `malibu`) | `getprop ro.soc.manufacturer`, `ro.soc.model`, `ro.board.platform` |
| CPU ABI | `arm64-v8a` | `getprop ro.product.cpu.abi` |
| GPU | Imagination PowerVR C-Series CXTP-48-1536 MC1, driver 25.3@6908880, Vulkan 1.4.317 | `dumpsys SurfaceFlinger` (RenderEngine Vulkan/Graphite device), `cmd gpu vkjson` |
| EGL/GLES | `ro.hardware.egl=powervr`, `persist.graphics.egl=angle`, `ro.opengles.version=196610` (GLES 3.2): app GLES contexts run on ANGLE over Vulkan | `getprop` |
| Android | 17 (SDK 37), build `CD1A.260905.001.B1`, security patch 2026-09-01 | `getprop ro.build.version.*`, `ro.build.id` |
| Fingerprint | `google/grizzly/grizzly:17/CD1A.260905.001.B1/16238327:user/release-keys` | `getprop ro.build.fingerprint` |

## Display

| Field | Value | Source |
|---|---|---|
| Current resolution | 1080 × 2410 (display mode 2, the default `mDefaultModeId=2`) | `wm size`, `dumpsys display` |
| Native resolution | 1280 × 2856 (mode 1); the device currently runs at the 1080p setting | `dumpsys display` |
| Density | 420 dpi current (`wm density`); `ro.sf.lcd_density` 480 | `wm density`, `getprop` |
| Refresh-rate modes | 120 Hz (modes 1, 2), 60 Hz render-rate modes (3, 4, `FLAG_ARR_RENDER_RATE`), 30 Hz low-power modes; throttler minima 1, 10, 24, 30, 60, 120 Hz; peak 120 Hz | `dumpsys display`, `dumpsys SurfaceFlinger` |
| Render frame rate at read time | 60 Hz | `dumpsys display` (`renderFrameRate`) |

## Texture compression

| Format | Supported | Source |
|---|---|---|
| ASTC LDR | **yes**: Vulkan `textureCompressionASTC_LDR = 1`, and the app's GLES 3.2 context lists `GL_KHR_texture_compression_astc_ldr` | `cmd gpu vkjson`; Unity player log (see "Dev APK launch") |
| ASTC HDR | no (Vulkan `textureCompressionASTC_HDR = 0`) | `cmd gpu vkjson` |
| ETC2 | yes (Vulkan `textureCompressionETC2 = 1`) | `cmd gpu vkjson` |
| BC | no | `cmd gpu vkjson` |

SurfaceFlinger's own RenderEngine is Vulkan (Graphite), so its dump lists no GL extensions. ANGLE exposes ASTC LDR to GLES when the Vulkan device supports it.

## Device state at read time (not a measurement run)

| Field | Value |
|---|---|
| Thermal status | 0 (none); skin ≈ 32.8 °C |
| Battery | 19 %, not charging (AC and USB not powered) |
| Battery saver | **on** (`settings get global low_power` = 1) |
| Brightness | 10 / 255, adaptive brightness on |
| Game Mode | not set for the app (no per-app Game Mode override recorded) |

The R16 device protocol (PERF-7) needs battery saver off, a fixed refresh rate, a recorded charging state and brightness, and a cool-down start for every measurement run. T604 and T614 record these values per run; the state above only documents the device as connected for T601.

## Dev APK launch

Leases `unity,emulator` (owner `f007-b4-parent`), released afterwards.

- **Build.** `main` at `9f9ab331`, worktree `w/b3`: `Unity.exe -batchmode -quit -projectPath . -executeMethod IdleFactory.Editor.PlatformBuildCommands.BuildAndroidArm64DevelopmentGles3 -noProfilerAutoconnect -buildOutput test-results/android/t601/IdleFactory-main-dev-noautoconnect-gles3.apk`. The result is a Development, IL2CPP, ARM64 build with OpenGL ES 3 as the only graphics API, profiler autoconnect off (`[PlatformBuild] ... profiler autoconnect False`), 46,768,774 B, exit 0. The build's settings noise in `ProjectSettings.asset` and the URP global settings asset was restored with `git checkout`. The GLES3 variant is the only build entry point with `-noProfilerAutoconnect`; it also keeps the Pixel and emulator runs on the same graphics API.
- **Install and start.** `adb -s 192.168.2.181:46769 install -r -g`, then a launcher intent (`monkey -p com.DefaultCompany.idlefactorygame -c android.intent.category.LAUNCHER 1`). The activity is `com.idlefactory.player.IdleFactoryGameActivity`.
- **Result: PASS.** The player log shows `Build type 'Development'`, the renderer `ANGLE (Imagination Technologies, Vulkan 1.4.317 (PowerVR C-Series CXTP-48-1536 MC1 ...))`, `OpenGL ES 3.2 (ANGLE 2.1 ...)`, and `GL_KHR_texture_compression_astc_ldr` in the extension list. `SetGameState isLoading: false ... label: 0` (the playable-shell gate of `android-emulator-journey.ps1`) followed 2.55 s after the process's first log line (15:58:38.678 → 15:58:41.228). This is a single unmeasured launch, not a cold-load measurement: T604 and T614 own those. The screen shows the F006 look with the first-build hint, no error state.
- **Evidence.** [`devices-f007/launch-logcat-excerpt.txt`](devices-f007/launch-logcat-excerpt.txt) (filtered Unity log lines) and [`devices-f007/pixel-launch-main-9f9ab331.png`](devices-f007/pixel-launch-main-9f9ab331.png) (`adb exec-out screencap`, 1080 × 2410).

## Notes for T604 and T614

- Pass `-s <ip>:<port>` (or `-Serial`) on every adb and journey call; read the current port from the phone before each run, because it changes when wireless debugging restarts. A Unity CLI run that ends with "Killing ADB server" drops the connection: run `adb connect` again.
- The phone is on WiFi debugging, so it is not charged over USB during runs unless the owner attaches a charger. At read time battery saver was on at 19 %. The device protocol requires battery saver off; a run that cannot meet a protocol item records it as a deviation.
- GLES runs on ANGLE over Vulkan on this device. Frame timings therefore include ANGLE's translation cost; record this with every Pixel number.

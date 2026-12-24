# Environment check

Checked on 2026-12-24 at the start of Phase 0. Repeat it when something stops working.

## Cloud sandbox

| Fact | Result |
|---|---|
| Machine | 4 cores, 15 GB memory, 61 GB free disk, no GPU, Ubuntu 24.04. Measured |
| .NET | Microsoft's download hosts are blocked. `apt-get install dotnet-sdk-10.0` gives 10.0.116. A small test project passed |
| Blender | `pip install bpy` gives 5.3.1 on Python 3.13. It rendered a frame with no screen and exported a GLB |
| NuGet, PyPI, npm | Reachable |
| Unity and Google Android hosts | Blocked. No Unity work in the cloud with this setup |

## Mac

Checked by the Mac thread on 2026-12-24.

| Fact | Result |
|---|---|
| Machine | M2, 8 GB memory, 34 GB free disk. Room for one Unity Editor at a time |
| Unity 6000.7.1f1 | Project compiles with no errors and both tests pass. The Mac app runs at 60 fps |
| Android Build Support | Works, with NDK r27c and OpenJDK 17 |
| Mac Build Support | Works. Mono players only, no IL2CPP player seen |
| Unity licence | Works, with one "access token unavailable" warning in the logs |
| Unity command line tool | 1.4.0 |
| Blender | 5.3.1 |
| Phone over adb | The Fold answers. The signed APK installs and runs |

## Unity 6000.7 facts from the manual

- C# 9 with the Roslyn compiler. Init-only setters, covariant returns and module initialisers are not supported.
- `AndroidApplication.currentFoldingFeatures`, `onFoldingFeaturesUpdated` and `onConfigurationChanged` cover folding. No native plugin is needed to start.
- In Android's compatibility mode a fold can force a restart that loses state. Keep the activity resizeable.
- Surface Cache Global Illumination is new and stays off on the phone until it has been measured.

## GitHub

- Standard GitHub-hosted runners are free for public repositories. Larger runners are billed, so do not use them.

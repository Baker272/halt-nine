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

Seen by folder name only on 2026-12-24. Nothing was launched. W10 fills in the rest from the Mac.

| Fact | Result |
|---|---|
| Unity 6000.7.1f1 | Installed. It is the only Editor in the Hub folder |
| Android Build Support | Installed, with SDK, NDK, OpenJDK and IL2CPP folders |
| Mac Build Support | Installed, Mono players only. No IL2CPP player seen |
| Unity licence | Not checked |
| Unity command line tool | Not checked |
| Blender version | Not checked |
| Free disk | Not checked |

## Unity 6000.7 facts from the manual

- C# 9 with the Roslyn compiler. Init-only setters, covariant returns and module initialisers are not supported.
- `AndroidApplication.currentFoldingFeatures`, `onFoldingFeaturesUpdated` and `onConfigurationChanged` cover folding. No native plugin is needed to start.
- In Android's compatibility mode a fold can force a restart that loses state. Keep the activity resizeable.
- Surface Cache Global Illumination is new and stays off on the phone until it has been measured.

## GitHub

- Standard GitHub-hosted runners are free for public repositories. Larger runners are billed, so do not use them.

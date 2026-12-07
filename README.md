<div align="center">

   ![Logo](assets/DollyManagerLogo.png)
    <h1>Dolly Manager</h1>
    <p> A Dolly Manager for VRChat</p>
</div>


<div align="center">

[Key Features](#key-features) •
[Downloads](#downloads) •
[Pre-requisites](#pre-requisites) •
[How To Use](#how-to-use) •
[Support](#support) •
[Other Projects](#other-projects) •
[License](#license)

</div>

<br>
<br>

<div align="center">

  ![Dolly Manager Example](assets/DM-Example.gif)

</div>
 


## Key Features

<ul style="font-size: 16px;">
  <li>🏷️ <strong>Labeling</strong> - Tag & rename your dollies so they are searchable and easily identifiable.</li>
  <li>📽️ <strong>3D Preview</strong> - View your dollies in 3D before you load them into VRChat.</li>
  <li>👍 <strong>Non-Invasive</strong> - Manage your dollies with ease without worrying about modifying the original files.</li>
  <li>🪶 <strong>Lightweight</strong> - Dolly Manager is a lightweight application that doesn't require any additional dependencies.</li>
  <li>📶 <strong>OSC Enabled</strong> - Uses OSC Query for easy integration and support. Load dollies with a single click.</li>
  <li>👀 <strong>Monitoring</strong> - Dolly Manager automatic watches and ingests new dollies as they are created.</li>
  <li>📦 <strong>Sharing</strong> - Share dolly content by copying the file directly to your clipboard. </li>
</ul>

## Pre-Requisites

- [VRChat](https://vrchat.com/home/download) - Dolly Manager is designed to work with VRChat.
- OSC Must be enabled in your VRChat settings. You can do this by going to the VRChat settings and enabling the "Enable OSC" option.
- The published packages are self-contained: no .NET runtime needs to be installed.

## Downloads

Every [release](https://github.com/devnullIsaac/VRCDollyManager/releases) ships:

| File | Platform | What it is |
|---|---|---|
| `VRCDollyManager.exe` | Windows 10/11 x64 | Single-file, self-contained executable (no installer, no .NET runtime needed) |
| `vrcdollymanager.flatpak` | Linux x86_64 | Flatpak bundle, self-contained, sandboxed |
| `*.sha512` | — | SHA-512 checksum for the file next to it |

## Installation

### Windows

1. Download [`VRCDollyManager.exe`](https://github.com/devnullIsaac/VRCDollyManager/releases/latest/download/VRCDollyManager.exe)
   and [`VRCDollyManager.exe.sha512`](https://github.com/devnullIsaac/VRCDollyManager/releases/latest/download/VRCDollyManager.exe.sha512).
2. Verify the checksum:
   ```powershell
   certutil -hashfile VRCDollyManager.exe SHA512
   ```
   The printed hash must match the contents of `VRCDollyManager.exe.sha512`.
3. Run `VRCDollyManager.exe`. The binary is unsigned, so SmartScreen may warn
   on first launch — choose "More info" → "Run anyway".

### Linux

Install the Flatpak — it bundles the app, the .NET runtime, and WebKitGTK, and
declares its (minimal) permissions itself:

```bash
flatpak install --user ./vrcdollymanager.flatpak
flatpak run io.github.devnullIsaac.VRCDollyManager
```

Download [`vrcdollymanager.flatpak`](https://github.com/devnullIsaac/VRCDollyManager/releases/latest/download/vrcdollymanager.flatpak)
and [`vrcdollymanager.flatpak.sha512`](https://github.com/devnullIsaac/VRCDollyManager/releases/latest/download/vrcdollymanager.flatpak.sha512)
first, and verify with `sha512sum -c vrcdollymanager.flatpak.sha512`.

VRChat on Linux runs under Steam Play (Proton), so the app automatically finds
VRChat's `Documents/VRChat` folder inside the Steam compatibility prefix
(native Steam *and* the Steam Flatpak are both detected) — no setup needed.

Notes for Linux:

- **Wayland** is fully supported (the UI renders via an offscreen WebKitGTK
  surface composited by Avalonia).
- **Global hotkeys** use the X11 `XGrabKey` mechanism, so they work for
  X11/XWayland windows (VRChat included). Wayland-native global grabs are not
  possible by protocol design.
- The sandbox only sees VRChat's own prefix folder — see
  [the permission table](#linux--flatpak-sandboxed-package) and the
  `flatpak override` recipe there for extra Steam libraries.
- Building and running a self-built binary from source is documented under
  [Building from Source](#building-from-source); a bare binary needs
  `webkit2gtk-4.1` on the system, e.g. `sudo pacman -S webkit2gtk-4.1` on
  Arch, `libwebkit2gtk-4.1-0` on Debian.

## Building from Source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

The Flatpak build pins its own .NET SDK (module in the manifest) and
`build-flatpak.sh` checks that your host SDK matches it, because the offline
NuGet feed is produced by the host SDK and the two must agree on the
apphost/runtime pack versions. Bump both together when updating .NET.

### Linux — Flatpak (sandboxed package)

The Flatpak is the recommended Linux distribution format: the app runs in a
Flatpak sandbox with the **bare minimum permissions**:

| Permission | Why |
|---|---|
| `socket=wayland`, `socket=x11`, `device=dri` | Show the window (Avalonia on Wayland; WebKitGTK renders through X11 internally) |
| `share=network` | OSC/OSCQuery on localhost + mDNS discovery of the VRChat client |
| `filesystem=~/.steam/steam/steamapps/compatdata/438100/pfx/drive_c/users/steamuser/Documents/VRChat:rw` | VRChat's `CameraPaths` and this app's database, in the native Steam Proton prefix (VRChat's AppID is 438100) |
| `filesystem=~/.local/share/Steam/steamapps/compatdata/438100/pfx/drive_c/users/steamuser/Documents/VRChat:rw` | The same folder by its resolved path: `~/.steam/steam` is a symlink to the real Steam root |
| `filesystem=~/.var/app/com.valvesoftware.Steam/config/.local/share/Steam/steamapps/compatdata/438100/pfx/drive_c/users/steamuser/Documents/VRChat:rw` | The same folder when Steam itself is the Steam Flatpak |
| `filesystem=~/.var/app/com.valvesoftware.Steam/data/Steam/steamapps/compatdata/438100/pfx/drive_c/users/steamuser/Documents/VRChat:rw` | The same folder when Steam itself is the Steam Flatpak |
| `filesystem=xdg-documents/VRChat:rw` | Prefixes whose `Documents` is a symlink to the host Documents, and non-Proton installs |

Nothing else is accessible: no general home-directory, download, or config
access, and **not** the rest of `steamapps/compatdata` — only VRChat's own
prefix folder, not other games' prefixes.

If VRChat is installed on an extra Steam library (the app finds it through
`libraryfolders.vdf`), grant that one path to the sandbox as well:

```bash
flatpak override --user --filesystem=/path/to/library/steamapps/compatdata/438100/pfx/drive_c/users/steamuser/Documents/VRChat:rw \
    io.github.devnullIsaac.VRCDollyManager
```

Prerequisites: `flatpak`, `flatpak-builder`, flathub remote.

```bash
flatpak remote-add --if-not-exists flathub https://dl.flathub.org/repo/flathub.flatpakrepo

cd packaging/flatpak
./build-flatpak.sh --install      # builds and installs for your user

flatpak run io.github.devnullIsaac.VRCDollyManager
```

Caching: repeated builds re-download nothing. The offline NuGet feed
(`./nuget-packages`, incremental) and the flatpak-builder cache
(`./.flatpak-builder`, holding the .NET SDK tarball download and compiled
modules) are all reused; pass `--no-cache` to force a full rebuild. CI
mirrors this with NuGet and flatpak-builder/runtime caches.

The bundle is exported to `packaging/flatpak/repo`; to install it on another
machine:

```bash
flatpak remote-add --if-not-exists --user vdm-repo /path/to/repo   # directory repo
flatpak install --user vdm-repo io.github.devnullIsaac.VRCDollyManager
```

### Windows executable

From a Windows machine (PowerShell):

```powershell
./packaging/windows/build-windows.ps1                 # self-contained single-file exe + SHA-512 checksum
./packaging/windows/build-windows.ps1 -SelfContained:$false   # framework-dependent
./packaging/windows/build-windows.ps1 -ReadyToRun     # faster startup
```

Output lands in `publish/win-x64/VRCDollyManager.exe` with a
`VRCDollyManager.exe.sha512` checksum file.


## How To Use

### General Use

1. Open the Dolly Manager application.
2. Search and select the dolly you want to manage.
3. Click the `Edit` Button to rename or export the selected dolly.
4. Click the `Preview` tab to view the selected dolly in 3D.
5. Click the `Tags` tag to add or remove tags from the dolly.
6. Click the `Load` button to load the selected dolly into VRChat.
   - If you want to load the dolly relative to your current position, click the `Relative` button.
   - Note: Loading a will only be available if OSC is enabled and connected. 

### Exporting
1. Select the dolly you want to export.
2. Click the 'Edit' button.
3. Click the 'Copy To Clipboard' button.
4. Share the copied file with your friends or paste it somewhere else.

### Importing
1. Drag and drop the dolly file into the Dolly Manager window.
2. The dolly will be automatically ingested and added to the list.
3. If the dolly is already in the list, it will be updated with the new information.


### OSC Addresses
The following are OSC address that are supported for controlling the Dolly Manager from your avatar.

 Address       | Type    | Descripton                   |
 |---------------|---------|------------------------------|
| VDM_Delay_Inc | Boolean | Increases Delay              |
| VDM_Delay_Dec | Boolean | Decreases Delay              |
| VDM_Play      | Boolean | Plays Currently Loaded Dolly | 
| VDM_Stop      | Boolean | Stops Currently Loaded Dolly | 

Additionally, a pre-made version of the avatar menu can be purchased [here]()


## Contact & Support

For additional support, please consider joining my discord server [here](https://duinrahaic.booth.pm/items/6930308).

[![Ko-fi](https://img.shields.io/badge/Ko--fi-F16061?style=flat-square&logo=ko-fi&logoColor=white)](https://ko-fi.com/Duinrahaic)
[![X](https://img.shields.io/badge/X-000000?style=flat-square&logo=x&logoColor=white)](https://x.com/Duinrahaic)
[![Bluesky](https://img.shields.io/badge/Bluesky-00A0DC?style=flat-square&logo=bluesky&logoColor=white)](https://bsky.app/profile/duinrahaic.app)
[![GitHub](https://img.shields.io/badge/GitHub-181717?style=flat-square&logo=github&logoColor=white)](https://github.com/Duinrahaic)

## Other Projects
- [Fit OSC](https://github.com/Duinrahaic/FitOSC) -  An Avatar Treadmill Controller for VRChat
- [VRCPictureToClipboard](https://github.com/Duinrahaic/VRCPictureToClipboard) - A tool to copy the latest picture from VRChat to your clipboard.



## License

Dolly Manager is licensed under the MIT License. Modify and distribute as needed.

# libhbluetooth

A library to use Bluetooth Classic features.<br />
Part of the cross-platform work for the [bluetuith](https://github.com/darkhz/bluetuith) project.

This is alpha-grade software.

## Funding

This project is funded through [NGI Zero Core](https://nlnet.nl/core), a fund established by [NLnet](https://nlnet.nl) with financial support from the European Commission's [Next Generation Internet](https://ngi.eu) program. Learn more at the [NLnet project page](https://nlnet.nl/project/bluetuith).

[<img src="https://nlnet.nl/logo/banner.png" alt="NLnet foundation logo" width="20%" />](https://nlnet.nl)
[<img src="https://nlnet.nl/image/logos/NGI0_tag.svg" alt="NGI Zero Logo" width="20%" />](https://nlnet.nl/core)

# Features

The available features per-platform are [listed here](https://github.com/bluetuith-org/bluetooth-classic?tab=readme-ov-file#feature-matrix).

# Requirements

## Windows

- Windows 10 19041 or later.
- Administrator access for certain Registry-related APIs.

> [!Note]
> These builds are currently not signed, which means while launching this within an application,
> Microsoft SmartScreen warnings may pop up. Press "Run anyway" to run the application, and/or
> add an exclusion for both the application, 'libhbluetooth.dll' to Windows Defender and relaunch the application.

### Download and Installation

All downloads can be found within the 'Releases' page of the repository.
Select a download with the "win-" prefix and the appropriate CPU architecture.

- Download the zip archive to a known path and extract it.
- Dynamically load the library within an application.

## MacOS

- Preferably Ventura or later (The library was tested on Sequoia).

> [!CAUTION]
> Do not attempt to execute this within an application as root.
> This library only requires the **Bluetooth** and **Full Disk Access** permissions.

> [!NOTE]
> These builds are ad-hoc signed within the CI, which means additional steps must be done
> before executing the application, which is described in the next section.

### Download and Installation

All downloads can be found within the 'Releases' page of the repository.
Select a download with the "osx-" prefix and the appropriate CPU architecture.

- Download the zip archive to a known path and extract it to a folder.
- Execute the following commands, which removes the 'com.apple.quarantine' bit from the file, and code-signs it,
  so that it can be loaded:

  ```sh
  xattr -dr com.apple.quarantine /<path/to/downloaded/library>/libhbluetooth.dylib
  codesign --force -s - /<path/to/downloaded/library>/libhbluetooth.dylib
  ```

- Dynamically load the library within an application, If required, code-sign the application before running it.

# Documentation

This library provides APIs to access Bluetooth Classic features in a cross-platform manner,
by wrapping platform-specific APIs.

In addition to the features supported above, it also implements an event-based system (via callbacks),
which can be used to monitor adapter/device changes, Object Push transfers and so on.

C header files are yet to be provided.
However, there are bindings for Go, [provided here](https://github.com/bluetuith-org/bluetooth-classic), with documentation
and sample usages of this library.

# Additional Information

- The 'libffi' builds are built from source and statically linked with no changes.
  The builds are [published here](https://github.com/bluetuith-org/libffi).

# Credits

These repositories were invaluable during the development of the library.<br />
Please star these repositories individually, and possibly submit contributions to them.<br />

- For very extensive Bluetooth related functionality, wrappers and documentation: [32feet](https://github.com/inthehand/32feet).<br />

- For very good PBAP and MAP support: [MyPhone](https://github.com/BestOwl/MyPhone).<br />

- For native adapter related functionalities: [Nefarius' Bluetooth Utilities](https://github.com/nefarius/Nefarius.Utilities.Bluetooth).

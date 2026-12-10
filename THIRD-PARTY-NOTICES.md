# Third-Party Notices

This application executes the extracted HoneyGain image on devices without
superuser access through **proot**, a user-space implementation of `chroot`.
The following third-party components are bundled as native libraries of the
application, under `HoneyGainGatherer/Platforms/proot/arm64-v8a`.

| Component | Version | Licence | Source |
|-----------|---------|---------|--------|
| proot (Termux build) | 5.1.107.104 | GPL-2.0-or-later | https://github.com/termux/proot |
| proot loader (Termux build) | 5.1.107.104 | GPL-2.0-or-later | https://github.com/termux/proot |
| talloc | 2.5.0 | LGPL-3.0-or-later | https://talloc.samba.org/ |
| libandroid-shmem | 0.7 | Apache-2.0 | https://github.com/termux/libandroid-shmem |

## Bundled files

| File | Component |
|------|-----------|
| `libproot.so` | proot |
| `libprootloader.so` | proot loader |
| `libtalloc.so` | talloc |
| `libandroid-shmem.so` | libandroid-shmem |

## Modifications

The `DT_NEEDED` entry of `libproot.so` and the `DT_SONAME` entry of
`libtalloc.so` were changed from `libtalloc.so.2` to `libtalloc.so`, so that the
library is packaged and loaded under a file name that the Android build system
treats as a native library. The change substitutes an equal-length name in the
dynamic string table and does not alter any behaviour.

## Licence sources

The full text of the GNU GPL version 3 or later is provided in the repository
`LICENSE` file. Copies of the proot, talloc, and libandroid-shmem licences are
available from their respective sources listed above.
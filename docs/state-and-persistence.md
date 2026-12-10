# State and persistence

The application stores state below the Android private files directory:

```text
files/
├── gatherer-settings.json
├── current-image
├── images/
│   └── linux-<architecture>-<digest>/rootfs/
├── logs/
│   └── gatherer.log*
└── proot-tmp/
```

Settings are atomically replaced through a temporary JSON file. Images are immutable per manifest digest during a run and are retained one at a time after a successful update. The pointer is written after extraction and launch preparation. Logs are append-oriented and rotated by the logger. Runtime progress is process memory only and is cleared when the service stops.

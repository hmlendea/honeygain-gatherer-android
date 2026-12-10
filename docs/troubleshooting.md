# Troubleshooting

| Symptom | Likely cause | Resolution |
|---|---|---|
| The service does not start | Required device name, orchestrator URL, or API key is missing. | Complete Settings and save before enabling the gatherer. |
| The image is unsupported | Device architecture is not mapped to `arm64`, `arm`, or `amd64`. | Use a supported Android ABI/device. |
| Extraction stops with a safety error | Layer exceeds byte, entry, path, or compression limits. | Inspect the image and configured limits; do not disable bounds without review. |
| The process repeatedly restarts | The child process exits or fails during the 20-second startup window. | Inspect the raw activity log and verify image/runtime compatibility. |
| The gatherer stops in the background | Android battery optimisation restricts the service. | Request the exemption and confirm the system reports it as exempt. |
| No recent log is shown | The log file is absent, empty, unreadable, or has been cleared. | Start a run and refresh the main screen. |
| Release CI cannot build | The Android workload or target SDK is unavailable on the runner. | Use the project workflow and install the required .NET/Android prerequisites. |

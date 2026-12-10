# Integrations

| Integration | Direction | Purpose | Required |
|---|---|---|---|
| Docker Registry HTTP API v2 | Outbound | Anonymous token, manifest resolution, and layer downloads. | Yes |
| HoneyGain gatherers orchestrator | Outbound | Assigns account credentials to the configured device name. | Yes |
| HoneyGain program in the image | Child process | Runs the gathered account workload. | Yes |
| Android system services | Local platform | Foreground service, boot/update events, notifications, battery optimisation, and network DNS. | Yes |

Registry requests use HTTPS and bearer authentication after the anonymous token request. The orchestrator request uses a bearer API key and a client identifier. The application does not implement a public HTTP server or controller API.

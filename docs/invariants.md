# Invariants

- The core project does not reference Android APIs.
- Only one continuous gatherer run is active per application process.
- The active image is selected by the `current-image` pointer when it resolves.
- A new image is extracted into its own digest-labelled directory before older images are removed.
- Archive destinations must remain inside the image runtime root.
- Extraction observes maximum total bytes, maximum entries per layer, and a maximum compression ratio.
- The expected entry point is `app/honeygain` under the extracted root.
- The process receives account values in the documented argument order and environment variable names.
- Cancellation stops waiting, retries, and the foreground service without treating cancellation as an error.
- The gathering intent is persisted and is changed only by the owner's toggle; a failure, a retry, or an automatic start never changes it.
- While gathering is enabled, a failed or stopped run is retried continuously until gathering succeeds or the owner disables it.
- A fresh account is retrieved from the orchestrator on every attempt, so a retry never reuses the account of a previous attempt.
- Settings files use camelCase keys and tolerate missing keys by applying defaults.
- Logging failure does not interrupt the gatherer.
- Credentials and API keys must not be persisted in logs.

# User operations

## Configure

The Settings activity loads persisted settings, validates them on save, and writes the JSON file. Device identity and orchestrator access are required before the service can run.

## Start and stop

The main activity sends explicit start or stop actions to the foreground service. Start checks required settings; stop cancels the service token and clears in-memory progress.

## Observe

The main screen shows idle or running state, battery optimisation state, and recent log summaries. Tapping a log row opens the complete raw record. The clear-log action removes current and rotated log files.

## Automatic start

`BootReceiver` handles boot and package-replaced broadcasts. It starts the service only when automatic start is enabled and settings are complete.

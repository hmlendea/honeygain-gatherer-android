# User operations

## Configure

The Settings activity loads persisted settings, validates them on save, and writes the JSON file. Device identity and orchestrator access are required before the service can run.

## Start and stop

The main activity sends explicit start or stop actions to the foreground service. Start records the owner's gathering intent in the settings and checks the required credentials; stop records the cleared intent and cancels the service token. The gathering toggle always reflects the persisted intent and is never changed by the service, a failure, or a retry, so it can only be turned on or off by the owner.

## Recover

When gathering is enabled and the image stops or reaches any state in which gathering does not take place, the service retries continuously until gathering resumes or the owner turns the toggle off. The retry interval is configured in the settings.

## Observe

The main screen shows idle or running state, battery optimisation state, and recent log summaries. Tapping a log row opens the complete raw record. The clear-log action removes current and rotated log files.

## Automatic start

`BootReceiver` handles boot and package-replaced broadcasts. It starts the service only when automatic start is enabled, gathering is enabled by the owner, and settings are complete. Automatic start resumes gathering that the owner keeps enabled; it never enables or disables gathering on its own.

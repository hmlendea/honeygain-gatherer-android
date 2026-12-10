# Logging

## Framework and destination

`AndroidGathererRuntime` configures `NuciLogger` with info-level minimum logging, file output, tolerated write failures, and `logs/gatherer.log` as the destination. Up to seven retained log files are configured by the runtime.

## Operations and fields

Operations include account retrieval, image resolution, image download, image execution, image retention, and general gatherer activity. Structured fields include repository, tag, platform, digest, layer number/count, byte count, exit code, retry interval, removed image count, and device name.

## User-facing view

The main activity reads recent non-empty lines, displays a summary, and opens the complete raw record when a row is tapped. Clearing the log removes the current and rotated files. Progress is also published in memory through `GathererProgressState` for the current process.

## Sensitive data

The orchestrator API key and account password must not be logged. The account e-mail and device name are used in structured account-retrieval records by the current implementation; changes to logging must preserve the privacy policy and avoid adding passwords or tokens.

## Failure semantics

A log write is configured to be tolerated. Logging failure must not terminate downloading, extraction, or process supervision.

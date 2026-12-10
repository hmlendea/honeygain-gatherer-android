# Privacy and Personal Data

This document describes how HoneyGain Gatherer handles personal data. The application is self-hosted on the owner's own device, and its purpose is to run the official HoneyGain program, so the personal data that it handles is the data that the HoneyGain account and the program require.

## 📑 Table of Contents

- [What This Document Covers](#what-this-document-covers)
- [Self-Hosted Deployments](#self-hosted-deployments)
- [Data We Handle](#data-we-handle)
  - [Data Provided to the Application](#data-provided-to-the-application)
  - [Data Generated or Collected by the Application](#data-generated-or-collected-by-the-application)
  - [Data Received from Integrations](#data-received-from-integrations)
- [Processing and Use](#processing-and-use)
- [Storage, Retention, and Deletion](#storage-retention-and-deletion)
- [External Processing and Integrations](#external-processing-and-integrations)
- [User Controls and Requests](#user-controls-and-requests)
- [International Transfers](#international-transfers)
- [Data Protection and Security](#data-protection-and-security)
- [Document Changes](#document-changes)
- [Contact](#contact)

## 🔎 What This Document Covers

This document describes how HoneyGain Gatherer at [https://github.com/hmlendea/honeygain-gatherer-android](https://github.com/hmlendea/honeygain-gatherer-android) manages personal data. It covers the application conduct and verified integrations described below. Where the software is self-hosted, the instance operator may have separate responsibilities described below.

## 🏠 Self-Hosted Deployments

This document covers the application as it runs on a device that the owner controls. The owner of the device is the operator of the instance, and controls its configuration, its local storage, its logs, and its access controls.

The application does not send data to the maintainers of this repository. It contacts the Docker registry to download the image, and the image then contacts HoneyGain with the account details that the owner entered. There is no telemetry, no crash reporting, no update check, and no analytics, and no such process exists to deactivate.

## 📥 Data We Handle

### Data Provided to the Application

- The HoneyGain e-mail address, the HoneyGain password, and the device name, which the owner enters in the Settings screen and which the application passes to the extracted program.
- The retry interval and the automatic-start preference, which tune the behaviour of the application.

### Data Generated or Collected by the Application

- The resolved image digest and the extracted image files.
- A local activity log that records the download steps, the selected execution mode, the exit code of the program, and the output that the program prints. The log never records the e-mail address, the password, or the device name.

### Data Received from Integrations

- Image manifests and image layers from the Docker registry, which are not personal data.
- Whatever the extracted program receives from HoneyGain while it runs, which the application forwards but does not inspect or persist beyond the activity log.

## 🧭 Processing and Use

The application processes the data described above for these verified functions:
- Account registration by the extracted program — e-mail address, password, and device name
- Image resolution and extraction — image digest and image layers
- Diagnostics for the owner — activity log lines
- Scheduling of retries and automatic starts — retry interval and automatic-start preference

## 🗄️ Storage, Retention, and Deletion

The settings, including the e-mail address, the password, and the device name, are stored in `gatherer-settings.json` in the private `files` directory of the application. The downloaded images and their extracted files are stored in `images/` in the same directory, and the activity log is stored in `logs/gatherer.log`. These files persist until the owner changes them or clears the application data. The owner controls deletion, because clearing the application data or uninstalling the application removes every file.

## 🔗 External Processing and Integrations

The application has built-in transfers to the services below. It has no other external transfer.

| Service or integration | Purpose | Data involved | Configuration or documentation |
|-----------------------|---------|---------------|-------------------------------|
| Docker registry (`registry-1.docker.io`, `auth.docker.io`) | Resolving and downloading the image | The public address of the device, as for any download | Fixed in the application settings |
| HoneyGain, through the extracted program | Operating the HoneyGain account | The account details that the owner entered, and the traffic that the program produces | Configured by the owner in the Settings screen |

## ⚙️ User Controls and Requests

The following documented controls or request procedures are available:
- Change or remove the stored account details — edit or clear the fields in the Settings screen, and clear the application data to remove the stored file
- Remove the downloaded images and the activity log — clear the application data or uninstall the application
- Prevent automatic starts — disable the automatic-start preference in the Settings screen

## 🌍 International Transfers

The application runs on a device that the owner chooses, and the operator therefore controls the deployment location. The extracted program contacts HoneyGain, which operates internationally, so the account traffic is transferred to the locations from which HoneyGain serves the account.

## 🛡️ Data Protection and Security

The settings file and the activity log are stored in the private storage of the application, which other applications cannot read on a device that is not compromised. The account details are passed to the extracted program as process arguments and environment variables, and they are never written to the activity log. The operator is responsible for updating the device, for deciding whether to grant superuser access, for protecting the device lock, and for clearing the application data before handing the device over. No absolute security is promised.

The original maintainers are not responsible for changes, modifications, or privacy issues introduced by downstream forks.

## 🔄 Document Changes

Update this document when application data processes, storage, integrations, or deployment responsibilities change. The current version is published at [PRIVACY.md](./PRIVACY.md).

## 📬 Contact

For questions about application data handling, contact the project maintainers. For a self-hosted instance, contact the instance operator, unless the project explicitly manages the request. Include the application version and the device model; do not send passwords, access tokens, or other secrets.
# HoneyGain Gatherer Roadmap

This roadmap covers the planned evolution of the HoneyGain Gatherer over the next two quarters. The application is maintained during spare time, so priorities are indicative rather than committed, and uncertain labour is marked as tentative.

## 📑 Table of Contents

- [Current Focus](#current-focus)
- [Planned Labour](#planned-labour)
  - [Near-Term Horizon](#near-term-horizon)
  - [Mid-Term Horizon](#mid-term-horizon)
  - [No Fixed Horizon](#no-fixed-horizon)
  - [Long-Term Horizon](#long-term-horizon)
- [Objectives](#objectives)
- [Dependencies and Risks](#dependencies-and-risks)
- [Out of Scope](#out-of-scope)
- [Contribution](#contribution)
- [Support](#support)

## 🎯 Current Focus

- **In Progress**: Reliable image execution — the extracted entry point runs with the same account arguments as the published container, and the runtime mode is reported on the main screen (Next 30 days)
- **Planned**: Multiple device names — let an account run several named devices from one installation (Q1 2027)
- **Tentative**: Resumable layer downloads — keep partially downloaded layers so an interrupted run does not restart the whole download (No fixed period)

## 🗺️ Planned Labour

### Near-Term Horizon

- Surface the extracted size, the free space, and the execution mode on the main screen.
- Check the tag digest in the background and notify the owner when a new image appears.
- Persist and display the last successful run time.

### Mid-Term Horizon

- Share unchanged layers between image digests, because consecutive images usually repeat their base layers.
- Remove image versions that have not been used for a configurable period.
- Allow the retry interval and start-up behaviour to be configured per device name.

### No Fixed Horizon

- Add an export and import of the settings so that a device can be moved without retyping the credentials.
- Report the account balance that the extracted image prints.

### Long-Term Horizon

- Support additional HoneyGain-compatible images from the same interface.
- Provide an optional companion service that records the traffic history across devices.

## 🧱 Objectives

| Objective | Target Period | Result | Status |
|-----------|---------------|---------|--------|
| Reliable image execution | Q4 2026 | The extracted entry point runs with the documented account arguments through proot, without superuser access | In Progress |
| Layer reuse | Q1 2027 | A new digest downloads only the layers that changed | Planned |
| Storage hygiene | Q1 2027 | Unused image versions are removed automatically | Planned |
| Background digest checks | Q1 2027 | A new image is reported without a manual run | Planned |

## ⚠️ Dependencies and Risks

- The image is a glibc program that Android cannot load directly and, on modern releases, cannot execute from the application data directory — the application therefore runs it through proot, which needs no superuser access.
- The publisher controls the entry point, the environment variables, and the architecture set — a change there can break the launch arguments — the arguments are isolated in one builder with unit tests.
- Downloading several hundred megabytes over mobile data is expensive — a run can cost the owner data allowance — the interface warns that an unmetered connection is preferable and reuses extracted images by digest.
- The HoneyGain account rejects a device name that is already active elsewhere — a run fails with a clear message — the device name is mandatory and explained in the interface.
- The default assembly-store packaging mode does not start on some devices — the application aborts at start-up — the project embeds assemblies and disables JNI marshal methods, which is verified on a physical device.

## 🚫 Out of Scope

- Running Docker, containerd, or any other container runtime on the device.
- Bundling the HoneyGain image or its binaries with the application.
- Managing or purchasing HoneyGain accounts.
- Emulating a foreign processor architecture.
- Circumventing the terms of service of HoneyGain.

## 🤝 Contribution

External contributions are welcome. Propose roadmap refinements or implementation suggestions via repository [issues](https://github.com/hmlendea/honeygain-gatherer-android/issues) and focused pull requests aligned with current priorities.

## 💬 Support

For roadmap questions, proposals, or clarifications, [open an issue](https://github.com/hmlendea/honeygain-gatherer-android/issues).
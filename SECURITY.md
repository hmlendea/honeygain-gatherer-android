# Security Policy

This policy describes how security reports for HoneyGain Gatherer are received, validated, and disclosed, and which release channels currently receive maintenance. Only the latest release from the supported channels is maintained.

## 📑 Table of Contents

- [Supported Versions](#supported-versions)
- [Reporting a Vulnerability](#reporting-a-vulnerability)
- [Scope](#scope)
- [Disclosure Policy](#disclosure-policy)
- [Automated Security Scanning](#automated-security-scanning)
- [Safe Harbour](#safe-harbour)

## 🛡️ Supported Versions

Use this table to indicate which project versions currently receive security maintenance.

| Version | Distribution Channel | Supported |
|---------|--------------------|-----------|
| Latest version | GitHub Releases | ✅ |
| Latest version | Local builds from the default branch | ✅ |
| Latest version | Any unofficial third-party distribution channel | ❌ |
| Preceding versions | Any distribution channel | ❌ |

## 🚨 Reporting a Vulnerability

Please do not disclose suspected vulnerabilities publicly before maintainers have had an opportunity to validate and remediate them.

To report a vulnerability:
- [GitHub Security Advisories](https://github.com/hmlendea/honeygain-gatherer-android/security/advisories)
- Contact the maintainers directly

## 📌 Scope

The original maintainers are not responsible for changes, modifications, or security issues introduced by downstream forks.

The subsequent report categories are in scope for this repository:
- The Android application, including its settings storage, foreground runtime loop, and network requests to the Docker registry.
- The extraction of image layers, including path handling, size bounds, and link handling.
- The handling of the HoneyGain account credentials and the device name.
- The bundled proot binaries and the arguments that the application passes to them.

The subsequent categories are out of scope unless explicitly stated to the contrary:
- Vulnerabilities in the `honeygain/honeygain` image or in the program that it contains, which are the responsibility of its publisher.
- The security of the HoneyGain service and of an individual HoneyGain account.
- Risks introduced by the bundled proot binaries that execute the downloaded image.
- Reports that require the device to be already compromised or that rely on a modified application.

## 📢 Disclosure Policy

This project follows coordinated disclosure:
1. Vulnerabilities are investigated privately.
2. A remediation plan is prepared and validated.
3. Public disclosure is published after a fix, mitigation, or agreed risk decision is available.
4. Credit is attributed in accordance with reporter preference and project policy.

## 🔍 Automated Security Scanning

This repository runs automated security scans on every push and pull request to `master` and on a weekly schedule. The scan includes:
- **Dependency vulnerabilities** Reports packages that have known vulnerabilities, including transitive dependencies.
- **Static code analysis** Runs CodeQL analysis over the C# source and uploads the results to code scanning.

Results are published to the [Security](https://github.com/hmlendea/honeygain-gatherer-android/security) tab and the [Actions](https://github.com/hmlendea/honeygain-gatherer-android/actions/workflows/security.yml) workflow page.

## 🧾 Safe Harbour

If your investigation is conducted in good faith, confined to authorised scope, and disclosed responsibly, the maintainers will not pursue action for policy-compliant activity.
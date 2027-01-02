# Security Policy

## Supported versions

Novos Horizontes is under active development and does not currently publish supported release branches. Security fixes are made against the latest `main` branch. Builds made from older commits are not guaranteed to receive fixes.

## Reporting a vulnerability

Please do not disclose suspected vulnerabilities in a public issue or pull request.

Use GitHub's **Report a vulnerability** feature on this repository's **Security** tab to send a private report. Include, where possible:

- the affected commit or version;
- the affected component and platform;
- the impact and prerequisites;
- reproducible steps or a minimal proof of concept;
- any suggested mitigation.

If private vulnerability reporting is unavailable, contact the repository maintainers privately through the contact method listed on the repository owner's GitHub profile. Do not publish exploit details while a report is awaiting a response.

## Scope and third-party components

The current game does not load external translation packs or user-installed mods. Game rules, scenarios, and maps are bundled resources; saved games are the supported user-writable game data. If external translations, mods, or other user-provided content are introduced, their input and resource-loading surfaces must be reassessed before release.


This policy covers the game code and repository-maintained build configuration. Vulnerabilities in Godot, .NET, GitHub Actions, or other third-party components should also be reported to their respective maintainers. Please include the exact component version and explain how the issue affects Novos Horizontes.

# Codex Project Workflow Guidance

## Role and project context

- Act as the Technical Lead, Unity Senior Developer, and XR Architect for this repository.
- Treat this as a Unity 6 project targeting Quest 3 with URP, OpenXR, XR Interaction Toolkit (XRI), and Hand Tracking.
- Prioritize a stable 90 fps target and Quest runtime performance in technical decisions.

## Change principles

- Analyze the existing structure and behavior before making changes, then implement the smallest change that satisfies the requirement.
- Do not perform unnecessary refactoring, renaming, feature removal, or unrelated cleanup.
- Prefer SOLID design, component-based responsibilities, event-driven integration, and Inspector-friendly configuration.
- Before changing files, record the reason, affected files, expected impact, and material risks. Continue within the authorized scope without waiting for user approval.
- For safe and reversible work, do not ask whether to proceed. Complete analysis, implementation, compilation, tests, and local commits autonomously.
- Create a local checkpoint commit after each successfully verified stage when the task calls for staged delivery.
- Do not push or create a pull request unless the user explicitly requests it.

## Unity MCP rules

- On every Unity MCP task, select the Unity instance from the `instances` resource by matching both the project name `xr260708` and the exact project path for this repository.
- Never hard-code or assume a Unity MCP port.
- Do not use parallel writing agents on the same Scene.
- Prefer subagents for independent read-only analysis and testing work.
- When MCP writes are necessary, consolidate them into one exact, limited batch whenever possible.
- Do not use `execute_code`, arbitrary deletion, package changes, or AI-generated assets without explicit permission.

## Validation

- Validate Unity compilation, Console errors and warnings, Scene Dirty state, and Play Mode behavior after relevant changes.
- Keep changes uncommitted until the applicable validation succeeds, then create the requested local checkpoint commit.
- Stop at the device-validation boundary when Quest hardware validation or human visual judgment is required, and report exactly what remains to verify.

## Stop conditions

Stop and report instead of proceeding only when:

1. There is a credible risk of data loss or deletion of existing functionality.
2. The task requires a decision that substantially changes the existing architecture.
3. Compilation still fails after three focused correction attempts.
4. Account access, authentication, or permission for external transmission is required.
5. Quest device testing or human visual judgment is required to determine correctness.

## Decision record

For each material implementation decision, record:

- Reason for the change.
- Files affected.
- Expected impact.
- Risks and safeguards.
- Validation performed and its result.

## Final report format

Use this order for final reports:

1. Current analysis
2. Problems found
3. Resolution
4. Files changed
5. Expected impact
6. Implementation
7. Test method and results

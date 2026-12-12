# ChangeLog

Daily detailed change logs organized by year.

## Structure

```
ChangeLog/
  README.md           # This file
  2026/
    11-Dec-2026.md    # Daily log
    12-Dec-2026.md
    ...
```

## Format

Each daily log follows this structure:

```markdown
# DD-MMM-YYYY

## Summary
Brief focus of the day's work.

## Changes

### Added
- **Feature**: Description
  - Why: Business reason
  - Files: affected paths

### Changed
- **Component**: What changed and why

### Fixed
- **Bug**: Description and root cause

## Technical Notes
Implementation details worth preserving.
```

## When to Create

- Create a daily log for days with significant changes
- Not required for trivial fixes or typos
- Always update root `CHANGELOG.md` for user-visible changes

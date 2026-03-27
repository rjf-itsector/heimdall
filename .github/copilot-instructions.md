# Heimdall — Mandatory Workflow Rules

## Before ANY Feature Implementation

1. **Read** `docs/SPECIFICATION.md` — understand the current spec and check if the feature needs spec changes.
2. **Read** `docs/IMPLEMENTATION_PLAN.md` — check the progress tracker and plan the new phase/tasks.
3. **Update `docs/SPECIFICATION.md`** — add/modify functional requirements, API endpoints, crypto flows, data model changes, and frontend component descriptions.
4. **Update `docs/IMPLEMENTATION_PLAN.md`** — add the new phase with numbered tasks in the Progress Tracker section.
5. **Only then** start writing code.

## After Implementation

6. Check off completed tasks in `docs/IMPLEMENTATION_PLAN.md` (mark `[x]`).
7. Leave unchecked `[ ]` any tasks not yet done (e.g., tests).

## Key Files

- **Specification**: `docs/SPECIFICATION.md` — what the system does (requirements, API, crypto model, data model, UI)
- **Implementation Plan**: `docs/IMPLEMENTATION_PLAN.md` — how/when we build it (phased task tracker)
# Project guidelines

Prefer placing primitives and components directly in the scene over instantiating them in scripts when the approaches are comparable.

Use prefabs when duplicating objects.

Do not add null checks for objects that are guaranteed to exist because we place and configure them ourselves. Validate optional or external inputs where absence is possible.

Ensure a focus on readability and correctness in code. Avoid dense one-line statements, and avoid if-statements on one line. Add blank newlines between sections of code for readability. Follow best practices, looking up the best practices or documentation when relevant.

Preserve the two-player setup: keep PC controls and UI separate from the VR player's input and view.

Configure required scene references in the Inspector, and use descriptive object names so missing setup is easy to diagnose.

Favor reusable gameplay components. Keep health, damage, traps, and monster behavior independent enough to reuse across different objects.

Use the project's existing Unity Input System for PC and VR controls, and avoid conflicting bindings.

When making project changes, update affected README files, the game design document, and `docs/TODO.md` to match the current implementation. Describe completed behavior in README files and the GDD; omit incomplete features from current-state descriptions. Track outstanding work in `docs/TODO.md`. For required but incomplete GDD content, use a bold **TODO** marker instead of explanatory placeholder prose. A requested future-work section may describe proposed additions as future work.

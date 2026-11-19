# Bugs to fix

## BUG-001: Returning from Researcher settings changes the simple UI and later screens

- **Status:** Open; reported by the researcher, not yet reproduced or diagnosed.
- **Reported:** 2026-11-10.
- **Steps to reproduce:**
  1. Start at the home screen in the simple UI.
  2. Select **Researcher settings**.
  3. Select the option to return to the simple UI.
  4. Inspect the simple UI and continue through the following screens.
- **Observed:** Returning changes the simple UI and subsequent screens unexpectedly. The exact visual or behavioral changes still need to be captured during reproduction.
- **Expected:** Returning restores the same simple UI presentation and navigation flow as before opening Researcher settings. Later screens should behave consistently with that flow.
- **Fix verification:** Compare a fresh simple-UI flow with one that opens Researcher settings and returns; verify the home screen and subsequent screens match when no settings were changed.
- **Note:** a fix exists on branch `jeyshel/legacy-ui-review` (commit `d431c38`), copied here unmerged on 2026-11-19.

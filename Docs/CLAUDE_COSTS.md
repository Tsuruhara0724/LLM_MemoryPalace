# Claude API cost reporting

Each Play Mode run starts a new cost total. Search the Unity Console for `[Claude cost]`.
Every Claude Messages request is recorded, including layout, repair and story requests whose
returned content subsequently fails validation. No extra API request is made to calculate cost.
No new usage limits, automatic retries, candidate-count changes or caching have been introduced.

The append-only log is `Application.persistentDataPath/ApiCosts/claude-usage.jsonl`.
It contains usage and a random Play-run ID, never prompts, stories, participant IDs or keys.
The current-run estimate is also available as `ClaudeCostLedger.RunEstimatedUsd`.
Calls without returned usage are reported as unknown, never assumed free. The reported
total excludes those unknown charges. Non-Haiku models are unpriced until their rates are added.

Haiku 4.5 standard rates verified 2026-11-18: USD 1 per million input tokens,
USD 5 per million output tokens. Cache reads: USD 0.10; cache writes conservatively
use USD 2 (1-hour rate), since this client does not request caching itself.
These are estimates from provider-reported tokens, not account billing receipts.
Gateway rates, regional premiums, taxes and discounts may differ.
Source: https://platform.claude.com/docs/en/about-claude/pricing

Examples without caching:

| Input tokens | Output tokens | Estimated USD |
| --- | --- | --- |
| 2,000 | 1,000 | 0.007 |
| 5,000 | 3,000 | 0.020 |

A full study test may make multiple calls, including repairs; use the run total.
Offline project checks cost USD 0 in Claude API usage.

For an official Anthropic key, set the local user environment variables
`ANTHROPIC_API_KEY`, `ANTHROPIC_BASE_URL=https://api.anthropic.com`, and
`ANTHROPIC_MODEL=claude-haiku-4-5-20251001`. Remove any stale
`ANTHROPIC_AUTH_TOKEN`, which currently takes precedence. The existing loader reads
Windows user variables even if the Editor was already open. They are loaded when
the controller initializes. Existing ignored Resources configuration can override
code defaults; the environment settings override that configuration.
Never put a real key in tracked files or a shipped Resources asset.

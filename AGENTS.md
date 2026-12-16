# Towers of Babble Companion

- Build an independent offline Windows companion. Keep gameplay, placement, rerolls, and other inputs manual.
- Use only player-visible information or legitimate player-accessible data. Treat all local game files as read-only. Use manual rack entry as a permanent fallback.
- Game process memory, hooks, injection, mods, automated gameplay input, protection bypass, and hidden information such as upcoming letters or RNG state are outside project scope.
- Prefer a deterministic solver. Keep the core independent of game data sources, capture, desktop UI, and optional semantics.
- Treat build-specific formats and rules as compatibility adapter concerns. Record build and schema provenance, validate imported data, and expose unavailable or stale features explicitly. Ground game claims in current-build evidence.
- Keep third-party game resources, dictionaries, vectors, and personal saves out of commits and release artifacts unless redistribution rights for the specific material are verified. Use synthetic or sanitized fixtures.
- Add regression tests for supported game-version adapters and gameplay calculations. Verify game-specific claims against the installed build and document evidence and gaps alongside the code.
- Ask before installing dependencies or changing environment variables. Public repository publication and the original code license require the owner's approval.
- The project starts with the investigation in PHASE1.md. Treat its stack recommendation and thresholds as proposals pending validation.

---
paths:
  - "**/*Tests.cs"
  - "**/*Test.cs"
  - "**/*.Tests*/**"
  - "**/*.razor.Tests*/**"
---

# Tests

Loaded when you touch test code. Hard rules in short; the canonical text is `{{kb.core_dir}}/03_STANDARDS/testing-strategy.md`, `{{kb.core_dir}}/03_STANDARDS/unit-tests.md` and the test module `{{kb.core_dir}}/modules/tests/{{stack.tests}}.md` (plus each `stack.ui_tests` module). Where this file and the KB differ, the KB wins.

- At least `{{conventions.min_scenarios_per_handler}}` scenarios per handler: happy path, not found, validation failure, dependency failure, cancellation, and the edge cases the handler's branches imply.
- Test only through the public surface; no reflection into private members, no sleeping for timing.
- Never use a package listed in `stack.forbidden_packages` ({{stack.forbidden_packages}}).
- Time comes from a fake `TimeProvider`, never the system clock.
- Integration tests use real infrastructure through Testcontainers (`{{kb.core_dir}}/03_STANDARDS/testcontainers.md`); a missing container runtime is an expected local failure, not a reason to mock the database.
- Run the suite you changed and quote the command and the counts. The unit suite runs unfiltered: `{{commands.test_unit}}`.
- Never weaken, skip or delete a failing test to get green. Fix the code or stop and ask.

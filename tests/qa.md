# Reproduction

Use a separate MySQL 8.4 test host on loopback. Set CODECAMPUS_TEST_MYSQL without a database name. The Checks console creates and drops only its own randomized test schema. Run dotnet run --project Checks -c Release.

For the real two-process suite use a Linux machine with .NET 10, Python Playwright plus Chromium, OpenSSL and curl. From the project root run bash tests/run.sh. The browser fixture creates a separate cc_ui_ schema and captures SMTP on loopback. It deliberately retains that schema and test-output for diagnosis. Use a disposable MySQL container. Leave BULK unset except on a dedicated benchmark server. BULK=yes adds one million synthetic records and needs significant memory and disk. Do not include recordings or test settings in source control.

For multiple distinct identities run k6 run tests/load.js with STAGING_URL, SESSIONS (absolute local path to a private JSON array of objects with token, admin and section properties), VUS and DURATION supplied through the environment. The script exercises reads only. Increase staging load in steps and monitor the write path independently. Never use live student credentials.

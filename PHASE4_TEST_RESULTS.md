# Verification ledger
Passed — API sources built with dotnet build offline/local.csproj -c Release -v:q against retained binaries using a temporary external harness. 0 warnings and errors in API. dotnet build checkoffline/local.csproj -c Release produced ASP0000 in test harness service setup. The two external reference projects depend on local caches and are excluded from distribution. Rebuild from source as in README.
Passed — bash checknew.sh on disposable MySQL 8.4.13 (59 checks, CHECKS.txt). bash test15.sh (18 scenario markers in FRONTEND_CHECKS.txt) ran two API processes, SMTP capture and Playwright. The distribution includes portable equivalents under tests, not a recording of a clean install. See tests/qa.md.
Passed — node --check on each wwwroot JavaScript file. python vis9.py against standalone preview (portable version tests/visual.py). YAML parse of Compose, CI and Kubernetes only. bash load9.sh performed short local reads, single identity.
Passed — semester creation, scheduled and manual activation, archive filtering, grade visibility and continuity of existing attempt with two processes. Evidence in tests/browser.py.
Failed during development — event DTO validation and profile layout collision corrected and rechecked. No failures recorded by last executed suites.
Blocked — final clean package restore and original solution rebuild in the reset environment. No evidence from a live provider or cluster.
Not Executed — fault injection during semester commit, production SMTP/TLS, Docker runtime, cloud object storage, Redis, k6 multi-identity, independent security scans and full browser/device matrix.
## Recorded local observations
```
MySQL synthetic population 1000027. See local timings below.
1000027
oversight/users [95.7, 11.8, 6.4, 4.9] 15
oversight/users?q=20999999 [48.4, 9.8, 10.2, 7.9] 1
oversight/users?q=s20999999 [8.6, 7.9, 7.4, 7.8] 1
oversight/users?q=Demo%2020999999 [9.2, 12.7, 8.3, 9.6] 1
oversight/users?q=Demo [11.1, 9.0, 7.4, 7.4] 15
oversight/users?role=2&state=active [15.1, 6.5, 5.4, 10.2] 15
reports/section/1 [105.6, 12.2, 10.5, 20.5] 0
reports/exam/1 [49.5, 9.7, 8.3, 16.2] 0
reports/work/1 [29.4, 8.5, 9.5, 7.8] 0
oversight/users/3 [25.9, 5.8, 4.6, 4.3] 0
oversight/users/3/exams [43.7, 7.1, 5.2, 5.4] 1
PASS directory
PASS preview
PASS score
PASS homework
PASS clipboard
PASS closed
PASS ban, revoke, audit
PASS directory
PASS preview
PASS score
PASS homework
PASS manual transition and archive
PASS clipboard
PASS closed
PASS ban, revoke, audit
PASS scheduled activation
PASS cover
PASS live UI
PASS directory
PASS preview
PASS score
PASS homework
PASS live monitoring, restoration and release
PASS multi-assignment
PASS multi section exam and draft
PASS manual transition and archive
PASS offline recovery
PASS clipboard
PASS closed
PASS ban, revoke, audit
PASS scheduled activation + automatic ban expiry
parallel 1 n 80 rps 139.5 p95 10.2 p99 18.5 errors 0
parallel 8 n 400 rps 657.9 p95 21.1 p99 53.8 errors 0
parallel 32 n 400 rps 892.4 p95 67.4 p99 170.0 errors 0

```

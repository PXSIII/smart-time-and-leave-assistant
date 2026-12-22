# Sprint 1 test execution status — important submission note

The supplied `Sprint_1_Test_Cases_CHECKED_FILLED (1).docx` contains 72 cases (S1_TC_001 through S1_TC_072). Its Status column says Pass, but the Actual outcome text for all 72 rows begins with `Draft:`. The document itself says draft results must be confirmed by actually running the test and adding a screenshot. Therefore those Pass labels must not be represented as independently verified execution evidence.

## What was and was not verified for this handover

- Source inspection was performed against the supplied React/Vite and ASP.NET Core/PostgreSQL code.
- The deployment configuration was updated for GitHub Pages + Koyeb + Neon.
- The API startup now fails closed if the database connection string or a sufficiently long JWT signing key is missing.
- The browser frontend's API URL is supplied at build time through the GitHub repository variable `VITE_API_BASE_URL`.
- The CORS policy uses the origin derived from `FrontendUrl`, while activation/reset links retain the full GitHub Pages repository path.
- The API container listens on port 8080 for the Koyeb service.
- The React/Vite production build completed successfully using the dependency snapshot in the supplied archive, including a build with a sample `VITE_API_BASE_URL` injected.
- **The 72 end-to-end cases have not been executed in this environment.** This runtime does not have the .NET SDK, Docker, or PostgreSQL, and the dependency installation for the frontend did not complete within the available execution window. Consequently, no new Pass claims or screenshots are supplied.

## Test IDs requiring actual execution and screenshot evidence

- [ ] PB-01(S1_TC_001)
- [ ] PB-01(S1_TC_002)
- [ ] PB-01(S1_TC_003)
- [ ] PB-01(S1_TC_004)
- [ ] PB-01(S1_TC_005)
- [ ] PB-01(S1_TC_006)
- [ ] PB-02(S1_TC_007)
- [ ] PB-02(S1_TC_008)
- [ ] PB-02(S1_TC_009)
- [ ] PB-02(S1_TC_010)
- [ ] PB-02(S1_TC_011)
- [ ] PB-02(S1_TC_012)
- [ ] PB-02(S1_TC_013)
- [ ] PB-03(S1_TC_014)
- [ ] PB-03(S1_TC_015)
- [ ] PB-03(S1_TC_016)
- [ ] PB-03(S1_TC_017)
- [ ] PB-03(S1_TC_018)
- [ ] PB-03(S1_TC_019)
- [ ] PB-03(S1_TC_020)
- [ ] PB-03(S1_TC_021)
- [ ] PB-04(S1_TC_022)
- [ ] PB-04(S1_TC_023)
- [ ] PB-04(S1_TC_024)
- [ ] PB-04(S1_TC_025)
- [ ] PB-04(S1_TC_026)
- [ ] PB-04(S1_TC_027)
- [ ] PB-05(S1_TC_028)
- [ ] PB-05(S1_TC_029)
- [ ] PB-05(S1_TC_030)
- [ ] PB-05(S1_TC_031)
- [ ] PB-05(S1_TC_032)
- [ ] PB-05(S1_TC_033)
- [ ] PB-05(S1_TC_034)
- [ ] PB-05(S1_TC_035)
- [ ] PB-05(S1_TC_036)
- [ ] PB-06(S1_TC_037)
- [ ] PB-06(S1_TC_038)
- [ ] PB-06(S1_TC_039)
- [ ] PB-06(S1_TC_040)
- [ ] PB-06(S1_TC_041)
- [ ] PB-06(S1_TC_042)
- [ ] PB-01–06(S1_TC_043)
- [ ] PB-05–06(S1_TC_044)
- [ ] PB-04(S1_TC_045)
- [ ] PB-01(S1_TC_046)
- [ ] PB-01(S1_TC_047)
- [ ] PB-02(S1_TC_048)
- [ ] PB-03(S1_TC_049)
- [ ] PB-03(S1_TC_050)
- [ ] PB-04(S1_TC_051)
- [ ] PB-04(S1_TC_052)
- [ ] PB-04(S1_TC_053)
- [ ] PB-05(S1_TC_054)
- [ ] PB-05(S1_TC_055)
- [ ] PB-06(S1_TC_056)
- [ ] PB-06(S1_TC_057)
- [ ] PB-06(S1_TC_058)
- [ ] PB-06(S1_TC_059)
- [ ] PB-01(S1_TC_060)
- [ ] PB-04(S1_TC_061)
- [ ] PB-04(S1_TC_062)
- [ ] PB-04(S1_TC_063)
- [ ] PB-04(S1_TC_064)
- [ ] PB-05(S1_TC_065)
- [ ] PB-05(S1_TC_066)
- [ ] PB-06(S1_TC_067)
- [ ] PB-06(S1_TC_068)
- [ ] NFR – Security(S1_TC_069)
- [ ] NFR – Security(S1_TC_070)
- [ ] NFR – Security(S1_TC_071)
- [ ] NFR – Security(S1_TC_072)

## Security cases that need explicit evidence

- **S1_TC_069 — BCrypt password storage:** query the hosted database's user table and confirm stored password values are BCrypt hashes (they should begin with `$2a$`, `$2b$`, or `$2y$`), never plaintext.
- **S1_TC_070 — SQL injection:** repeat the login injection input from the test document and capture the generic rejection. EF Core LINQ queries are parameterised; do not infer the runtime result without executing it.
- **S1_TC_071 — Script injection:** submit the script payload in the rejection comment, then confirm it renders as literal text and does not execute.
- **S1_TC_072 — Protected API:** call a protected endpoint without a token and with an invalid/expired token; capture HTTP 401. Also test a valid token lacking a required role and capture HTTP 403.

## Important limitation

The current `EmailService` is a development implementation: it writes activation/reset messages to application logs and a local `dev-emails` directory. It does not send real email. For the student demo, retrieve the generated link from the API logs. A real SMTP/email provider is required before real onboarding or password recovery can be used.

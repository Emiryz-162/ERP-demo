# Reports and integrations

Implement the supplied specification in the current checkout without commits.

- Add import, CSV escaping and MES controller tests using the existing InMemory fixture.
- Implement scoped import service with whole-file parsing, row validation and one batch save.
- Reuse transactional production service with typed failures and station descriptions; expose documented MES API.
- Add keyless report models, SQL migration with matching drops, report service and Turkish tables/CSV.
- Add integration upload/results, sample downloads, navbar links and HTTP examples.
- Verify build, full tests, migration SQL and LocalDB behavior where available.

Review: quoted CSV, malformed XML atomicity, decimal precision, unique batch numbers, unchanged stock on failed MES calls.

Completed: reports, migration, upload UI, samples, CSV exporter, MES API and Swagger.
Verification: build zero warnings/errors; 64 tests pass; forward/reverse SQL generated;
EF reports no pending model changes. Independent review findings on malformed CSV
headers and original raw records were reproduced with failing tests and fixed.
Live SQL verification remains unavailable: LocalDB automatic instance creation fails
in this environment. No commits were made.

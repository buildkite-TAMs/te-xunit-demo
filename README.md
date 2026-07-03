# Test Engine Lab: xUnit (.NET)

A hands-on lab that takes a plain xUnit suite and wires it into **Buildkite Test
Engine** using the official [`Buildkite.TestAnalytics.Xunit`](https://github.com/buildkite/test-collector-dotnet)
NuGet package. By the end you'll have real test analytics — timings, pass/fail
history, and flaky-test detection — flowing into a Test Engine suite.

**Time:** ~15 minutes · **Level:** beginner · **Agent:** any Linux agent with Docker (`queue: aws`)

---

## What's in this repo

```
te-xunit-demo/
├── src/Calculator/
│   ├── Calculator.cs               # trivial code under test
│   └── Calculator.csproj           # class library
├── tests/Calculator.Tests/
│   ├── CalculatorTests.cs          # 8 passing tests (facts + a theory)
│   ├── FlakyTests.cs               # opt-in flaky test for the stretch lab
│   └── Calculator.Tests.csproj     # ← the Test Engine wiring lives here
├── TeXunitDemo.sln                 # solution tying the two projects together
├── .gitignore                      # ignores bin/ and obj/
└── .buildkite/pipeline.yml         # runs `dotnet test` in the .NET SDK image and reports to Test Engine
```

The only thing that connects xUnit to Test Engine is one `PackageReference` in
`tests/Calculator.Tests/Calculator.Tests.csproj`:

```xml
<PackageReference Include="Buildkite.TestAnalytics.Xunit.reporters" Version="0.1.4" />
```

That package ships an xUnit **runner reporter** that xUnit auto-discovers. It
activates automatically at runtime **when `BUILDKITE_ANALYTICS_TOKEN` is set** —
no assembly attribute or config file needed. Everything else is a normal .NET
project.

> ℹ️ **Package name note.** The Buildkite docs page currently shows
> `Buildkite.TestAnalytics.Xunit`, but the collector repo's README and the
> newest NuGet release use `Buildkite.TestAnalytics.Xunit.reporters` (0.1.4).
> Both exist; this lab uses the `.reporters` package since it's the actively
> published one.

---

## Lab steps

### 1. Create a Test Engine suite and grab its token

1. In Buildkite, go to **Test Engine → New suite**.
2. Name it `xunit-demo`, choose **xUnit** (.NET) as the framework.
3. Copy the **API token** it shows you (this is your `BUILDKITE_ANALYTICS_TOKEN`).

### 2. Make the token available to the pipeline (as a Buildkite secret)

This repo uses **Buildkite secrets** — the token is stored encrypted in the
cluster and pulled at job start, never committed and never a plain env var.

1. Create a cluster secret holding the suite token. Its key **cannot** start with
   `BUILDKITE`/`BK`, so we call it `XUNIT_ANALYTICS_TOKEN`:

   ```bash
   curl -H "Authorization: Bearer $TOKEN" \
     -X POST "https://api.buildkite.com/v2/organizations/tam-sandbox/clusters/<CLUSTER_ID>/secrets" \
     -H "Content-Type: application/json" \
     -d '{
       "key": "XUNIT_ANALYTICS_TOKEN",
       "value": "<the suite api_token from step 1>",
       "policy": "- pipeline_slug: te-xunit-demo"
     }'
   ```
   (Or create it in the UI: **Cluster → Secrets → New secret**.)

2. The pipeline declares `secrets: [XUNIT_ANALYTICS_TOKEN]`, which injects it as a
   job env var. Because the collector specifically wants `BUILDKITE_ANALYTICS_TOKEN`,
   the step re-exports it:

   ```yaml
   command: 'export BUILDKITE_ANALYTICS_TOKEN="$$XUNIT_ANALYTICS_TOKEN" && dotnet test'
   secrets:
     - XUNIT_ANALYTICS_TOKEN
   ```

   The `policy` scopes the secret to this pipeline only, and Buildkite redacts the
   value from build logs automatically.

   > ⚠️ **Gotcha — use `$$`, not `$`.** `buildkite-agent pipeline upload`
   > interpolates `$VARIABLE` at **upload time**, which is *before* the secret is
   > injected at runtime — so `$XUNIT_ANALYTICS_TOKEN` would expand to an empty
   > string and silently upload nothing. Escaping as `$$XUNIT_ANALYTICS_TOKEN`
   > passes a literal `$` through, so the shell expands it at **runtime** inside
   > the container where the secret exists. (Alternatively, put the command in a
   > committed script file — script contents aren't interpolated at upload time.)

### 3. Push this repo and create the pipeline

```sh
# from inside te-xunit-demo/
git init && git add . && git commit -m "xUnit + Test Engine demo"
git remote add origin git@github.com:buildkite-TAMs/te-xunit-demo.git
git push -u origin main
```

Create a pipeline pointing at the repo (the `.buildkite/pipeline.yml` is picked
up automatically).

### 4. Run a build

Trigger a build on `main`. Watch the `:dotnet: xUnit → Test Engine` step:

```
--- :package: Restoring & building
--- :dotnet: dotnet test
Passed!  - Failed:     0, Passed:     8, Skipped:     1, Total:     9
```

(The 1 skipped test is the flaky lab, disabled by default — see the stretch lab.)

### ✅ Checkpoint

- The build is **green** (8 passed, 1 skipped, 0 failed).
- In **Test Engine → xunit-demo** you see a **run** for this build, with all the
  tests, their durations, and the branch/commit/build attached.

If the run appears but has no branch/commit, the CI env isn't reaching the
collector — check that `propagate-environment: true` is set in the pipeline.

---

## Stretch lab: flaky-test detection

Test Engine spots tests that pass and fail without code changes. Let's create one.

1. Turn on the flaky test by setting an env var on the pipeline (or the build):

   ```
   RUN_FLAKY_LAB=true
   ```

   `tests/Calculator.Tests/FlakyTests.cs` is **skipped by default** and only runs
   when this env var is set. Once enabled it fails ~30% of the time on purpose.

2. Trigger the build **6–10 times** on `main` (Buildkite → **New Build**, or use
   a scheduled build). Some pass, some fail.

3. Open **Test Engine → xunit-demo → Flaky tests**. After a few mixed runs the
   `SometimesPassesSometimesFails` test is flagged **flaky**, with its
   reliability percentage and run history.

### 🎯 Stretch challenge

Split results by team or suite so you can filter in Test Engine. The simplest
option is a per-run tag via an env var the collector reads, e.g. set
`BUILDKITE_ANALYTICS_TAGS` (or add a suite dimension in the Test Engine UI), then
re-run and confirm you can filter by the tag. See the
[.NET collector docs](https://buildkite.com/docs/test-engine/test-collection/dotnet-collectors)
for the current tagging options.

---

## What you learned

- Test Engine collection is **one NuGet package** — no rewrite of tests, no
  assembly attribute; the reporter is auto-discovered by xUnit.
- Results are attributed to a build via the **Buildkite CI environment**, which
  is why `propagate-environment` matters when running inside Docker.
- Flaky detection needs **multiple runs** of the same test to build history.

**Talking point for customers:** the collector is additive and low-risk — it
hooks xUnit's reporter and only uploads when `BUILDKITE_ANALYTICS_TOKEN` is
present, so a token misconfiguration degrades gracefully (tests still run,
results just don't upload) rather than breaking the build.

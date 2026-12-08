# Refactoring roadmap

Proposed follow-up work, ordered by priority. Each item is planned separately; the scope and
behavior changes should be confirmed during implementation and shipped through a focused pull
request. Estimates are relative, not commitments. See [TODO.md](TODO.md) for the historical
review backlog and completed-work record.

## 1. Validate kernel dataset inputs

**Status:** Complete ([#17](https://github.com/Ramin-Developer/search-comparison-net/pull/17)) | **Effort:** Medium

`DataParameters` now rejects nonpositive and overflowing entry counts on construction and assignment.
Its setter remains available for valid values, and `DataGenerator` captures a consistent count and
sampling bound. The kernel range is documented separately from the GUI limits; valid sampling retains
its exclusive upper bound.

**Validation:** Boundary and invalid-assignment tests were added; the solution build and all 281
kernel and view-model tests passed for #17.

## 2. Harden cancellation and progress lifetime

**Status:** Complete (this PR) | **Effort:** Medium

`MainViewModel` clears the previous aggregate results, generated search references and preview when a
new run starts. If the run is cancelled or fails, incomplete data remains discarded and the aggregates
stay reset; failures still propagate. Progress callbacks are scoped to their run and ignored after it
finishes or a later run starts.

**Validation:** Tests cover cancellation during search, reset of prior results on start/cancellation
and failure, dispatcher-affine progress, and the final progress reset. The full view-model suite passed.

## 3. Protect the shared dataset

**Status:** Complete (this PR) | **Effort:** Medium

`IDataGenerator.Data` now exposes an `IReadOnlyList<int>` backed by a read-only collection. The
kernel keeps the production generator's array behind an internal provider so search loops still use
raw array access; other interface implementations are snapshotted when a search is created. This is
a source-level API change for consumers that relied on `int[]`.

**Validation:** Tests verify that the public collection rejects writes and existing search behavior
remains intact. The benchmark project builds with the updated return type.

## 4. Clarify input validation and search command state

**Status:** Complete (this PR) | **Effort:** Small to medium

Text validators now parse each input once while retaining the existing error messages and range
rules. SearchCommand is enabled only with a valid target and a completed dataset; command-state
notifications follow simulation start and completion.

**Validation:** Existing invalid-input, recovery, boundary and culture tests passed. New tests cover
search availability before and after a run, availability during a run, and command-state notifications.

## 5. Measure simulation overhead

**Status:** Investigation complete; no production change | **Effort:** Measurement first

A headless BenchmarkDotNet comparison found that a benchmark-only variant batching timing/progress
policy checks every 64 queries ran 15%-26% faster than the production runner in the measured
loop-only cases. A subsequent headless full-session comparison including dataset creation, query
generation and both algorithms did not establish a reliable benefit at the default workload: the
direction changed between runs and the results were noisy. A WPF probe subsequently measured a
production-only dispatcher responsiveness baseline; it did not measure the batched candidate.
Batching can delay progress checks by up to 63 queries, so no production optimization is proposed
without an explicit responsiveness contract, semantic tests and a comparable UI-level measurement.

**Results:** [Loop-only report](BenchmarkSuite1/Results/simulation-runner-overhead.md),
[full-session report](BenchmarkSuite1/Results/simulation-full-session.md) and
[WPF responsiveness baseline](BenchmarkSuite1/Results/wpf-responsiveness.md) document the workloads,
environment, means, uncertainty, methodology and limitations.

## 6. Reconcile package-management documentation

**Status:** Complete | **Effort:** Small

Updated the historical `TODO.md` entries to describe `BenchmarkSuite1` as using centrally managed
package versions, while retaining the record of the earlier BenchmarkDotNet version update.

**Validation:** Confirmed the project references packages without inline versions and
`Directory.Packages.props` centrally manages their versions.

## 7. Make SDK and language selection reproducible

**Status:** Complete | **Effort:** Small

`global.json` selects the latest installed stable patch in the .NET 11.0.1xx SDK feature band.
The projects remain on .NET 10 and use their target framework's default C# 14 rather than the
compiler-dependent `latest` setting. CI installs the selected SDK band and the .NET 10 runtime.
Moving to a new SDK feature band is a deliberate configuration change.

**Validation:** Verified SDK 11.0.100 and C# 14 for the kernel and GUI; the Release solution build
succeeded without warnings and all 284 tests passed.

## 8. Make prepared benchmark workloads reproducible

**Status:** Complete | **Effort:** Small

Shared benchmark workloads seed both dataset and query generation. A separate prepared-session
comparison records fingerprints and validates iteration totals and final progress for production and
benchmark-only batched variants; the existing unseeded full-session benchmark remains unchanged.

**Results:** The [seeded report](BenchmarkSuite1/Results/seeded-simulation.md) documents the measured
fingerprints, timings and limitations. The evidence does not justify changing production progress.

## 9. Investigate per-search result allocations

**Status:** Investigation complete; no production change | **Effort:** Measurement first

A benchmark-only value-result prototype avoided the measured per-query result allocations and ran
faster in the measured cases. Its different search implementation and call path prevent attributing
the timing difference to allocation alone; changing the interface-returned result to a struct would
box it. The public API and application behavior remain unchanged.

**Results:** The [allocation report](BenchmarkSuite1/Results/search-result-allocation.md) documents
measurements, semantic checks, limitations and the evidence needed before a production change.

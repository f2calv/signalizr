# CasCap.Backend.Tests

Source-declared tests for signalizr's .NET 11 gateway, durable delivery, .NET client helpers and
HTTP MCP contract. Fixtures use synthetic inputs and local/in-memory dependencies, not a live
Signal account.

## Prerequisites

Use a stable .NET 11 SDK with xUnit v3 and Microsoft.Testing.Platform. The project references the application
host; its Debug build requires the declared adjacent shared-library and Agent Runtime sources.
Release builds resolve the same dependencies from NuGet; see
[host prerequisites](../CasCap.App.Server/README.md#run).

MCP and REST fixtures open local HTTP listeners. Default persistence fixtures use EF Core InMemory or
in-memory SQLite; no external PostgreSQL, Redis, Azure credential or Signal wrapper is required.
An additional migration case requires an explicitly owned disposable PostgreSQL target and skips
when it is not configured.
Source includes test configuration files, but these fixtures use synthetic options and fake gateways.

## Tests

| Class | Methods | Expanded cases | Scope |
| --- | ---: | ---: | --- |
| `DispatcherMappingTests` | 12 | 12 | Group mapping, text/self-message handling, poll votes and delivery identity |
| `DurableMessagePrunerServiceTests` | 3 | 3 | Receiver ownership, globally acknowledged cleanup and hard content-retention cap |
| `GroupResolverTests` | 12 | 13 | Exact names, ambiguous/missing groups and indexed configuration validation |
| `InboundAttachmentServiceTests` | 1 | 1 | Stored binary attachment retrieval |
| `InboundMessageQueueTests` | 7 | 7 | Bounded drop-oldest queue and counters |
| `InboundPollVoteTests` | 2 | 4 | Stored vote option-index serialization and absent selections |
| `InboundSubscriberRegistryTests` | 14 | 15 | Replay, independent cursors, identities, ordered acknowledgements, exact oldest-reservation deadlines, group filtering and cursor advance past other groups |
| `MessageGatewayTests` | 9 | 13 | Upstream send-request projection, data URIs and reaction-target validation |
| `SignalizrClientConfigTests` | 1 | 1 | Explicit durable subscriber-name requirement |
| `SignalizrClientExtensionsTests` | 8 | 8 | Best-effort interactions, cancellation and startup group checks |
| `SignalizrMetricsTests` | 3 | 3 | Instrument units/descriptions, backlog gauge and outbound counters |
| `SubscriberConfigValidatorTests` | 3 | 4 | Subscriber groups must be served groups, matched exactly, and never empty |
| `GroupNameMigrationTests` | 1 | 2 | SQLite and opt-in disposable PostgreSQL migrations preserve rows, mixed writers and rollback |
| `PersistenceModelTests` | 1 | 1 | Data assembly, exact migration identifiers and model/snapshot consistency without database access |
| `GroupRestTests` | 1 | 5 | Exact group-name query routing over local HTTP |
| `InboundGrpcServiceTests` | 9 | 11 | Quiet/blocked-write acknowledgement expiry, healthy idle streams, independent consumers, duplicate identity/refusal, request EOF/failure and cancellation |
| `SignalizrClientTransportTests` | 3 | 3 | gRPC liveness budgets, unchanged REST transport and a loopback HTTP/2 peer that ignores keepalive pings |
| `SignalizrMcpTests` | 25 | 41 | Authentication, feature gates, status, groups, bounded history, prompts and controlled sending |
| **Total** | **115** | **147** | |

Counts are statically derived from facts, theories and inline data, not observed test results.
These fixtures do not establish production-scale reliability, long-running stability or loss
behavior during a real wrapper outage.

## Trait Categories

| Category | Expanded cases | Scope |
| --- | ---: | --- |
| `Integration` | 63 | Local HTTP REST/MCP fixtures, service-level gRPC, HTTP/2 transport, relational schema migrations and offline EF metadata |

The remaining 84 cases have no category trait.
Filtering out `Category=Integration` therefore does not mean “no database-backed fixture.”

`PersistenceModelTests` uses the [Data design-time factory](../CasCap.Data/SignalizrDbContextDesignTimeFactory.cs)
to inspect metadata only. It does not connect to PostgreSQL or apply migrations.

## Skipped Tests

One PostgreSQL migration case skips unless `SIGNALIZR_TEST_POSTGRES` is set. The test accepts only
`127.0.0.1` and a database name prefixed `signalizr_release_test_`; supply the connection string
through the test process environment after provisioning an owned disposable target. It applies
and rolls back migrations and writes synthetic rows, so never point it at development or retained
data. The test does not create or delete the database; the caller owns provisioning and cleanup.

## Layout

```text
Tests/
├── Unit/
│   ├── DispatcherMappingTests.cs
│   ├── DurableMessagePrunerServiceTests.cs
│   ├── GroupResolverTests.cs
│   ├── InboundAttachmentServiceTests.cs
│   ├── InboundMessageQueueTests.cs
│   ├── InboundPollVoteTests.cs
│   ├── InboundSubscriberRegistryTests.cs
│   ├── MessageGatewayTests.cs
│   ├── SignalizrClientConfigTests.cs
│   ├── SignalizrClientExtensionsTests.cs
│   ├── SignalizrMetricsTests.cs
│   └── SubscriberConfigValidatorTests.cs
├── Integration/
│   ├── GroupNameMigrationTests.cs
│   ├── PersistenceModelTests.cs
│   ├── GroupRestTests.cs
│   ├── InboundGrpcServiceTests.cs
│   ├── SignalizrClientTransportTests.cs
│   └── SignalizrMcpTests.cs
└── Fakes/
    ├── FakeGroupResolver.cs
    ├── FakeMcpMessageGateway.cs
    └── FakeOperatorNotifier.cs
```

## Run

From the repository root, when you intend to execute the suite:

```powershell
dotnet test --project src/CasCap.Backend.Tests/CasCap.Backend.Tests.csproj
```

For the consumer-facing semantics behind these cases, read the
[delivery contract](../../README.md#receiving) and [MCP guide](../../docs/mcp.md).

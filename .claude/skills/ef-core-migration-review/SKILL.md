---
name: ef-core-migration-review
description: This skill should be used when a developer asks Claude to generate, modify, or review an EF Core migration file. Trigger phrases include: "add a migration", "review this migration", "generate EF migration", "is this migration safe to deploy", "rename a column", "alter a table". When any of these phrases appear — or when a migration file (*.cs inside a Migrations/ directory) is visible in context — activate this skill and walk the safety checklist before producing or approving any migration output. Do not skip the checklist. EF Core migrations are deceptively simple to generate and destructive to apply incorrectly: a single missed detail can lock a production table for hours or silently drop a column.
---

# Claude Skill: EF Core Migration Review

## When to use this skill

Activate this skill any time the conversation involves creating, editing, merging, or deploying an EF Core migration. The most common entry points: a developer runs `dotnet ef migrations add` and pastes the output for review, a PR contains files in a `Migrations/` directory, or someone asks whether a schema change is safe to apply. In all three cases, walk the checklist before producing or approving any output.

Also activate for upstream planning conversations — "I need to rename the `Orders.Status` column" or "how do I add a non-nullable column to a 50-million-row table" — because the correct answer depends on migration mechanics, not just SQL intent. What looks like a naming question is often a data-loss question in disguise.

Use it to diagnose migration failures in staging or production. If a migration timed out, triggered a lock wait, or left the database in a partially-applied state, this skill provides the vocabulary and patterns to reconstruct what went wrong and produce a safe remediation path — whether that means a compensating migration, a manual rollback script, or a batched background job.

Also activate when a developer asks about seeding data, calling `context.Database.EnsureCreated()`, or initializing test databases via `WebApplicationFactory`. These are migration-adjacent choices that establish patterns incompatible with migrations if left unchecked; catching them early prevents schema management conflicts later in the project.

## The five failure modes

EF Core migrations look safe because they compile. They are not. The scaffold is mechanical; it cannot distinguish "drop and recreate" from "rename", has no knowledge of table cardinality, and never validates that `Down()` works. These five failure modes account for the majority of production incidents caused by EF Core migrations.

**1. Destructive operations disguised as renames.**
EF Core has no native rename detection. When you rename a C# property, the scaffolder emits `DropColumn` + `AddColumn`. The column data is silently destroyed before anyone notices. The generated migration compiles cleanly and gives no warning.
```csharp
// Generated for a property rename — data loss
migrationBuilder.DropColumn(name: "Status", table: "Orders");
migrationBuilder.AddColumn<string>(name: "OrderStatus", table: "Orders", nullable: false, defaultValue: "");
```

**2. Non-nullable columns added without a meaningful default.**
Adding a non-nullable column to a non-empty table requires a default or a backfill plan. EF Core's scaffolder supplies an empty string or `0`, which silently poisons all existing rows with a sentinel value that will never be corrected.
```csharp
// Generated — empty string applied to all existing rows
migrationBuilder.AddColumn<string>(name: "Region", table: "Customers", nullable: false, defaultValue: "");
```

**3. Missing or wrong `Down()` method.**
The scaffolder sometimes emits an empty or incomplete `Down()`. Under incident pressure, a broken `Down()` means writing SQL by hand against a live database while the on-call page is open. Every migration that reaches any shared environment needs a tested rollback path before it merges.
```csharp
// Generated with empty Down — no rollback path exists
protected override void Down(MigrationBuilder migrationBuilder)
{
    // scaffold left this empty
}
```

**4. Index operations that lock large tables.**
`migrationBuilder.CreateIndex(...)` maps to a blocking `CREATE INDEX`. On a table with millions of rows and concurrent writes, this acquires a table-level lock for the full index build — potentially minutes to hours with no writes permitted.
```csharp
// Generated — blocking on large tables
migrationBuilder.CreateIndex(name: "IX_Orders_CustomerId", table: "Orders", column: "CustomerId");
```

**5. Data migration mixed into schema migration.**
`migrationBuilder.Sql("UPDATE ...")` inside a schema migration holds the schema-change transaction open for the full update duration. If the data update is slow, competing writes are blocked. If either operation fails mid-run, partial state can persist depending on the provider and whether `suppressTransaction` is set.
```csharp
// Mixes data and schema concerns in one transaction
migrationBuilder.Sql("UPDATE \"Orders\" SET \"OrderStatus\" = 'Pending' WHERE \"OrderStatus\" IS NULL;");
```

## The review checklist

Walk every item before approving or committing a migration. Each item is a question, what to look for, and the corrected pattern where the bad pattern is non-obvious.

1. **Column rename appears as DropColumn + AddColumn?**
   Scan for paired `DropColumn`/`AddColumn` on the same table with different column names. Replace with `RenameColumn` — maps to `sp_rename` on SQL Server and `ALTER TABLE ... RENAME COLUMN` on PostgreSQL 10+.
```csharp
// Bad — data loss
migrationBuilder.DropColumn(name: "Status", table: "Orders");
migrationBuilder.AddColumn<string>(name: "OrderStatus", table: "Orders", nullable: false, defaultValue: "");

// Correct
migrationBuilder.RenameColumn(name: "Status", table: "Orders", newName: "OrderStatus");
```

2. **New non-nullable columns carry a `defaultValue` or `defaultValueSql`?**
   Any `AddColumn` with `nullable: false` must carry a meaningful default. The scaffolder's empty string or `0` applies silently but poisons all existing rows. If the column requires real data, use the three-step backfill pattern — see [Backfill pattern](#backfill-pattern-for-new-non-nullable-columns).
```csharp
// Bad — empty default poisons every existing row
migrationBuilder.AddColumn<string>(name: "Region", table: "Customers", nullable: false, defaultValue: "");

// Better — nullable first, backfill, then alter to non-nullable in a later migration
migrationBuilder.AddColumn<string>(name: "Region", table: "Customers", nullable: true, defaultValue: null);
```

3. **`Down()` is implemented and symmetric?**
   Read `Down()` and mentally reverse `Up()`. Every `AddColumn` needs a matching `DropColumn`; every `CreateTable` needs a `DropTable`; every `CreateIndex` needs a `DropIndex`. An empty `Down()` means rollback has never been thought through. Verify by running `dotnet ef database update <PreviousMigration>` on a test environment after applying forward — confirm it completes without errors before merging.

4. **Index creation on a large table?**
   If the target table exceeds ~1M rows, a blocking `CreateIndex` will stall writes for the full build duration. Confirm row count in staging before the deploy window. Replace with the provider-specific online/concurrent pattern — see [Online/concurrent index pattern](#onlineconcurrent-index-pattern).
```csharp
// Bad — blocking on any table at scale
migrationBuilder.CreateIndex(name: "IX_Orders_CustomerId", table: "Orders", column: "CustomerId");

// Replace with provider-specific online/concurrent call — see dedicated section below
```

5. **`migrationBuilder.Sql()` used for data changes inside a schema migration?**
   Data `UPDATE`/`INSERT` inside a schema migration holds the schema lock for the full update duration and conflates two independent concerns. Extract to a separate migration that runs after the schema is stable, or to a background job that can be retried without touching schema state.
```csharp
// Bad — data update inside schema migration holds lock for full UPDATE duration
migrationBuilder.AddColumn<string>(name: "OrderStatus", table: "Orders", nullable: true);
migrationBuilder.Sql("UPDATE \"Orders\" SET \"OrderStatus\" = 'Pending' WHERE \"OrderStatus\" IS NULL;");

// Correct — schema change only; data backfill in a subsequent migration or background job
migrationBuilder.AddColumn<string>(name: "OrderStatus", table: "Orders", nullable: true);
```

6. **FK changes ordered correctly?**
   EF Core scaffolds FK changes in the correct order automatically, but hand-edited migrations frequently break this. The constraint-safe order is: drop FK → modify column → re-add FK. Reversing any step causes a constraint violation error at deploy time.
```csharp
// Bad — column change before FK drop triggers constraint error
migrationBuilder.AlterColumn<long>("CustomerId", "Orders", nullable: false, ...);
migrationBuilder.DropForeignKey("FK_Orders_Customers_CustomerId", "Orders");

// Correct
migrationBuilder.DropForeignKey("FK_Orders_Customers_CustomerId", "Orders");
migrationBuilder.AlterColumn<long>("CustomerId", "Orders", nullable: false, ...);
migrationBuilder.AddForeignKey("FK_Orders_Customers_CustomerId", "Orders", "CustomerId", "Customers", principalColumn: "Id");
```

7. **Environment-specific data dependencies?**
   Migrations that reference hardcoded row IDs (`WHERE RoleId = 3`) or seeded data that differs across environments will fail where that data does not exist or carries a different primary key. Replace hardcoded values with subqueries that resolve the identity at runtime, or move the dependency to post-migration seeding logic.
```csharp
// Bad — hardcoded ID breaks in any environment where RoleId != 3
migrationBuilder.Sql("INSERT INTO UserRoles (UserId, RoleId) SELECT Id, 3 FROM Users WHERE IsAdmin = 1;");

// Better — resolve the role by name, not by assumed ID
migrationBuilder.Sql("INSERT INTO UserRoles (UserId, RoleId) SELECT u.Id, r.Id FROM Users u CROSS JOIN Roles r WHERE u.IsAdmin = 1 AND r.Name = 'Admin';");
```

## Generating a safe migration

```bash
dotnet ef migrations add AddOrderStatusColumn \
  --project src/MyApp.Data \
  --startup-project src/MyApp.Api \
  --output-dir Migrations
```

Do not commit the generated files immediately. Open the `*.cs` file and read every line of `Up()` and `Down()`. Then open `Migrations/<DbContext>ModelSnapshot.cs` and diff it against the prior version to confirm the snapshot reflects only the intended change — no spurious diffs from unmerged model edits on other branches. Every column, index, and constraint in the snapshot diff is a production change.

Generate and review the SQL that will actually execute before opening the PR:

```bash
dotnet ef migrations script <PreviousMigration> <NewMigration> --idempotent \
  --project src/MyApp.Data \
  --startup-project src/MyApp.Api
```

The `--idempotent` flag emits `IF NOT EXISTS` / `IF EXISTS` guards, making the script safe to re-run in CI pipelines. Reading the raw SQL exposes type mappings, collation settings, and default expressions that the C# migration API abstracts away. See [learn.microsoft.com/ef/core/managing-schemas/migrations/applying](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/applying).

Before deploying to any environment, verify which migrations have already been applied:

```bash
dotnet ef migrations list \
  --project src/MyApp.Data \
  --startup-project src/MyApp.Api
```

This prints each migration name alongside its applied state (`[applied]` or `[pending]`), preventing the common mistake of deploying to a database that is further behind than expected.

## Online/concurrent index pattern

EF Core's default `CreateIndex` emits a blocking `CREATE INDEX` statement. On large tables under active write load, this stalls all concurrent writes for the full index build duration. Replace the scaffolded call with a provider-specific alternative.

**SQL Server — requires Enterprise or Developer edition:**
```csharp
// Remove the generated CreateIndex call entirely, replace with:
migrationBuilder.Sql(
    "CREATE INDEX IX_Orders_CustomerId ON dbo.Orders (CustomerId) WITH (ONLINE = ON);"
);
```
`ONLINE = ON` is not available in Standard or Express editions. Verify the edition with `SELECT SERVERPROPERTY('Edition')` before deploying. Even with `ONLINE = ON`, a schema-modification lock (Sch-M) is held briefly at the start and end of the build; schedule this during a low-traffic window for those moments.

**PostgreSQL — available on all editions:**
```csharp
// Remove the generated CreateIndex call entirely, replace with:
migrationBuilder.Sql(
    "CREATE INDEX CONCURRENTLY \"IX_Orders_CustomerId\" ON \"Orders\" (\"CustomerId\");",
    suppressTransaction: true
);
```
`suppressTransaction: true` is mandatory. Without it, EF Core wraps the statement in a transaction and PostgreSQL raises `ERROR: CREATE INDEX CONCURRENTLY cannot run inside a transaction block`. See [Npgsql EF Core provider docs](https://www.npgsql.org/efcore/).

Update `Down()` to match: replace the generated `DropIndex` call with `migrationBuilder.Sql("DROP INDEX CONCURRENTLY \"IX_Orders_CustomerId\";", suppressTransaction: true)`.

## Backfill pattern for new non-nullable columns

Adding a non-nullable column to a populated table requires three migrations deployed in sequence. Never collapse them — each step is independently rollback-safe and can be verified before the next is applied.

**Migration 1 — add the column as nullable:**
```csharp
migrationBuilder.AddColumn<string>(
    name: "Region",
    table: "Customers",
    nullable: true,
    defaultValue: null);
```

**Migration 2 — backfill existing rows:**
```csharp
// Safe for small tables; use a batched background job for large ones
migrationBuilder.Sql(
    "UPDATE \"Customers\" SET \"Region\" = 'UNKNOWN' WHERE \"Region\" IS NULL;");
```
For large tables, skip the in-migration `UPDATE`. Run a background job that processes rows in fixed-size batches instead. Verify completion with `SELECT COUNT(*) FROM "Customers" WHERE "Region" IS NULL` before proceeding to Migration 3.

**Migration 3 — alter to non-nullable:**
```csharp
migrationBuilder.AlterColumn<string>(
    name: "Region",
    table: "Customers",
    nullable: false,
    defaultValue: "UNKNOWN",
    oldClrType: typeof(string),
    oldNullable: true);
```

Deploy Migration 1, confirm zero nulls remain, then deploy Migration 3. Never merge all three into a single migration and never skip Migration 2.

## Anti-patterns to avoid

- **Editing a migration after it's been applied to any environment.** The `__EFMigrationsHistory` table records it as applied; the model snapshot and database schema will silently diverge, and every subsequent scaffolded migration inherits the wrong baseline.
- **Squashing migrations on a shared branch.** Anyone who already applied the pre-squash migrations will have a history mismatch. Squash only on branches that have never been applied outside a single developer's local database.
- **Calling `Database.EnsureCreated()` alongside migrations.** `EnsureCreated` bypasses `__EFMigrationsHistory` entirely. The two mechanisms are mutually exclusive — use one or the other, never both in the same application.
- **Auto-applying migrations on app startup in production.** Startup migration runs are unreviewed, race with horizontal scale-out, and block app boot until complete. Use a dedicated deployment step: `dotnet ef database update` or an idempotent SQL script.
- **Generating migrations against a stale model snapshot.** Merge or rebase the latest `*ModelSnapshot.cs` before running `migrations add`. A stale snapshot embeds other developers' pending model edits into your migration, creating false diffs and dependency conflicts on the next merge.

## Verification checklist

Before merging the PR:

1. The `*.Designer.cs` file is committed alongside the `*.cs` migration file — without it, future scaffolding has an incomplete history.
2. `dotnet ef migrations script` SQL reviewed by at least one engineer who did not author the migration.
3. Migration applied cleanly against a restored copy of production data, not just an empty development database.
4. Rollback verified: `dotnet ef database update <PreviousMigration>` executed on a test environment after applying forward.
5. Application code that depends on the new schema deploys *after* the migration completes — not in the same atomic deployment step unless the migration is fully backward-compatible with the previous application version.
6. If the migration uses `suppressTransaction: true` (e.g., `CREATE INDEX CONCURRENTLY`), confirm the deployment pipeline does not wrap the migration step in an outer transaction that would silently negate the flag.

## Common pitfalls

**Out-of-sync model snapshot.** If two developers add migrations on separate branches and both merge to main, the second merge embeds the first developer's model changes inside the second migration file. The scaffold is wrong and will produce phantom diffs in every subsequent migration. Always rebase onto main and regenerate the migration before opening a PR. On EF Core 8+, `dotnet ef migrations has-pending-model-changes` reports whether the current model is out of sync with the latest migration — run it as a CI check to catch this before review.

**Provider-specific migrations fail silently when switching providers.** Migrations generated against SQL Server use SQL Server type mappings, collations, and sequence syntax. Switching the registered provider — even to SQLite for integration tests — causes schema mismatches or runtime errors unless you maintain a separate migration history per provider using `--context` and provider-specific `DbContext` registrations in a dedicated class library.

**Long-running migrations time out in deployment tooling.** Default command timeouts in Azure DevOps release tasks and GitHub Actions `run` steps are commonly 30–60 seconds. A migration that rebuilds a large index or backfills millions of rows will be killed mid-execution, leaving the database in a partially-applied state. Pass `--command-timeout <seconds>` to `dotnet ef database update`, or configure `options.CommandTimeout(seconds)` on the `DbContextOptionsBuilder` for the migration `DbContext`.

**`ValueGeneratedOnAdd` changes don't emit a migration.** Removing or adding `[DatabaseGenerated(DatabaseGeneratedOption.Identity)]` (or the Fluent API equivalent `ValueGeneratedOnAdd()`) changes how EF Core handles inserts at runtime but produces no migration. The database column definition is unchanged; the ORM simply starts or stops sending the value. This causes silent duplicate-key errors or identity gaps depending on which direction the change goes.

**Shadow properties flicker across merges.** EF Core infers shadow foreign key columns from navigation properties declared on entity classes. When one branch adds a navigation and another removes it, the shadow property appears and disappears from the model snapshot across merges, generating spurious `AddColumn`/`DropColumn` pairs in otherwise unrelated migrations. If unexpected columns appear in a generated migration, audit shadow properties with `context.Model.GetEntityTypes().SelectMany(e => e.GetProperties()).Where(p => p.IsShadowProperty())` before raising a PR.
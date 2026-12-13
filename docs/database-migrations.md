# Changing the database

Every module shares one PostgreSQL database, `ManagementDb`, in
[`src/TenebrousLands.Management.Data`](../src/TenebrousLands.Management.Data/). Each module keeps its tables in its own
folder there, such as `Fishing/`, and `ManagementDb` adds them in `OnModelCreating`. The migrations live in that
project's `Migrations/` folder; the API applies them when it starts, if `Database:MigrateOnStartup` is `true`.

## Adding a migration

Change the records or the mapping first (for the fishing module, `FishRecord.cs` or `FishingModel.cs`). Then, from the
repository root, restore the `dotnet ef` tool once per clone:

```powershell
dotnet tool restore
```

Make the migration with your own name in place of `<Name>`, such as `FishSpawnRate`. The migrations are in the Data
project, and the API is the project `dotnet ef` starts to read the settings:

```powershell
dotnet ef migrations add <Name> --project src/TenebrousLands.Management.Data --startup-project src/TenebrousLands.Management.Api
```

It prints `Done.` and adds two files and a changed `ManagementDbModelSnapshot.cs` under `Migrations/`. Read the new
migration before keeping it. `dotnet ef` builds both projects first, so a build error stops it before anything is
written. If it prints only `Build failed.` while the API is running, the running API holds its files: stop it
(Ctrl+C in its terminal) and run the command again.

## Checking it

`dotnet test` migrates a fresh PostgreSQL in Docker from nothing, so it runs every migration. To check that no change
to the model is missing a migration:

```powershell
dotnet ef migrations has-pending-model-changes --project src/TenebrousLands.Management.Data --startup-project src/TenebrousLands.Management.Api
```

It prints `No changes have been made to the model since the last migration.` when there is nothing to add.

## A new module's tables

Put the module's records and a `<Module>Model.cs` with an `Add<Module>(this ModelBuilder)` method in a new folder of
the Data project, add an `internal` `DbSet` for each record and the `Add<Module>` call to `ManagementDb`, and add a
migration as above. Give the tables names that start with the module's, so they are easy to tell apart in one
database.

The API never sees those tables. Give the module an `I<Module>Repository` interface that takes and returns the
module's Contracts classes, an `internal` class that implements it on `ManagementDb`, and register the pair in
`AddManagementData` in `ManagementDataSetup.cs`. The endpoints take the interface as a parameter.

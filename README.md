# ICS SQL COMPARE 1.0

A Windows desktop tool that compares two SQL Server databases and writes the
migration script that turns one into the other.

| | |
| --- | --- |
| Product name | ICS SQL COMPARE |
| Version | 1.0.0 (assembly, file and informational version) |
| Executable | `IcsSqlCompare.exe` |
| Solution | `SchemaCompare.sln` (project and folder names kept) |

The version and product name live in `Directory.Build.props` at the root, so
every assembly reports the same values. The window title is
`ICS SQL COMPARE 1.0`.

## Requirements

- Windows 10/11
- To build: Visual Studio 2022 (17.8+) with the **.NET desktop development** workload,
  or the .NET 8 SDK plus the .NET Framework 4.8 targeting pack
- To run the published exe: nothing extra for the `net48` build; the .NET 8
  build needs the .NET 8 Desktop Runtime (x64)

## Build and run

Visual Studio: open `SchemaCompare.sln`, set **SchemaCompare.App** as the startup
project, press F5. Both targets are built: `net8.0-windows` (default) and `net48`.

Command line:

```
dotnet build SchemaCompare.sln -c Release
dotnet run --project src/SchemaCompare.App -f net8.0-windows
dotnet test tests/SchemaCompare.Core.Tests
```

Publish a folder you can copy to another machine (`IcsSqlCompare.exe` ends up in
the output folder):

```
dotnet publish src/SchemaCompare.App -c Release -f net8.0-windows -r win-x64 --self-contained false -o dist
```

The window opens on a built-in demo pair of databases (CityLand Prod vs Test),
so there is something to look at before you point it at a real server.

If the window fails to open, a dialog shows the full error text and stack trace.
Copy that text when reporting the problem; it names the exact line.

## Projects

| Project | Target | What it does |
| --- | --- | --- |
| `SchemaCompare.Core` | netstandard2.0 | Schema model, the comparison engine, dependency ordering and sync-script generation. No UI, no SQL Server dependency. |
| `SchemaCompare.Data.SqlServer` | netstandard2.0 | Reads a live database through `sys.*` catalog views and `OBJECT_DEFINITION`. |
| `SchemaCompare.Desktop.Core` | netstandard2.0 | View-models, settings and theme service. Testable, no WPF types. |
| `SchemaCompare.App` | net8.0-windows;net48 | The WPF window, theme dictionaries, connection fields. |
| `SchemaCompare.Cli` | net8.0 | Console runner: `schemacompare --demo` prints the diff and the script. |
| `SchemaCompare.Core.Tests` | net8.0 | 46 xunit tests over in-memory models. |

## What the comparison covers

Tables, columns (type, length, precision, scale, nullability, identity, computed
expression, collation, default), primary keys, unique constraints, foreign keys
(with their action clauses), indexes (including included columns and filters),
check constraints, views, stored procedures, functions, triggers, sequences and
synonyms.

Object bodies (views, procedures, functions, triggers) are compared after
normalizing whitespace and comments, so a reformatted body is not reported as a
change.

## The sync script

Differences are ordered by execution phase so the script can run top to bottom:
drop dependent objects, create new tables, alter columns, then indexes,
constraints, programmable objects, and finally drops. Destructive statements are
flagged, and every statement is a separate row you can untick before saving.

Nothing is ever executed by the app. You review the script, edit it, and run it
yourself. Applying it from inside the tool is not wired yet.

## Not in this build

- Data comparison (the *Data* tab is a placeholder). Only schema is compared.
- Snapshots and history (tabs are placeholders).
- Applying the script to a target database from inside the app.
- Object-level filters, ignore rules, and a report export other than the `.sql` file.

## Layout of the window

Top bar: object type tabs, theme switch, export. Left rail: sections. Connection
cards for source and target with the Compare button. Below that: the differences
list with filter chips, the two DDL panes side by side, the change table for the
selected object, and the script drawer at the bottom.

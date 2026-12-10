# ICS SQL COMPARE 1.3.2

A Windows desktop tool that compares two SQL Server databases and writes the
migration script that turns one into the other.

| | |
| --- | --- |
| Product name | ICS SQL COMPARE |
| Version | 1.3.2 (assembly, file and informational version) |
| Executable | `IcsSqlCompare.exe` |
| Solution | `SchemaCompare.sln` (project and folder names kept) |

The version and product name live in `Directory.Build.props` at the root, so
every assembly reports the same values, and `ProductInfo` in `SchemaCompare.Core`
is the one place the window title, the command line, the reports and the error
dialog read the version from.

## What is new in 1.4.0

- **The connect header no longer collides.** The theme switch used to sit on top of the ACCENT
  label. The brand and the accent cluster are now two columns of one grid, so they cannot overlap
  at any window width.
- **The saved-connection list shows the name you gave it.** The dropdown was bound to the type name;
  it now shows the saved connection's own short caption.
- **The count badges are visible in the light theme.** They were drawn in a colour that matched the
  card behind them. They now use the theme's own badge colours, including when a filter is on.
- **The object list is grouped by type**, with a header per type and its count. Click a header to
  fold that type away; folded types stay folded while you type in the search box or change a filter.
- **The source/target bar is now about switching databases.** The database name is the big control
  on each side: click it and pick from the databases that actually exist on that server. The Compare
  button is larger, shows the last comparison summary and the F5 hint, and turns into "Compare again"
  when you change a database after comparing.
- **A real progress screen.** The card counts planned steps (two database reads of known phases plus
  the compare) and shows a percentage from that count, not a guess.
- **The apply confirmation is part of the app.** It replaces the Windows message box: it names the
  target, lists the first statements in plain words, says how many are destructive and what the
  rollback promise is, and its button reads "Apply N statements".

## What is new in 1.3.2

- **The app opens again.** 1.3.1 threw XamlParseException on launch, before the connect screen was
  drawn: "Cannot find resource named 'TextBox.Bare'". The new ComboBox template used that style at
  the top of `Themes/Controls.xaml` while the style itself was defined further down the same
  dictionary, and a StaticResource only sees keys defined above it. The style now sits above its
  first use. Nothing else about 1.3.1 changed.
- **The XAML test now checks resource order and scope, not just existence.** `XamlIntegrityTests`
  walks every XAML file in document order and resolves every `{StaticResource}` against the keys
  defined above it in its own dictionary plus the dictionaries merged into `Application.Resources`,
  and every `{DynamicResource}` against the app dictionaries and the two skin dictionaries. A key
  that is missing, used too early, or only reachable from a skin fails the build with the file and
  line. A second check fails the build if `Dark.xaml` and `Light.xaml` stop defining the same keys.
  Run against the 1.3.1 source, this test reports exactly the launch crash.

## What was new in 1.3.1

- **A comparison no longer dies on an optional catalog object.** If the server or the login cannot
  read `sys.sequences` (SQL Server 2012 and older have no such view), the sequence reader is skipped
  instead of throwing. The comparison carries on with every other type, the Sequences pill is greyed
  out and disabled, and its tooltip and the status line say what was skipped and why. The same
  treatment covers the other optional parts of the read (synonyms, indexes, constraints, triggers).
  Only the mandatory column read can still stop a comparison, because nothing meaningful can be
  compared without columns.
- **The connect strip at the top of the main window sizes to its content.** It was a fixed height
  and the fields, the Windows-auth checkbox and the user box overlapped the card edge; it is now
  Auto height with sensible minimums, and it stays readable at the smallest window size.
- **Empty panels explain themselves.** After a failed or empty comparison the object list and both
  DDL panes show a short explanation instead of sitting blank.
- **Combo boxes and password boxes are fully themed.** The saved-connection picker and the Database
  picker used to paint with the system light background while the text stayed light; both are now
  explicitly templated (button chrome, chevron, popup, items, hover, selection) in light and dark,
  and so are PasswordBox, the login toggle buttons and the Test connection buttons.
- **Light theme is the default.** A fresh install opens light with a day/night toggle on the connect
  screen and the main window; the choice persists.
- **The middle and drawer rows are proportional.** The object/diff area and the script drawer share
  the height 3:2 (drawer capped at 216 px) so nothing is clipped at 1160x700.

## What was new in 1.3.0

- **The object type filter bar.** A row of pills under the title bar - Tables, Views, Procedures,
  Functions, Indexes, Sequences, Synonyms - each with the number of changed objects of that type.
  The pills are not cosmetic: the reader only queries the types that are ticked, the comparer only
  looks at what was read, and the object list and the sync script can only contain those types.
  Switching a type off is answered instantly from the schemas already in hand; switching one on
  that the last read skipped reads the databases again, because that data was never fetched.
- **Search box** next to the pills narrows the object list by name.
- **Glass layout.** Dark navy base with three soft light sources, translucent rounded panels with a
  1px light edge, accent gradient pills, and a scope line in the script drawer so the filter can
  never be a guess. Light theme carries the same surfaces in light values.
- **Dead controls removed.** The five decorative icons in the left rail (none of them did anything)
  and the duplicated comparison summary next to the theme switch are gone.
- **One version number.** The window title, the HTML report footer, the command line banner and its
  report notes, and the error dialog all read `ProductInfo.Version`; a test fails the build if a
  hand-typed version comes back. The DPAPI entropy string is deliberately left at its original text:
  it is the key material for already-saved passwords, not a version label.

## What was new in 1.2.0

- **Connect screen rebuilt** as one compact screen with both sides visible: server, login,
  user, password and database for source and target next to each other, a per-side picker of
  remembered connections, a **Swap sides** button, and the accent picker in the header.
- **Accent colour**: six accents, applied to buttons, selections and highlights, saved in
  `settings.ini` and restored on the next launch (works with both the dark and light skin).
- **Login details are kept**: server, authentication mode, user name and database are saved on
  every connect and every close, and the password is stored DPAPI-protected for the current
  Windows account only.
- **The demo button is gone** from the shipped screens. The demo data is still reachable from
  the command line with `--demo` for support work.
- **App icon**: a multi-size `app.ico` (16 to 256 px) wired as the executable icon, the window
  icon and the taskbar icon.
- **Fix: databases with indexed views, indexes on computed columns or filtered indexes.** Every
  connection the app opens now runs `SET ARITHABORT ON; SET ANSI_NULLS ON;
  SET QUOTED_IDENTIFIER ON; SET ANSI_PADDING ON; SET ANSI_WARNINGS ON;
  SET CONCAT_NULL_YIELDS_NULL ON; SET NUMERIC_ROUNDABORT OFF;` before any query, so a compare no
  longer fails with "SELECT failed because the following SET options have incorrect settings:
  'ARITHABORT'". Covered by real-server tests that build exactly that shape of database.
- **Readable failures**: the status bar keeps one short line, shows the full message on a second
  line and in its tooltip, and writes the whole exception to
  `%AppData%\ICS SQL COMPARE\logs\error-<timestamp>.log`.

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

The release zip carries **one** build: the `net48` folder, which runs on Windows 10/11 with nothing
installed. The .NET 8 build is not in the zip on purpose; produce it with the `-f net8.0-windows`
publish command above when you want it.

The app opens on the connect window. To look at the built-in demo pair of databases
(CityLand Prod vs Test) without a server, run the command line with `--demo`
(`dotnet run --project src/SchemaCompare.Cli -- demo`).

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
| `SchemaCompare.Core.Tests` | net8.0 | 106 xunit tests over in-memory models, including the XAML integrity and version checks. |

## What the comparison covers

Tables, columns (type, length, precision, scale, nullability, identity, computed
expression, collation, default), primary keys, unique constraints, foreign keys
(with their action clauses), indexes (including included columns and filters),
check constraints, views, stored procedures, functions, triggers, sequences and
synonyms.

Object bodies (views, procedures, functions, triggers) are compared after
normalizing whitespace and comments, so a reformatted body is not reported as a
change.

## Data comparison

The **Data** tab compares the rows of every table that exists on both sides.

- Rows are matched on the table's primary key. When a table has no primary key the
  closest unique index is used instead (narrowest first, non-nullable columns only,
  no filtered indexes), and the window says so on the table it applied to. A table
  with neither is listed as skipped with the reason, never compared silently.
- A row only in the source becomes an `INSERT`, a row only in the target becomes a
  `DELETE`, and a row present in both with different values becomes an `UPDATE` that
  sets only the columns that differ.
- Identity, computed and `rowversion` columns are never compared or scripted; the
  table's notes say which columns were left out.
- Values are written as T-SQL literals that keep their meaning: unicode strings get
  an `N` prefix, binary becomes `0x...`, dates and GUIDs are wrapped in `CAST` so the
  script does not depend on the server's language or date format.
- Deletes run first (children before parents), then inserts (parents before children),
  then updates, all inside the same reviewable statement list as the schema script.
- A value that cannot be scripted safely (an unsupported type, a huge blob, a null
  key) becomes a `manual:` line with the reason instead of a wrong statement.

Limits per comparison (all in `DataCompareOptions`): 20,000 rows per table per side,
5,000 statements per table, 1 MB per literal. A table that hits the row limit is
marked truncated so the counts are known to be a lower bound.

## The sync script

Differences are ordered by execution phase so the script can run top to bottom:
drop dependent objects, create new tables, alter columns, then indexes,
constraints, programmable objects, and finally drops. Destructive statements are
flagged, and every statement is a separate row you can untick before saving.

The app never runs anything on its own. The script is always written for review first, and applying
it is a separate step that asks for confirmation, takes a backup and runs inside one transaction.

## Not in this build

- Data comparison of views.
- Per-object include/exclude lists (the filter works by object type, not by name) and ignore rules.
- A saved "compare profile" that restores a whole session in one click.

## Layout of the window

Top bar: object type tabs, theme switch, export. Left rail: sections. Connection
cards for source and target with the Compare button. Below that: the differences
list with filter chips, the two DDL panes side by side, the change table for the
selected object, and the script drawer at the bottom.

## What is new since 1.0

### Connect screen (new)
The app now opens on a Connect window instead of the demo.

- Server, authentication (Windows or SQL Server), user and password for the source and the target.
- **Load list** reads the database names from the server itself, so a name that does not exist can
  never be picked.
- **Test connection** runs a real login and explains the failure in plain words: server not found,
  login rejected, database not reachable, timeout, or an untrusted certificate.
- The last connections are remembered (up to six) and offered back at the top of the window.
- **Remember password** stores the password encrypted with Windows DPAPI (current user). The file
  lives in `%APPDATA%\ICS SQL COMPARE\settings.ini`. Because DPAPI is tied to the Windows account,
  copying that file to another PC (or another Windows user) does **not** give the password back; it
  simply has to be typed again there. Untick the box and nothing is stored at all.
- **Load demo instead** keeps the old sample comparison available for trying the UI without a server.

### Apply to target (new)
- Asks for confirmation, shows how many statements will run and how many are destructive.
- Optionally takes a full `BACKUP DATABASE` of the target first (the folder is on the SQL Server
  machine, not on the PC running the app). If the backup fails, nothing is applied.
- Runs every ticked statement inside **one transaction**. The first failure rolls everything back,
  so the target is never left half migrated.
- Writes a log to `%APPDATA%\ICS SQL COMPARE\logs\apply-<date>.log` containing the result of every
  statement and the script that ran, and saves a **rollback script** beside it (the same comparison
  with the two sides swapped) for undoing the change by hand.
- After a successful apply the app re-compares automatically, so the result is visible instead of
  assumed.

### Snapshots (new)
Save the source schema as a JSON file and compare against it later, even when the server is gone.
A snapshot is compared as the source side against a live target.

### History (new)
Every comparison and every apply is appended to `%APPDATA%\ICS SQL COMPARE\history.jsonl` and shown
newest first. The file is append-only: a crash can lose one line, never the whole history.

### Reports (new)
**Report** writes a single self-contained HTML file (no external CSS, no scripts, prints cleanly) or
a CSV that Excel opens directly. Both contain the summary, every difference with source and target
values, and optionally the generated script.

### Command line (new)
```
IcsSqlCompare.Cli compare --source "<conn>" --target "<conn>" [--script out.sql] [--report out.html] [--csv out.csv] [--fail-on-diff]
IcsSqlCompare.Cli data    --source "<conn>" --target "<conn>" [--script out.sql] [--report out.html] [--csv out.csv] [--fail-on-diff]
IcsSqlCompare.Cli test    --connection "<conn>"
IcsSqlCompare.Cli demo
```
Exit codes: `0` ran fine (nothing to do, or `--fail-on-diff` was not used), `1` differences found and
`--fail-on-diff` was used, `2` an error. This is what makes it usable as a CI gate.

### Fixed in 1.1.0
- The status bar theme label now follows the theme that was actually applied, not the click that
  changed it.
- The "Changes on the selected object" table no longer runs under the script drawer: it has a header
  row, trimmed cells with tooltips, and more height.
- A generated script no longer leaks its own header comment into a stored procedure, view, function
  or trigger body. SQL Server keeps a module's text from the first comment in the batch, so those
  modules now start their own batch. This was found by the real-server tests below, not by a unit test.


## Version 1.1.2 — the connect screen no longer crashes

**What went wrong.** 1.1.1 crashed the moment the connect window opened, with
`XamlParseException ... 'CheckBox' TargetType does not match type of element 'RadioButton'`.
The window applied the CheckBox style (`Check.Small`) to its RadioButtons and the TextBox style
(`TextBox.Field`) to its database ComboBoxes. WPF checks a style's `TargetType` when the element is
loaded, so the build stayed clean and the app still crashed on launch.

**The fix.**

- Two new styles with the right target type: `Radio.Small` (`TargetType="RadioButton"`, a small circle
  that follows the theme) and `ComboBox.Field` (`TargetType="ComboBox"`).
- Every XAML file was re-checked for the same class of mistake; nothing else was mismatched.

**The guard, so it cannot come back.** `tests/SchemaCompare.Core.Tests/XamlIntegrityTests.cs` reads
every `.xaml` file in the solution and fails the test run when:

| Check | The run-time crash it prevents |
| --- | --- |
| A `Style` is applied to an element of a different type (following `BasedOn` to the real type) | `XamlParseException: TargetType does not match` |
| A `{StaticResource}` / `{DynamicResource}` key is used but defined nowhere | `Cannot find resource named ...` |
| An event handler named in XAML (`Click`, `Loaded`, `PasswordChanged`, ...) has no method in the code-behind | `XamlParseException: handler not found` |
| An `x:Name` repeats in the same name scope | `XamlParseException: name already registered` |

The guard was verified by reintroducing the exact 1.1.1 mistake (a RadioButton on `Check.Small`): the
test failed and pointed at the line, and passed again once reverted. It covers every window:
main, connect, apply, snapshots and history, plus both theme dictionaries.

## Version 1.1.1 — two defects found by testing the real server

- **The backup never ran.** The backup statement used `STATS = 0`, which SQL Server rejects
  (`The value '0' is not within range for the STATS parameter`), so every apply with "take a backup
  first" would have stopped before running a single statement. It is `STATS = 10` now, and the backup
  is verified on a real server: the `.bak` file is written to the server's folder and
  `RESTORE VERIFYONLY` on it succeeds.
- **The rollback script is now proven end to end.** A real apply is run, then the generated rollback
  script is applied, and the target is compared against its pre-apply state and must match exactly.

## Real SQL Server tests

`tests/SchemaCompare.IntegrationTests` runs against a real SQL Server. Without the environment
variable the tests are reported as **skipped**, never as passed:

```
set ICS_SQL_CONNECTION=Server=.;User Id=sa;Password=***;TrustServerCertificate=true;Encrypt=false
dotnet test tests/SchemaCompare.IntegrationTests
```

What they do on the server, for real:

1. Create two databases and give them deliberately different schemas (missing column, different
   length and precision, missing default, missing check constraint, extra index, missing foreign key,
   different view, missing procedure, function, trigger and sequence).
2. Compare them, generate the script, run the script on the target, compare again and assert **zero
   differences**.
3. Seed rows that differ (insert / update / delete), compare the data, generate the data script, run
   it on the target, compare again and assert **zero row changes**.
4. Check that an update scripts only the changed columns.
5. Check the connection diagnostics: a wrong password must come back as a login failure, not as a
   raw exception, and the database list must contain the databases that exist.
6. Run the apply pipeline itself (`ScriptApplier` + `SqlScriptExecutor`) on a real database: a good
   script commits and leaves the two databases identical; a script whose last statement fails rolls
   everything back and the target is unchanged.
7. Apply a script, then apply the generated rollback script, and assert the target is back to exactly
   the shape it had before (compared schema against schema).

Test counts for 1.1.2: **94 unit tests** (including the four XAML integrity checks) and
**11 real-server integration tests**, all passing.

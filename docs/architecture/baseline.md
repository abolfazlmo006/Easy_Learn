# Pre-refactor build baseline

Recorded on 2026-12-08 from branch `feature/architecture-optimization`
(commit `00819bf`, before any architecture refactoring).

## Environment

| Item | Value |
| --- | --- |
| .NET SDK | 10.0.114 |
| Target framework | `net10.0` (all projects) |
| OS | Linux |
| Solution | `Easy_Learn.sln` |

## Build

Command:

```bash
dotnet build Easy_Learn.sln -v q 2>&1 | tee /tmp/baseline.log
```

Result:

| Metric | Value |
| --- | --- |
| Errors | 0 |
| Warnings | 758 |
| MSBuild elapsed | 00:00:11.17 (~11 s) |
| Exit code | 0 |

> Note: with `-v q` every warning line is emitted twice in the log, so raw
> `grep` counts are double the MSBuild total. The table below counts unique
> warning lines (758 total), which matches the MSBuild summary.

### Warnings by code

| Code | Count | Meaning |
| --- | ---: | --- |
| CS8618 | 386 | Non-nullable property/field uninitialized on constructor exit |
| CS8602 | 111 | Dereference of a possibly null reference |
| CS8604 | 82 | Possible null reference argument |
| CS8625 | 66 | Cannot convert null literal to non-nullable reference type |
| CS8601 | 51 | Possible null reference assignment |
| CS8603 | 18 | Possible null return |
| NU1903 | 16 | Package with known vulnerability (`AutoMapper` 16.2.0) |
| CS0108 | 16 | Member hides inherited member (missing `new`) |
| CS8620 | 4 | Nullability mismatch in generic argument |
| CS8765 | 3 | Nullability of parameter doesn't match overridden member |
| CS8619 | 2 | Nullability mismatch in assignment |
| CS8629 | 1 | Nullable value type may be null |
| CS0114 | 1 | Member hides inherited virtual member (missing `override`) |
| ASP0014 | 1 | Suggest top-level route registration instead of `UseEndpoints` |

### Warnings by project

| Project | Warnings |
| --- | ---: |
| `Easy_learn.WebApi` | 382 |
| `Easy_Learn.UI` | 291 |
| `Easy_Learn.Data` | 66 |
| `PersianTranslation` | 3 |
| Solution-level (NU1903 package advisories) | 16 |

The dominant category is nullable-reference warnings (CS8618 + CS8602 +
CS8604 + CS8625 + CS8601 + CS8603 + CS8620 + CS8765 + CS8619 + CS8629 ≈ 724).
The only security-relevant warning is NU1903 for `AutoMapper` 16.2.0
(two advisories: GHSA-6vhm-j9h7-f9gh and GHSA-gpwp-5797-mjff).

## Tests

Command:

```bash
dotnet test Easy_Learn.sln --no-build -v q
```

| Test project | Tests | Result |
| --- | ---: | --- |
| `tests/Easy_Learn.WebApi.Tests` | 1 | Passed (API smoke test, ~460 ms) |
| `tests/Easy_Learn.UI.Tests` | 0 | No tests discovered |

Total: 2 test projects, 1 test, 1 passing, 0 failing, 0 skipped.

## Package versions (per project)

There is no `Directory.Packages.props` yet; versions are recorded here as they
are declared today.

### `Easy_Learn.Data`

- Microsoft.AspNetCore.Identity.EntityFrameworkCore 10.0.14
- Microsoft.EntityFrameworkCore.Design 10.0.14
- Microsoft.EntityFrameworkCore.SqlServer 10.0.14
- Microsoft.EntityFrameworkCore.Tools 10.0.14
- System.Security.Cryptography.Pkcs 10.0.14

### `Easy_Learn.UI`

- AutoMapper 16.2.0
- LocalStorage 2.1.0
- Microsoft.VisualStudio.Web.CodeGeneration.Design 10.0.2
- Newtonsoft.Json 13.0.4
- NuGet.Packaging 7.9.0
- NuGet.Protocol 7.9.0
- Serilog.AspNetCore 10.0.0
- Serilog.Sinks.File 7.0.0
- System.IdentityModel.Tokens.Jwt 8.23.0
- System.Security.Cryptography.Pkcs 10.0.14

### `Easy_learn.WebApi`

- AutoMapper 16.2.0
- FluentValidation 12.2.0
- FluentValidation.DependencyInjectionExtensions 12.2.0
- Microsoft.AspNetCore.Authentication.JwtBearer 10.0.14
- Microsoft.AspNetCore.OpenApi 10.0.14
- Microsoft.EntityFrameworkCore 10.0.14
- Microsoft.EntityFrameworkCore.Design 10.0.14
- Microsoft.EntityFrameworkCore.SqlServer 10.0.14
- Microsoft.EntityFrameworkCore.Tools 10.0.14
- Serilog.AspNetCore 10.0.0
- Serilog.Sinks.File 7.0.0
- Swashbuckle.AspNetCore 10.3.1
- ProjectReference: `Easy_Learn.Data`, `PersianTranslation`

### `PersianTranslation`

- Microsoft.Extensions.Identity.Core 10.0.14

### `tests/Easy_Learn.UI.Tests`

- Microsoft.NET.Test.Sdk 17.14.1
- xunit 2.9.3
- xunit.runner.visualstudio 3.1.4
- Moq 4.20.72
- ProjectReference: `Easy_Learn.UI`

### `tests/Easy_Learn.WebApi.Tests`

- Microsoft.NET.Test.Sdk 17.14.1
- xunit 2.9.3
- xunit.runner.visualstudio 3.1.4
- Microsoft.AspNetCore.Mvc.Testing 10.0.14
- FluentAssertions 7.2.2
- ProjectReference: `Easy_learn.WebApi`

## How to compare against this baseline

Rebuild after a refactor and diff the warning summary:

```bash
dotnet build Easy_Learn.sln -v q 2>&1 | tee /tmp/after.log
grep -E 'warning [A-Z]+[0-9]+' /tmp/after.log | sort -u \
  | grep -oE 'warning [A-Z]+[0-9]+' | sort | uniq -c | sort -rn
dotnet test Easy_Learn.sln --no-build -v q
```

The goal of the refactor is not to change behavior: errors must stay at 0 and
the test count must not drop below 1 passing test.

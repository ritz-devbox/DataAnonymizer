# DataAnonymizer

Local-first, production-grade anonymization and encryption pipeline for structured data files
(CSV and Excel .xlsx). No cloud calls, no telemetry, and no external services.

## Goals

- Run entirely locally; handle highly confidential data safely.
- Deterministic anonymization (same input -> same output).
- Preserve analytics validity (joins, grouping, and aggregations).
- Encrypted, local-only token mapping for reversible tokenization.
- Clean Architecture: Presentation -> Application -> Domain -> Infrastructure.

## Architecture Overview

The solution follows Clean Architecture with strict dependency direction.

Presentation (CLI)
  - Parses input, validates arguments, and calls application services.
  - No business logic.

Application
  - Orchestrates the anonymization pipeline.
  - Builds anonymization plans from schema analysis + overrides.
  - Coordinates repository IO and mapping persistence.

Domain
  - Pure models and anonymization algorithms.
  - Schema analysis and format-preserving transformations.
  - Deterministic PRF for repeatable output.

Infrastructure
  - CSV/XLSX file repositories.
  - AES-GCM encryption.
  - Local encrypted mapping store.
  - Local key management (DPAPI on Windows).

## Project Structure

```
src/
  DataAnonymizer.Domain/
    Enums/
    Models/
    Services/
  DataAnonymizer.Application/
    Abstractions/
    Models/
    Services/
  DataAnonymizer.Infrastructure/
    Configuration/
    FileIO/
    Security/
    Storage/
  DataAnonymizer.Presentation.Cli/
    Controllers/
    Models/
```

## Core Flow

1. CLI parses arguments into `AnonymizationRequest`.
2. `AnonymizationService` reads the file via repository factory.
3. `SchemaAnalyzer` infers column types and suggests strategies.
4. `AnonymizationPlanBuilder` applies column overrides and header policy.
5. `ColumnAnonymizer` applies strategy per column:
   - Tokenization (reversible, deterministic)
   - Hashing (irreversible, deterministic)
   - Redaction (irreversible)
   - Noise injection (range-preserving for numerics/dates)
6. Output is written via repository factory.
7. Token mappings are saved locally and encrypted with AES-GCM.

## Determinism

Determinism is achieved by using an HMAC-based PRF seeded with:
- Column name
- Cell value
- A locally stored key per strategy

This guarantees consistent anonymization across runs for the same inputs.

## Security Model

Keys
  - Stored locally in `LocalApplicationData/DataAnonymizer/keys`.
  - Protected with DPAPI (CurrentUser scope) on Windows.

Mapping Store
  - Stored locally in `LocalApplicationData/DataAnonymizer/mappings`.
  - Encrypted with AES-GCM using a local key.
  - Contains only tokenization mappings (original -> token).

Logging
  - Centralized and non-PII.
  - Only counts and progress are logged.

## Supported Formats

- CSV
- Excel (.xlsx)

Repository selection is extension-based via `IFileRepositoryFactory`.

## CLI Usage

Build:
```
dotnet build DataAnonymizer.sln -c Release
```

Run:
```
dotnet run --project src/DataAnonymizer.Presentation.Cli -- -i input.csv -o output.csv
```

Examples:
```
dotnet run --project src/DataAnonymizer.Presentation.Cli -- -i input.csv -o output.csv --anonymize-headers
dotnet run --project src/DataAnonymizer.Presentation.Cli -- -i input.xlsx -o output.xlsx --noise 0.05
dotnet run --project src/DataAnonymizer.Presentation.Cli -- -i input.csv -o output.csv --strategy Email=Tokenization
```

Flags:
- `-i`, `--input`             Input file path (CSV or XLSX)
- `-o`, `--output`            Output file path
- `--anonymize-headers`       Rename headers to Field1, Field2, ...
- `--noise <percent>`         Numeric/date noise percent (default 0.05)
- `-s`, `--strategy`          Override per-column strategy (Column=Strategy)
- `-h`, `--help`              Show usage

Strategies:
- Tokenization
- Hashing
- Redaction
- NoiseInjection
- None

## Column Strategy Overrides

You can override schema-based suggestions:

```
--strategy Email=Tokenization
--strategy SSN=Redaction
--strategy Amount=NoiseInjection
```

Overrides are case-insensitive by column name.

## Schema Analysis Heuristics

The analyzer:
- Infers data types from sample rows.
- Detects PII-like patterns (email, SSN, phone).
- Recognizes identifier-like values (GUIDs).
- Suggests strategies based on names and value patterns.

Heuristics are deterministic and do not log raw values.

## Format Preservation

Tokenization and hashing preserve:
- Length
- Character classes (digit vs letter)
- Basic punctuation and whitespace

This preserves formatting for analytics and display stability.

## Mapping Store Notes

Mappings are only generated for tokenization.
Hashing, redaction, and noise injection are irreversible by design.

Mapping files are AES-GCM encrypted and stored as:

```
%LOCALAPPDATA%\DataAnonymizer\mappings\<DataSetId>.mapping
```

## Key Store Notes

Keys are stored locally:

```
%LOCALAPPDATA%\DataAnonymizer\keys\keystore.json
```

Keys are protected with DPAPI CurrentUser scope.
This is Windows-only. If you need cross-platform support,
replace `LocalKeyStore` with an OS-appropriate protector.

## Error Handling

- Input validation is enforced in controllers and services.
- Operations are cancellable with Ctrl+C.
- Errors are logged without data exposure.

## Extensibility

Add a new anonymization method:
1. Implement `IAnonymizationAlgorithm`.
2. Register in `Program.cs`.
3. Reference in strategy enum if needed.

Add a new file format:
1. Implement `IFileRepository`.
2. Register in DI and update `FileRepositoryFactory`.

## Build Warnings

On non-Windows platforms, DPAPI usage raises analyzers warnings.
This codebase is currently optimized for Windows local usage.

## Non-Goals (Current Scope)

- No UI.
- No cloud integrations.
- No telemetry.
- No external services.

## License

Internal/local usage. Add a license if you plan to redistribute.

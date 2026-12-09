# Adding a network family

A **network family** is a chain type with its own dataset vocabulary and its own ingestor
module: EVM, and later something like Sui or Solana. Adding one should not require touching the
platform: the API, the feed entity, OData filters, the orchestrator, the dashboard and Atria
Cloud read dataset **keys** from a registry that is built from configuration.

Two things define a family:

1. a vocabulary section in `config/atria/network-families.json`;
2. a module under `src/Atria.Feed.Ingestor/Networks/<Family>/` registered by attribute.

Everything else in this document is either an optional label/template or a file you must
leave alone.

## Where things live

| Layer | Source of truth | Change it when adding a family |
| --- | --- | --- |
| Dataset vocabulary | `config/atria/network-families.json` | yes |
| Networks and environments | `config/atria/networks-config.json` | yes |
| Block fetching, dataset contracts, mapping | `src/Atria.Feed.Ingestor/Networks/<Family>/` | yes |
| Labels, badge colors, code templates | `src/Atria.Core.Spa/wwwroot/shared/config/data-type.config.ts`, `src/Atria.Core.Spa/wwwroot/pages/feed/feed.config.ts` | optional |
| Feed/DTO/API layer | `Atria.Core.Business`, `Atria.Core.Api` | no |
| Persistence | `Atria.Core.Data` (`Feed.DataType` is an `integer` column) | no |
| OData dataset filter | `Atria.Common/Datasets` (`ODataDatasetFilterAttribute`, `DatasetValueTranslator`) | no |
| Deployment pipeline | `Atria.Orchestrator`, `Atria.Pipeline` | no |
| Cloud (libraries, outputs, MCP) | `Atria.Cloud.Api`, `Atria.Cloud.Spa` | no |

## 1. Declare the vocabulary

Add a section next to `EVM`:

```json
{
  "NetworkFamilies": {
    "Sui": {
      "DataTypes": {
        "Objects": {
          "Id": 500,
          "Name": "objects",
          "Label": "Objects"
        },
        "Events": {
          "Id": 510,
          "Name": "events",
          "Label": "Events"
        }
      },
      "Disabled": false
    }
  }
}
```

The property name under `DataTypes` (`Objects`) is the **key**: it is what the REST API, the
dashboard, OData filters and `FeedLibrary` carry. `NetworkDatasetRegistry` indexes by key and by
`Id` globally, and by `Name` within a family.

| Field | Meaning | Constraints enforced by `NetworkDatasetValidation` |
| --- | --- | --- |
| `Id` | value stored in `Feed.DataType` / `FeedLibrary.DataType` | positive integer, unique across **all** families |
| `Name` | wire value: KV key prefix and `DatasetId` in NATS payloads | `^[a-z0-9][a-z0-9_-]*$`, unique **within the family** |
| `Label` | human text in the UI | free text, optional |
| `RequiresDebug` | hide the dataset unless the environment enables debug RPC | `true`/`false`, default `false` |
| `LegacyFeedTypeId` | bridge to the frozen wire enum `FeedDataType` | must be an existing `FeedDataType` member, i.e. `0`, `1` or `2`, and each value can be claimed only once |
| key | API/SPA identifier | unique across all families, case-insensitive |

`Disabled: true` on a family hides its datasets from every environment and makes the ingestor
refuse to start for it.

A new family should **omit** `LegacyFeedTypeId`: `0`, `1` and `2` are already claimed by the EVM
datasets, and the bridge exists only so that producers that were built before `DatasetId` keep
working.

Two families may declare the same `Name` — a Bitcoin family can call its dataset `transactions`
even though EVM has one. Nothing in the platform resolves a name without knowing the family or the
network: the KV key `{Name}.{blockNumber}` lives inside the per-network bucket `blocks-{networkId}`,
and a `DatasetId` in a NATS payload always travels with `ChainId`. `ResolveByName(familyKey, name)`
takes the family for the same reason.

## 2. Declare the networks

`config/atria/networks-config.json` maps a group of environments to a family:

```json
{
  "Networks": {
    "sui-mainnet": {
      "Title": "Sui",
      "NetworkFamily": "Sui",
      "IconUrl": "https://cdn.pulsy.app/atria/networks/sui.png",
      "Environments": [
        {
          "Id": "sui-mainnet",
          "Title": "Mainnet",
          "NodeRpcUrl": "https://fullnode.mainnet.sui.io",
          "NodeWsUrl": "wss://fullnode.mainnet.sui.io",
          "DebugRequestsEnabled": false,
          "Disabled": false
        }
      ]
    }
  }
}
```

`NetworkFamily` must match the vocabulary key (case-insensitive). The environment `Id` is the
chain identifier used everywhere: `Ingestor:NetworkId`, the KV bucket suffix
(`{BlocksBucketPrefix}-{networkId}` → `blocks-sui-mainnet`), and the request subject
`test.request.{networkId}`.

Both files are copied into `bin/<config>/<target>/Settings/` by the `CopyCommonSettings` target
in each host project, and `ConfigureOptionFiles` loads every `*.json` from that folder. Edit the
files under `config/atria/` and rebuild; a build overwrites edits made directly in `bin/`.

## 3. Implement the ingestor module

`Program.cs` calls a single entry point, `AddNetworkModule(configuration)`. It reads
`Ingestor:NetworkId`, resolves the family from `networks-config.json`, finds the descriptor that
declares that family, calls `Register`, and then wires the shared pipeline
(`BlockProcessor`, `RealtimePublisher`, `DataRequestService`, `ChainHeadRequestHandler`).

Files a family provides:

| File | Contract | What it must do |
| --- | --- | --- |
| `Composition/SuiModuleDescriptor.cs` | `IIngestorModuleDescriptor` + `[IngestorModule("Sui")]` | public parameterless constructor; registers the family services |
| `Composition/SuiServiceExtensions.cs` | — | DI for clients, block source and chain module |
| `Adapters/SuiChainModule.cs` | `IIngestorChainModule` | `Family`; `DataIds` **must** come from `IngestorNetworkOptions.Datasets.Select(d => d.Name)`; `ApplyReorgMetadata` stamps the family metadata |
| `Adapters/SuiBlockSource.cs` | `IChainBlockSource` | `GetChainHeadAsync` and `FetchBlockAsync`; the returned `FetchedBlock.Datasets` dictionary is keyed by dataset `Name` |
| `Contracts/`, `Mapper/` | family-local DTOs + one `IRegister` | Mapster registers every `IRegister` found in loaded assemblies |
| `Adapters/SuiDataTypes.cs` (optional) | — | local constants, used instead of literals |

`IHeadSignalSource` is optional: `RealtimePublisher` takes `IEnumerable<IHeadSignalSource>`, so a
family without a push head signal simply polls, driven by `BlockPollIntervalSec`.

Options that a family instance reads (`Ingestor` section, `IngestorOptions`): `NetworkId`,
`EnableRealtimeIngestion`, `MaxReorgDepth`, `RetryAttempts`, `RetryDelaySeconds`,
`BlockPollIntervalSec`, `CatchUpBatchSize`, `HeadSignalInactivityTimeoutSec`,
`HeadSignalReconnectDelaySec`, `HttpClient`.

One ingestor instance serves one network. To add capacity for another network, run another
instance with a different `Ingestor:NetworkId`.

## 4. What you should not have to touch

The registry is the only place the platform learns the vocabulary:

- `ConfigManager.GetAvailableDatasets(family, DebugRequestsEnabled)` fills
  `availableDatasets` per environment in `GET /api/config/networks`, and the dashboard builds its
  picker from that list.
- `ConfigManager.ValidateDatasetForNetwork` rejects an undeclared key on create/update with
  `400 Dataset '...' is not available for network '...'. Available: ...`.
- `FeedDto` maps the stored `int` back to the key through `FeedMappingHelper` and filters through
  `[ODataDatasetFilter(nameof(DataTypeId))]` + `DatasetValueTranslator` (`$filter=dataType eq 'logs'`).
- Reading is tolerant: `KeyOf(id)` falls back to the number when a row holds an id that is no
  longer declared, so old feeds stay visible. Writing and filtering are strict.
- `Atria.Pipeline` and `Atria.Common.Web` contain no family vocabulary; the ingestor guard test
  `IngestorSources_OutsideNetworks_DoNotReferenceAnyFamilyVocabulary` fails the test run if family
  types (`Atria.Feed.Ingestor.Networks.Evm`, `Atria.Contracts.Events.Blockchain.Evm`,
  `using Nethereum`) appear in any ingestor source outside `Networks/`.

## 5. Dashboard labels and templates (optional)

`src/Atria.Core.Spa/wwwroot/shared/config/data-type.config.ts` holds presentation only:

- add the key and label to `dataTypes` — otherwise the UI shows the raw key;
- add a class string to `dataTypeColors` — otherwise the badge is gray.

`src/Atria.Core.Spa/wwwroot/pages/feed/feed.config.ts` holds `FILTER_TEMPLATES` and
`FUNCTION_TEMPLATES` keyed by dataset **key**. A key without a template opens an empty editor;
code that the user already typed is preserved when the dataset changes.

`getAllDataTypes()` (the full list) is used by filters and by feeds that reference a dataset that
was removed from the registry; the new-feed picker uses only `availableDatasets` from the API.

For Atria Cloud (the product repository, not this one), run `npm run copy-oss` in
`src/Atria.Cloud.Spa/wwwroot`: its `misc-oss/` folder is generated and must never be edited
directly. Regenerate the API client
(`src/Atria.Core.Spa/wwwroot/api/generate.sh`, needs the API on `4300` and the `nswag` CLI) only
when a DTO shape changed.

### Still written by hand

Outside `Networks/Evm/` the EVM dataset keys survive as text in five files. None of them blocks a
new family — they are presentation and prompt wording, not validation:

- `src/Atria.Core.Spa/wwwroot/shared/config/data-type.config.ts` — labels and badge colors;
- `src/Atria.Core.Spa/wwwroot/pages/feed/feed.config.ts` — filter and function templates;
- `src/Atria.Cloud.Api/Mcp/Tools/FeedTools.cs`, `src/Atria.Cloud.Api/Mcp/Tools/FeedExecutionTools.cs`
  and `src/Atria.Cloud.Api/Extensions/McpServiceExtensions.cs` — MCP tool descriptions, two EVM
  filter templates and a capability blurb in the server instructions. The `dataType` value is
  passed to Core as a string and validated there, so a new family works through MCP; only the
  wording is EVM-specific.

No enum member has to be added anywhere: `AtriaDataType` is gone from both trees
(`grep -rn "AtriaDataType" submodules/atria-oss/src src --include=*.cs` is empty), and the dataset
key is the contract.

## 6. Wire consequences of a name

`Name` is a wire value, not a display string:

| Surface | Shape | Source |
| --- | --- | --- |
| KV bucket | `{BlocksBucketPrefix}-{networkId}` | `kv-config.json`, network id |
| KV key | `{Name}.{blockNumber}` | `BlockKvStore.FormatKey` |
| data request subject | `test.request.{networkId}` | `FeedSubjects.System.TestData` |
| data request body | `DatasetId: "{Name}"` (plus the frozen numeric `DataType`) | `FeedEventPublisher`, `DeployDataService` |
| deploy and test bodies | same `FeedDeployRequest`, so the same `DatasetId` | `Atria.Contracts/Events/Feed` |
| head and reorg subjects | `blockchain.{networkId}.head.req`, `blockchain.{networkId}.reorg` | unchanged by vocabulary |

Renaming `Name` later keeps every old block under the old prefix: nothing errors, the data simply
stops being served. Treat it as immutable, and pick ids that will not collide with future
families.

## 7. Verifying a new family

Build and test gate, from the `atria-oss` repository root:

```bash
dotnet build src/Atria.sln
dotnet test src/tests/Atria.Feed.Ingestor.Tests
```

Atria Cloud is a separate repository that consumes this one as a submodule; build it from its own
root: `dotnet build src/Atria.Cloud.sln`.

Then a live run:

1. Start `Atria.Core.Api` and an `Atria.Feed.Ingestor` instance with `Ingestor:NetworkId` set to
   the new environment.
2. `GET /api/config/networks` — the new environment appears with `availableDatasets` equal to the
   declared keys (minus `RequiresDebug` ones when `DebugRequestsEnabled` is false).
3. `POST /api/feeds` with a declared key returns `200`; with an undeclared key it returns `400`
   and lists the available ones.
4. `GET /api/feeds` returns the key in `dataType`, and `$filter=dataType eq '<key>'` matches.
5. In the dashboard the network is selectable, its picker lists exactly the available datasets,
   and a feed produces results (`GET /api/feeds/{id}/results?limit=1`).
6. In the KV bucket for that network the new keys use the declared `Name` prefix.

## Known limitations

- The vocabulary is parsed in the `NetworkDatasetRegistry` constructor, so a bad declaration is an
  unhandled host exception at startup, not a validation `400`. Typical messages:
  `Network family 'X' declares dataset 'Y' with legacyFeedTypeId 9, which is not a FeedDataType
  member`, or `Dataset id 500 is used by '...' ('EVM') and '...' ('Sui')`.
- `LegacyFeedTypeId` cannot express a new family: it is validated against the frozen
  `FeedDataType` enum. Omit it.
- Dataset discovery scans `AppDomain.CurrentDomain.GetAssemblies()`. A family that lives in a
  separate assembly which nothing references is never loaded, and startup fails with
  `Network family 'X' is not supported by the Ingestor. Known families: EVM.` Two descriptors
  for the same family fail with `Duplicate network module family`.
- Dataset keys and numeric ids must stay globally unique, and a name is unique inside its own
  family: two datasets of the same family cannot share a `Name`, because that would put two datasets
  under the same KV key prefix. A family cannot reuse a key that another family declares, even when
  the second one is disabled.
- Removing a dataset from the registry does not delete existing rows. Their ids keep rendering as
  numbers, and creating a feed with that key is rejected.

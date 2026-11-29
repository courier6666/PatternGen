# Samples

Every file is a complete `POST /api/generate` request body (`model` + `projectContext`).

The root-level files (`order-observer.*`, `multi-observer`, `all-patterns`) are the original samples. The per-pattern folders have at least five samples per pattern. Each one varies the options and constraints, and some omit them to show the defaults.

| Pattern | Sample | What it shows |
|---|---|---|
| Observer | `01-stock-ticker` | `List`, subscribe + unsubscribe, two concrete-observer scaffolds |
| | `02-weather-station` | `HashSet` collection (duplicate subscriptions ignored), custom notify method |
| | `03-chat-room` | `mustHaveUnsubscribe: false` |
| | `04-inventory-item` | `Collection` from `System.Collections.ObjectModel` (the using is added automatically) |
| | `05-game-score` | no Subscribe/Unsubscribe; hand-written code registers observers through `_observers` |
| | `06-parcel-tracking` | `typedUpdate` (observers get `Parcel`, not `object`), `subjectMustExist` |
| FactoryMethod | `01-report` … `04-dialog` | custom factory method names, concrete-creator scaffolds |
| | `05-payment-processor` | `factoryMethod` omitted → default `Create()` |
| | `06-notification` | product interface members taken from the `INotification` entity |
| Strategy | `01-route-navigator` … `03-image-compressor` | setter + custom property/method names |
| | `04-report-exporter` | `mustHaveSetter: false`; hand-written constructor sets the strategy |
| | `05-text-formatter` | options and constraints omitted → `SetStrategy` / `RunExecute` |
| | `06-tax-calculator` | `strategyReturnType` + `strategyParameters`, `contextMustExist` |
| Builder | `01-pizza` … `04-computer` | custom build method names |
| | `05-sql-query` | `buildMethod` omitted → default `Build()` |
| | `06-user-profile` | Entity + Builder together, `generateWithMethods` |
| Composite | `01-graphics` … `03-org-chart` | `List` children, custom operation names, leaf scaffolds |
| | `04-bill-of-materials` | `Collection` children |
| | `05-task-list` | options omitted → `Operation()` + `List` |
| | `06-file-tree` | the generated `Children` property |
| Entity | `01-customer` | class with properties, a method (behaviour scaffold) and `[Serializable]` |
| | `02-shapes` | an interface and a class implementing it |
| | `03-product-dto` | attributes with positional and named arguments, `setter: init` |
| | `04-invoice-repository` | an interface with generic return types and entity usings |
| | `05-staff-member` | abstract class: abstract method in the generated file, the other in the scaffold |

The generated output of every sample is checked in under `examples/PatternGen.SampleApp/Generated/`. The sample app uses it in a working console program; see `examples/PatternGen.SampleApp/README.md`.

For completion while editing a model, point the editor at the schema: `"$schema": "../schemas/model.schema.json"` (or `http://127.0.0.1:5020/api/schema`).

Try one against a running API:

```powershell
Invoke-RestMethod -Method Post -Uri http://127.0.0.1:5020/api/generate -ContentType 'application/json' `
  -Body (Get-Content samples/Observer/01-stock-ticker.request.json -Raw)
```

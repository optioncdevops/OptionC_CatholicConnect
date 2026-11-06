# Numbered scripts

Re-runnable T-SQL scripts, applied in number order.

| Script | Creates | Applied |
|---|---|---|
| `001_dbo_Schemas.sql` | Schemas `ParishAcutis`, `EventAcutis`, `Diocese`, `Parish`, `Event`, `Donor` (objects common to all services stay in `dbo`) | not applied yet |

Schema rule: an object common to all services is created in `dbo`, any other object in the schema named after its owning service (`Source/Database/README.md`, rule 4).

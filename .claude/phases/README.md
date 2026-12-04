# Migration phases

Control files of the migration of the legacy OptionC CHMS apps (`D:\Project\CHMS_SRC`) into the Catholic Connect services. One folder per service being migrated; the rules are in `.claude/skills/legacy-migration/SKILL.md` (read it first). The legacy analysis and the item checklist of each module are in `Doc/Migration/{Module}/` (`Inventory/`, `MAPPING.md`, `README.md`).

| Service | Legacy source | Plan and status board | Analysis and checklist |
|---|---|---|---|
| `ParishAcutis` | `Frontend/optionc-acutis` + `Backend/OptionC_CHMS/CHMS.API/Areas/Acutis` | [`ParishAcutis/PHASES.md`](ParishAcutis/PHASES.md) | `Doc/Migration/ParishAcutis/` |
| `Diocese` | `Frontend/optionc-diocese` + `Backend/OptionC_CHMS/CHMS.API/Areas/Diocese` (and the shared controllers) | [`Diocese/PHASES.md`](Diocese/PHASES.md) | `Doc/Migration/DiocesePortal/` |
| `Parish` | `Frontend/optionc-parish` + `Backend/OptionC_CHMS/CHMS.API/Areas/Parish` (and the shared controllers) | [`Parish/PHASES.md`](Parish/PHASES.md) | `Doc/Migration/ParishPortal/` |
| `ReligiousCongregation` (ParishAcutis, Diocese, Parish) | none: a new module (the legacy had only `Diocese.InstituteNames`) | [`ReligiousCongregation/PHASES.md`](ReligiousCongregation/PHASES.md) (phases RC0 to RC7) | `Doc/Migration/ReligiousCongregation/README.md` |
| `Institution` (Diocese, Parish, Congregation, ParishAcutis, a new Institution service) | none: a new module; replaces the test-data lists `Parish.Institution` and `dbo.CongregationWork` | [`Institution/PHASES.md`](Institution/PHASES.md) (phases IN0 to IN5) | `Doc/Migration/Institution/README.md` |
| `JobPortal` | none: a new CFR SaaS product (own app, CFR launch sign-in) | [`JobPortal/PHASES.md`](JobPortal/PHASES.md) (phases JP0 to JP10) | `Doc/Migration/JobPortal/README.md` |
| `Event` and `Donor` | legacy EcoSystem MVC (`D:\Catholic soft\Backend\EcoSystem`: `Areas/EMS`, `Areas/DonorManagement`, `EMS_*` and `DMS_*` API; Volunteer excluded) | two lists, each numbered from 0 like Parish: [`Event/PHASES.md`](Event/PHASES.md) (phases 0 to 11) and [`Donor/PHASES.md`](Donor/PHASES.md) (phases 0 to 8); the dependencies between them are in both files | `Doc/Migration/Event/`, `Doc/Migration/Donor/` |

## Layout of a service folder

```
{S}/
  PHASES.md                       the plan and the status board (one row per phase)
  phase-{N}-{slug}/
    PHASE.md                      scope, design, work breakdown, definition of done
    LOG.md                        append-only work log
    SUMMARY.md                    actual status when the phase closes (facts only)
    TEST.md                       test plan and results (the proof)
```

The files in a phase folder are markdown only. The scripts a `TEST.md` describes (end-to-end `*.ps1`, `db-test-*.sql`, `db-plan-*.sql`) live in `Source/Tests/E2E/{S}/phase-{N}-{slug}/` and `Source/Tests/Database/{S}/phase-{N}-{slug}/` (moved there on 2026-11-17; see `Source/Tests/README.md`).

## How to use

1. Open `{S}/PHASES.md`: it shows which phase is current and what is next.
2. Work from that phase's `PHASE.md`; tick the work breakdown and write a `LOG.md` line for every step, in the same change as the code.
3. Run the cases of `TEST.md` and record the actual results.
4. Run the self-review (skill section 11), write `SUMMARY.md`, and update `PHASES.md`, `Doc/Migration/{Module}/MAPPING.md` and the architecture notes.
5. Only then start the next phase.

Status words, templates and gates: skill sections 3, 3.1, 3.2 and 6. Secrets are never written in these files (skill section 1.1).

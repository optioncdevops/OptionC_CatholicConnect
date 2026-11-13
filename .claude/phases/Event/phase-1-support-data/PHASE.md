# Phase 1 - Event Support Data

State: Not Started | Depends on: 0 | Scope: the 10 lookups: location, category, event type, status, offer type, payment type, task category, ticket type, country, state | Items: 40 to build (rows of `Doc/Migration/Event/MAPPING.md` with this phase number)

Planning file only. The design (tables, procedures, endpoints, pages), the optimisations and the work breakdown are written when the phase starts, after the legacy pages and procedures of its items are read again (skill `legacy-migration`, sections 3 and 4). Nothing is built.

## 1. Scope (items)

| Item | Legacy item (shortened in the mapping; full text in `Inventory/`) | Disposition | State | Note |
|---|---|---|---|---|
| E-B.100 | MVC `/category-view` (Event Type, Category). | Build | Analyzed |  |
| E-B.101 | MVC `/country-view`. | Build | Analyzed |  |
| E-B.102 | MVC `/event-type-view`. | Build | Analyzed |  |
| E-B.103 | MVC `/locations-view`. | Build | Analyzed |  |
| E-B.104 | MVC `/offer-type-view`. | Build | Analyzed |  |
| E-B.105 | MVC `/payment-type-view`. | Build | Analyzed |  |
| E-B.106 | MVC `/state-view`. | Build | Analyzed |  |
| E-B.107 | MVC `/status-view`. | Build | Analyzed |  |
| E-B.108 | MVC `/task-category-view`. | Build | Analyzed |  |
| E-B.109 | MVC `/ticket-type-view`. | Build | Analyzed |  |
| E-B.110 | API `get-locations-details`. | Build | Analyzed |  |
| E-B.111 | API `save-locations`. | Build | Analyzed |  |
| E-B.112 | API `delete-locations`. | Build | Analyzed |  |
| E-B.113 | API `get-category-details`. | Build | Analyzed |  |
| E-B.114 | API `save-category`. | Build | Analyzed |  |
| E-B.115 | API `delete-category`. | Build | Analyzed |  |
| E-B.116 | API `get-state-details`. | Build | Analyzed |  |
| E-B.117 | API `save-state`. | Build | Analyzed |  |
| E-B.118 | API `delete-state`. | Build | Analyzed |  |
| E-B.119 | API `get-country-details`. | Build | Analyzed |  |
| E-B.120 | API `save-country`. | Build | Analyzed |  |
| E-B.121 | API `delete-country`. | Build | Analyzed |  |
| E-B.122 | API `get-status-details`. | Build | Analyzed |  |
| E-B.123 | API `save-status`. | Build | Analyzed |  |
| E-B.124 | API `delete-status`. | Build | Analyzed |  |
| E-B.125 | API `get-event-type-details`. | Build | Analyzed |  |
| E-B.126 | API `save-event-type`. | Build | Analyzed |  |
| E-B.127 | API `delete-event-type`. | Build | Analyzed |  |
| E-B.128 | API `get-offer-type-details`. | Build | Analyzed |  |
| E-B.129 | API `save-offer-type`. | Build | Analyzed |  |
| E-B.130 | API `delete-offer-type`. | Build | Analyzed |  |
| E-B.131 | API `get-payment-type-details`. | Build | Analyzed |  |
| E-B.132 | API `save-payment-type`. | Build | Analyzed |  |
| E-B.133 | API `delete-payment-type`. | Build | Analyzed |  |
| E-B.134 | API `get-task-category-details`. | Build | Analyzed |  |
| E-B.135 | API `save-task-category`. | Build | Analyzed |  |
| E-B.136 | API `delete-task-category`. | Build | Analyzed |  |
| E-B.137 | API `get-tickettype-details`. | Build | Analyzed |  |
| E-B.138 | API `save-tickettype`. | Build | Analyzed |  |
| E-B.139 | API `delete-tickettype`. | Build | Analyzed |  |

## 2. Design

To be written when the phase starts.

## 3. Work breakdown

- [ ] Design written and confirmed by the owner (defaults in `Doc/Migration/Event/README.md`)
- [ ] Database: numbered scripts applied twice; plan check on realistic volume
- [ ] Backend, tests, build 0 / 0
- [ ] End to end: `e2e-phase1.ps1` direct and through the gateway
- [ ] Frontend: the pages of the phase in the `event` app, `npm run check`
- [ ] Notes in both places, `MAPPING.md`, `LOG.md`, `TEST.md`, `SUMMARY.md`

## 4. Definition of done

The gates of skill section 6 for every item above; the owner's click-through stays `Not Run` until the owner runs it.


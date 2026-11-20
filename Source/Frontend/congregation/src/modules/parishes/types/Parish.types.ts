import type { PageQuery } from '@app/api/unwrapEnvelope'

/** A diocese where the congregation is present (a row of `PortalPresence/GetPresences`, only the fields the selects need). */
export interface ParishPresenceOption {
  id: number
  dioceseName: string
}

/** A parish of the presence's diocese offered by the parish search (`PortalHouse/GetHouseOptions`, its `parishes` list). */
export interface ParishOption {
  id: number
  name: string
  city: string | null
}

/** The parish search answer (only the `parishes` list of `PortalHouse/GetHouseOptions` is read here). */
export interface ParishOptions {
  parishes: ParishOption[]
}

/**
 * A parish link of the congregation as `PortalParish/GetParishes` lists it (the shape of the Diocese `CongregationParishListResult` plus the diocese):
 * `linkKind` 1 Serves In, 2 Entrusted; `approvalStatus` 1 Pending, 2 Approved, 3 Declined for a link proposed from the portal (RC19), `null` for one the diocese
 * entered itself.
 */
export interface ParishLink {
  id: number
  presenceId: number
  dioceseName: string
  parishId: number
  parishName: string
  parishCity: string | null
  linkKind: number
  startedOn: string
  agreementValidTo: string | null
  endedOn: string | null
  notes: string | null
  approvalStatus: number | null
  approvalNote: string | null
}

/** The query of the list: `status` 1 current, 2 ended. */
export interface ParishQuery extends PageQuery {
  presenceId?: number
  linkKind?: number
  status?: number
  approvalStatus?: number
}

/** The body of `PortalParish/ProposeParish`: Pending until the diocese approves (RC19). */
export interface ParishProposalInput {
  presenceId: number
  parishId: number
  linkKind: number
  startedOn: string
  notes: string | null
}

/** The values of the Propose Parish dialog. */
export interface ParishProposalFormValues {
  presenceId: string
  parishId: string
  linkKind: string
  startedOn: string
  notes: string
}

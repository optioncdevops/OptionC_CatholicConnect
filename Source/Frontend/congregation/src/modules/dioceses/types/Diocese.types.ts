import type { PageQuery } from '@app/api/unwrapEnvelope'

/**
 * A diocese where the congregation is present, as `PortalPresence/GetPresences` lists it (the shape of the Diocese `CongregationPresenceListResult` with the diocese
 * instead of the congregation): `status` 1 Active, 2 Withdrawn; the counts are of live rows.
 */
export interface PresenceSummary {
  id: number
  dioceseId: number
  dioceseName: string
  provinceId: number | null
  provinceName: string | null
  arrivedOn: string | null
  status: number
  agreementValidTo: string | null
  houseCount: number
  memberCount: number
  awayNowCount: number
}

/** One presence with the agreement and the diocese's contact (`PortalPresence/GetPresence`, the shape of `CongregationPresenceDetailResult`, read only). */
export interface PresenceDetail extends PresenceSummary {
  withdrawnOn: string | null
  agreementSignedOn: string | null
  contactName: string | null
  contactEmail: string | null
  contactPhone: string | null
  notes: string | null
  parishCount: number
}

/** The query of the list: the shared paging, search and sort, and the optional status filter. */
export interface PresenceQuery extends PageQuery {
  status?: number
}

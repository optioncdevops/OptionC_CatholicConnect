import type { PageQuery } from '@app/api/unwrapEnvelope'

/**
 * One row of the Institution Report (`InstitutionReportRowResult`, Institutions phase IN4): the institution, its owner and parish, the head (the current staff member whose job role
 * has category Head; `null` when none), the current staff, the staff who can sign in, the dates and the status. Names and roles only.
 */
export interface InstitutionReportRow {
  id: number
  name: string
  code: string | null
  institutionTypeId: number
  institutionTypeName: string
  sponsorKind: number
  ownerName: string
  dioceseId: number
  dioceseName: string
  locatedInParishId: number | null
  locatedInParishName: string | null
  headName: string | null
  headJobRole: string | null
  staffCount: number
  signInCount: number
  establishedOn: string | null
  closedOn: string | null
  isActive: boolean
  /** The signed-in parish (or one of its missions) owns the institution. */
  isOwned: boolean
  /** The institution is located in the signed-in parish (or one of its missions). */
  isLocatedIn: boolean
  /** The signed-in parish (or one of its missions) supports the institution. */
  isSupported: boolean
}

/** The query of the report (`InstitutionReportQueryDTO`): the page, search and sort and the filters; the parish (with its missions) comes from the token. */
export interface InstitutionReportQuery extends PageQuery {
  sponsorKind?: number
  institutionTypeId?: number
  locatedInParishId?: number
  isActive?: boolean
  /** 1 owned, 2 located in, 3 supported. */
  parishRelation?: number
}

/** The filter row as the selects hold it (the id as text, '' = all). */
export interface InstitutionReportFilter {
  sponsorKind: string
  institutionTypeId: string
  locatedInParishId: string
  status: string
  parishRelation: string
}

/** One entry of a filter list of the report (`InstitutionLookupResult`, `InstitutionParishOptionResult`: `detail` is the main parish of a mission parish, which the Parish app leaves out). */
export interface InstitutionReportLookup {
  id: number
  name: string
  detail?: string | null
}

/** The filter lists of the report (`InstitutionReportOptionsResult`). */
export interface InstitutionReportOptions {
  types: InstitutionReportLookup[]
  parishes: InstitutionReportLookup[]
}

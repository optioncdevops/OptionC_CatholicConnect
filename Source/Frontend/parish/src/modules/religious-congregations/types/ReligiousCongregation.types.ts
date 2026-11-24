import type { PageQuery } from '@app/api/unwrapEnvelope'

/**
 * A congregation related to the signed-in user's parish (`ParishCongregation/GetCongregations`, decision RC12): linked to it (Serves In or Entrusted), with a house or a work
 * located in it. `id` is the congregation's presence in the diocese; `congregationType` 1 Men, 2 Women; `linkKind` 1 Serves In, 2 Entrusted, `null` without a link.
 */
export interface ParishCongregationRow {
  id: number
  congregationId: number
  congregationName: string
  abbreviation: string | null
  congregationType: number
  linkKind: number | null
  linkStartedOn: string | null
  houseCount: number
  workCount: number
  servingCount: number
}

/**
 * A religious serving in the parish (`ParishCongregation/GetReligiousServing`): a current assignment to the parish (kind 4 Parish Ministry), to one of its institutions (3 Parish
 * Institution) or to a work located in it (2 Congregation Work); `assignmentStatus` 1 Current, 2 Ending Soon, 3 Overdue (derived by the API on the server date).
 */
export interface ReligiousServingRow {
  id: number
  firstName: string
  lastName: string
  presenceId: number
  congregationName: string
  abbreviation: string | null
  congregationType: number
  assignmentKind: number
  placeName: string | null
  roleName: string
  roleNote: string | null
  isTemporary: boolean
  startDate: string
  expectedEndDate: string | null
  assignmentStatus: number
}

/** The read-only profile of a related congregation (`ParishCongregation/GetCongregation`, result 1). */
export interface ParishCongregationProfile {
  id: number
  congregationId: number
  congregationName: string
  abbreviation: string | null
  congregationType: number
  /** 1 Pontifical, 2 Diocesan. */
  canonicalRight: number
  /** 1 Religious Institute, 2 Society Of Apostolic Life. */
  instituteForm: number
  isClerical: boolean | null
  founder: string | null
  foundedPlace: string | null
  foundedYear: number | null
  charism: string | null
  feastDay: string | null
  website: string | null
  provinceName: string | null
  generalateCity: string | null
  generalateCountryName: string | null
  arrivedOn: string | null
  contactName: string | null
  contactEmail: string | null
  contactPhone: string | null
  linkKind: number | null
  linkStartedOn: string | null
  linkAgreementValidTo: string | null
}

/** A house of the congregation located in the parish. */
export interface ParishCongregationHouse {
  id: number
  name: string
  houseTypeName: string
  city: string | null
  establishedOn: string | null
  isActive: boolean
}

/** A work of the congregation located in the parish. */
export interface ParishCongregationWork {
  id: number
  name: string
  workTypeName: string
  parishInstitutionName: string | null
  city: string | null
  startedOn: string | null
  isActive: boolean
}

/** The View dialog: the profile, the houses and the works in the parish. */
export interface ParishCongregationDetail {
  profile: ParishCongregationProfile
  houses: ParishCongregationHouse[]
  works: ParishCongregationWork[]
}

/** The query of both tabs: the shared paging, search and sort, and the Type filter. */
export interface ParishCongregationQuery extends PageQuery {
  congregationType?: number
}

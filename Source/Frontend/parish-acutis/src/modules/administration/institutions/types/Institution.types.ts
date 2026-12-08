import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One row of the institution list of every diocese (`Institution/GetInstitutions`). Dates are ISO text. No staff contact data: the head by name and job role only. */
export interface InstitutionSummaryRow {
  id: number
  name: string
  code: string | null
  dioceseId: number
  dioceseName: string
  institutionTypeId: number
  institutionTypeName: string
  /** The owner kind: 1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic. */
  sponsorKind: number
  ownerName: string | null
  locatedInParishId: number | null
  locatedInParishName: string | null
  headName: string | null
  headJobRoleName: string | null
  staffCount: number
  establishedOn: string | null
  closedOn: string | null
  isActive: boolean
}

/** The query of the list: paging, search, sort and the diocese, owner kind, type and status filters. */
export interface InstitutionListQuery extends PageQuery {
  dioceseId?: number
  sponsorKind?: number
  institutionTypeId?: number
  isActive?: boolean
}

/** One institution, read only (`Institution/GetInstitution`). */
export interface InstitutionDetail extends InstitutionSummaryRow {
  catholicRecognitionOn: string | null
  closedReason: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateName: string | null
  zipCode: string | null
  countryName: string | null
  phone: string | null
  email: string | null
  website: string | null
  motto: string | null
  vision: string | null
  mission: string | null
  supportingParishCount: number
  documentCount: number
}

/** An open supporting parish of an institution. */
export interface InstitutionSupportingParish {
  parishId: number
  parishName: string
  mainParishName: string | null
  startedOn: string
}

/** The details page data. */
export interface InstitutionView {
  institution: InstitutionDetail
  supportingParishes: InstitutionSupportingParish[]
}

/** One filter choice from the API. */
export interface InstitutionOption {
  id: number
  name: string
}

/** The filter choices of the list (`Institution/GetInstitutionOptions`). */
export interface InstitutionOptions {
  dioceses: InstitutionOption[]
  institutionTypes: InstitutionOption[]
  ownerKinds: InstitutionOption[]
}

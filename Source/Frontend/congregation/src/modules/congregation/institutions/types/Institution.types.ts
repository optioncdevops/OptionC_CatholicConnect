import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The owner kinds of an institution (decision IN3): 1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic. The congregation reads and writes only kind 3 (decision IN23). */
export type InstitutionSponsorKind = 1 | 2 | 3 | 4

/** A row of the Institutions list (`GetInstitutions`). */
export interface InstitutionSummary {
  id: number
  name: string
  code: string | null
  institutionTypeId: number
  institutionTypeName: string
  sponsorKind: InstitutionSponsorKind
  ownerName: string | null
  /** The diocese the institution lies in (the diocese of the owning presence). */
  dioceseId: number
  dioceseName: string | null
  locatedInParishId: number | null
  locatedInParishName: string | null
  establishedOn: string | null
  closedOn: string | null
  isActive: boolean
  /** The congregation owns the institution (through one of its presences) and may change it. */
  canEdit: boolean
  staffCount: number
  adminName: string | null
}

/** One institution (`GetInstitution`): the owner fields, the fields the institution keeps (read only here) and the counts. */
export interface InstitutionDetail extends Omit<InstitutionSummary, 'adminName'> {
  sponsorParishId: number | null
  sponsorPresenceId: number | null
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
  documentCount: number
  supportingParishCount: number
}

/** An identifier and a name of a select. */
export interface InstitutionLookupOption {
  id: number
  name: string
}

/** A parish of a diocese the congregation is present in (a mission parish carries its main parish in `detail`). */
export interface InstitutionParishOption extends InstitutionLookupOption {
  detail: string | null
  /** The diocese of the parish: the Located In select shows only the parishes of the chosen presence's diocese. */
  dioceseId: number
}

/** An owner the congregation may choose: one of its active presences (`id` = the presence, `name` = its diocese, decision IN23). */
export interface InstitutionOwnerOption extends InstitutionLookupOption {
  dioceseId: number
}

/** The lists of the institution forms (`GetInstitutionOptions`). */
export interface InstitutionOptions {
  types: InstitutionLookupOption[]
  parishes: InstitutionParishOption[]
  roleCategories: InstitutionLookupOption[]
  documentTypes: InstitutionLookupOption[]
  /** The congregation's active presences; empty when the congregation is present in no diocese yet. */
  owners: InstitutionOwnerOption[]
}

/** A live institution of the chosen presence's diocese with the same or a similar name (`GetSimilarInstitutions`, decision IN26). */
export interface InstitutionSimilar extends InstitutionLookupOption {
  institutionTypeName: string
  ownerName: string | null
  /** The very same name: the save is refused. */
  isExact: boolean
}

/** A current Admin of an institution (`GetInstitutionAdministrators`). */
export interface InstitutionAdministrator {
  id: number
  firstName: string | null
  lastName: string | null
  email: string | null
  jobRoleName: string
  dateFrom: string
  isActive: boolean
  /** The sign-in account exists (phase IN2). */
  hasAccount: boolean
}

/** A supporting parish of an institution (`GetSupportingParishes`, decision IN12). */
export interface InstitutionParishLink {
  id: number
  institutionId: number
  parishId: number
  parishName: string
  startedOn: string
  endedOn: string | null
  notes: string | null
  isCurrent: boolean
}

/** The list query (`GetInstitutions`). */
export interface InstitutionQuery extends PageQuery {
  institutionTypeId?: number
  isActive?: boolean
}

/** The owner fields the API saves (`SaveInstitution` / `UpdateInstitution`). */
export interface InstitutionOwnerFields {
  name: string
  code: string | null
  institutionTypeId: number
  sponsorKind: number
  /** The presence that owns the institution (its diocese is the institution's diocese). */
  sponsorPresenceId: number | null
  locatedInParishId: number | null
  catholicRecognitionOn: string | null
  establishedOn: string | null
}

/** The Add Institution body: the owner fields and the first Admin. */
export interface InstitutionInput extends InstitutionOwnerFields {
  adminFirstName: string | null
  adminLastName: string | null
  adminEmail: string | null
}

/** The values of the institution form (text values of the controls). */
export interface InstitutionFormValues {
  sponsorPresenceId: string
  name: string
  code: string
  institutionTypeId: string
  locatedInParishId: string
  establishedOn: string
  adminFirstName: string
  adminLastName: string
  adminEmail: string
}

/** The Close Institution dialog. */
export interface InstitutionCloseFormValues {
  closedOn: string
  closedReason: string
}

/** The Add Supporting Parish dialog. */
export interface InstitutionParishFormValues {
  parishId: string
  startedOn: string
  notes: string
}

/** The End Support dialog. */
export interface InstitutionParishEndFormValues {
  endedOn: string
}

/** The tabs of the Institution Details page. */
export type InstitutionDetailTabKey = 'profile' | 'parishes' | 'administrators'

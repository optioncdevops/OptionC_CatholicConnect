import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'

/** The owner kinds of an institution (decision IN3): 1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic. The parish owns kind 2 (itself; a mission too on the server, IN24) and reads the rest. */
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
  locatedInParishId: number | null
  locatedInParishName: string | null
  establishedOn: string | null
  closedOn: string | null
  isActive: boolean
  /** The parish (or one of its missions) owns the institution and may change it. */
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

/** A parish of the diocese (a mission parish carries its main parish in `detail`; the Parish app leaves mission parishes out of its selects). */
export interface InstitutionParishOption extends InstitutionLookupOption {
  detail: string | null
  dioceseId: number
}

/** An owner of the options (`Owners`): the API answers the parish itself and its mission parishes; the Parish app offers the parish itself only. */
export interface InstitutionOwnerOption extends InstitutionLookupOption {
  dioceseId: number
}

/** The lists of the institution forms (`GetInstitutionOptions`). */
export interface InstitutionOptions {
  types: InstitutionLookupOption[]
  parishes: InstitutionParishOption[]
  roleCategories: InstitutionLookupOption[]
  documentTypes: InstitutionLookupOption[]
  owners: InstitutionOwnerOption[]
}

/** A live institution of the diocese with the same or a similar name (`GetSimilarInstitutions`, decision IN26). */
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

/** The tabs of the list (`ParishRelation`): 1 Owned, 2 Lies In, 3 Supported. */
export type InstitutionParishRelation = 1 | 2 | 3

/** The list query (`GetInstitutions`). */
export interface InstitutionQuery extends PageQuery {
  parishRelation: InstitutionParishRelation
  institutionTypeId?: number
  isActive?: boolean
}

/** The owner fields the API saves (`SaveInstitution` / `UpdateInstitution`). */
export interface InstitutionOwnerFields {
  name: string
  code: string | null
  institutionTypeId: number
  sponsorKind: number
  sponsorParishId: number | null
  locatedInParishId: number | null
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
  sponsorParishId: string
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

/** Where the list was left: its tab, its two filters and the state of the table; carried in `location.state` so Back and Cancel return to the same view. */
export interface InstitutionListState {
  tab: string
  type: string | null
  status: string | null
  table: TableState
}

/** The tabs of the Institution Details page. */
export type InstitutionDetailTabKey = 'profile' | 'parishes' | 'administrators'

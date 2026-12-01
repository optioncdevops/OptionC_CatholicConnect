import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The owner kinds of an institution (decision IN3): 1 Diocese, 2 Parish, 3 Congregation, 4 Independent Catholic. The diocese owns 1 and 4 and reads 2 and 3. */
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
  /** The diocese owns the institution and may change it (kinds 1 and 4). */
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

/** A parish of the diocese (a mission parish carries its main parish in `detail`). */
export interface InstitutionParishOption extends InstitutionLookupOption {
  detail: string | null
}

/** The lists of the institution forms (`GetInstitutionOptions`). */
export interface InstitutionOptions {
  types: InstitutionLookupOption[]
  parishes: InstitutionParishOption[]
  roleCategories: InstitutionLookupOption[]
  documentTypes: InstitutionLookupOption[]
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

/** The list query (`GetInstitutions`). */
export interface InstitutionQuery extends PageQuery {
  sponsorKind?: number
  institutionTypeId?: number
  isActive?: boolean
}

/** The owner fields the API saves (`SaveInstitution` / `UpdateInstitution`). */
export interface InstitutionOwnerFields {
  name: string
  code: string | null
  institutionTypeId: number
  sponsorKind: number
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
  sponsorKind: string
  name: string
  code: string
  institutionTypeId: string
  locatedInParishId: string
  establishedOn: string
  catholicRecognitionOn: string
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

/** A message on one row of the import (an error, or a warning when `isWarning`). */
export interface InstitutionImportMessage {
  rowNumber: number
  column: string
  message: string
  isWarning: boolean
}

/** One row of the import as the check shows it. */
export interface InstitutionImportRow {
  rowNumber: number
  name: string
  typeName: string
  ownedBy: string
  isValid: boolean
  hasWarning: boolean
}

/** The check of an import file (`ValidateInstitutionImport`, or the body of a refused `CommitInstitutionImport`). */
export interface InstitutionImportResult {
  totalRows: number
  validRows: number
  errorRows: number
  warningRows: number
  rows: InstitutionImportRow[]
  messages: InstitutionImportMessage[]
}

/** The answer of the confirm (`CommitInstitutionImport`). */
export interface InstitutionImportCommitResult {
  importedRows: number
  skippedRows: number
}

/** The tabs of the Institution Details page. */
export type InstitutionDetailTabKey = 'profile' | 'parishes' | 'administrators'

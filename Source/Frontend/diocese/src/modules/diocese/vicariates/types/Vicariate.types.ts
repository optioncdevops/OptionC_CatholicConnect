import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One entry of a form list (a vicar), as the Diocese API sends it (`LookupResult`). */
export interface VicariateLookup {
  id: number
  name: string
}

/** A vicariate as the list shows it (`VicariateBaseResult`). */
export interface VicariateSummary {
  id: number
  code: string
  name: string
  vicarId: number | null
  vicarName: string | null
  establishedOn: string
  email: string
  mobile: string
}

/** A vicariate with every field of the edit form (`VicariateResult`). */
export interface Vicariate extends VicariateSummary {
  startedOn: string
  landline: string | null
  notes: string | null
}

/** What the vicariate form sends (`VicariateBaseDTO`); `code` only on an add, `id` only on an update. */
export interface VicariateInput {
  name: string
  /** The vicar general, or null: the field is optional. */
  vicarId: number | null
  startedOn: string
  establishedOn: string
  mobile: string
  landline: string | null
  email: string
  notes: string | null
  code?: string | null
}

/** The lists of the vicariate form (`VicariateOptionsResult`): the possible vicars and whether the server generates the Id. */
export interface VicariateOptions {
  vicars: VicariateLookup[]
  isAutoCode: boolean
  vicariatePrefix: string | null
}

/** A parish of a vicariate as the grid of the vicariate form shows it (`ParishBaseResult`, the columns the grid uses). */
export interface VicariateParish {
  id: number
  code: string
  name: string
  pastorName: string | null
  city: string
}

/** A parish that can be added to the vicariate, as the "Add Parish To The Vicariate" dialog lists it (`VicariateParishOptionResult`). */
export interface VicariateParishOption {
  id: number
  name: string
  code: string
  pastorName: string | null
  city: string
}

/** What "Add Parish To The Vicariate" sends (`VicariateParishDTO`). */
export interface VicariateParishInput {
  vicariateId: number
  parishIds: number[]
}

/** The query of the parish grid of one vicariate (`ParishQueryDTO` with its `vicariateId`). */
export interface VicariateParishQuery extends PageQuery {
  vicariateId: number
}

/** The values of the vicariate form: every field is text (the vicar id as text for the select), dates are `yyyy-MM-dd`. */
export interface VicariateFormValues {
  code: string
  name: string
  vicarId: string
  startedOn: string
  establishedOn: string
  mobile: string
  landlineCountryCode: string
  landline: string
  email: string
  notes: string
}

/** A row of the import workbook as the API read it (`VicariateImport/ValidateVicariateImport`): the worksheet row, the typed id (null when none) and the name identify it in the preview. */
export interface VicariateImportRow {
  rowNumber: number
  code: string | null
  name: string
  isValid: boolean
}

/** One problem of the import workbook: the worksheet row (0 is a closing note), the column and the API's message, shown unchanged. */
export interface VicariateImportError {
  rowNumber: number
  column: string
  message: string
}

/** The answer of `ValidateVicariateImport` (and the data of a refused `CommitVicariateImport`, 422): the counts, every row and the errors. */
export interface VicariateImportResult {
  totalRows: number
  validRows: number
  errorRows: number
  rows: VicariateImportRow[]
  errors: VicariateImportError[]
}

/** The answer of `CommitVicariateImport`: how many vicariates were saved. */
export interface VicariateImportCommitResult {
  importedRows: number
}
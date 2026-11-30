import type { PageQuery } from '@app/api/unwrapEnvelope'

/** A row of the grid (`GetReadings`): `firstReading` and `gospel` are cut to 200 characters by the API (a cut text ends with an ellipsis); the full texts come from `GetReading`. */
export interface LiturgyReadingSummary {
  liturgyId: number
  /** `yyyy-MM-dd`. */
  liturgyDate: string
  liturgyTitle: string
  firstReading: string
  gospel: string
}

/** An entry of the calendar (`GetCalendar`): only what a day cell shows. */
export interface LiturgyCalendarItem {
  liturgyId: number
  /** `yyyy-MM-dd`. */
  liturgyDate: string
  liturgyTitle: string
}

/** One reading in full (`GetReading`); an optional text that was never set is `null`. */
export interface LiturgyReading {
  liturgyId: number
  /** `yyyy-MM-dd`. */
  liturgyDate: string
  liturgyTitle: string
  firstReading: string
  psalms: string | null
  secondReading: string | null
  alleluia: string
  gospel: string
  dayOfSpecial: string | null
  notes: string | null
}

/** The grid query: the common page query and the optional inclusive date range (`yyyy-MM-dd`). */
export interface LiturgyReadingQuery extends PageQuery {
  fromDate?: string
  toDate?: string
}

/** The body of an add and of an update (the update also sends the id); never an audit column. An optional text left empty is sent as `null`. */
export interface LiturgyReadingInput {
  liturgyDate: string
  liturgyTitle: string
  firstReading: string
  psalms: string | null
  secondReading: string | null
  alleluia: string
  gospel: string
  dayOfSpecial: string | null
  notes: string | null
}

/** The values of the form: every control holds text. */
export interface LiturgyReadingFormValues {
  liturgyDate: string
  liturgyTitle: string
  firstReading: string
  psalms: string
  secondReading: string
  alleluia: string
  gospel: string
  dayOfSpecial: string
  notes: string
}

/** The two views of the list page. */
export type LiturgyView = 'calendar' | 'grid'

/** A row of the import file as the API read it (`ImportValidate`): the date and the title identify it in the preview, `isValid` is false when it has an error. */
export interface LiturgyImportRow {
  /** The row number in the worksheet. */
  rowNumber: number
  /** `yyyy-MM-dd`, or `null` when the cell was empty or not a date. */
  liturgyDate: string | null
  liturgyTitle: string
  isValid: boolean
}

/** One problem found in the import file: the worksheet row, the column header and the API's message. */
export interface LiturgyImportError {
  rowNumber: number
  column: string
  message: string
}

/** The answer of `ImportValidate` (and the data of a refused `ImportCommit`, 422): the counts, every row and every error. */
export interface LiturgyImportResult {
  totalRows: number
  validRows: number
  errorRows: number
  rows: LiturgyImportRow[]
  errors: LiturgyImportError[]
}

/** The answer of `ImportCommit`: how many readings were saved. */
export interface LiturgyImportCommitResult {
  importedRows: number
}

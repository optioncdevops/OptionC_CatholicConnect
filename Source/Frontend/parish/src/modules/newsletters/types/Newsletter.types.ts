import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One newsletter (`NewsletterResult`): the name, the dates and the file (its client name, type and size). */
export interface Newsletter {
  id: number
  name: string
  dateFrom: string
  dateTo: string | null
  originalFileName: string
  contentType: string
  sizeBytes: number
}

/** The query of the grid: the page and an optional date range (`yyyy-MM-dd`). */
export interface NewsletterQuery extends PageQuery {
  fromDate?: string
  toDate?: string
}

/** The values of the dialog; `file` holds the chosen file (none on an edit keeps the current one). */
export interface NewsletterFormValues {
  name: string
  dateFrom: string
  dateTo: string
  file: File[]
}

/** The multipart fields of `SaveNewsletter` / `UpdateNewsletter`. */
export interface NewsletterInput {
  id?: number
  name: string
  dateFrom: string
  dateTo?: string
  file?: File
}
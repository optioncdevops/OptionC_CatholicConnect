import type { TableState } from '@app/components/dataTable'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import type { Newsletter, NewsletterFormValues, NewsletterInput, NewsletterQuery } from '../types/Newsletter.types'

/** The query of the grid: the table state and, when both dates are chosen, the range. */
export const toNewsletterQuery = (state: TableState, range: { from: string; to: string }): NewsletterQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  fromDate: range.from !== '' && range.to !== '' ? range.from : undefined,
  toDate: range.from !== '' && range.to !== '' ? range.to : undefined,
})

/** The dialog values: empty for an add, the row's for an edit (no file chosen). */
export const toNewsletterFormValues = (row: Newsletter | undefined): NewsletterFormValues => ({
  name: row?.name ?? '',
  dateFrom: isoDatePart(row?.dateFrom),
  dateTo: isoDatePart(row?.dateTo),
  file: [],
})

/** The multipart fields of a save. */
export const toNewsletterInput = (id: number | undefined, v: NewsletterFormValues): NewsletterInput => ({
  id,
  name: v.name.trim(),
  dateFrom: v.dateFrom,
  dateTo: emptyToUndefined(v.dateTo),
  file: v.file[0],
})
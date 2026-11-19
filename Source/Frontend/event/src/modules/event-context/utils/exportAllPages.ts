import { answerKey, type AnswerValue } from './answerColumns'

/** The page size of an export: the API maximum, so the fewest calls read the whole list. */
export const EXPORT_PAGE_SIZE = 100

/** The safety stop of an export in pages (20,000 rows at the API maximum): a list never loops without end if a total is wrong. */
const EXPORT_MAX_PAGES = 200

/** One page of an attendee list as the export needs it: the rows, the total of the whole filter and the answers of this page. */
export interface ExportPage<TRow> {
  items: TRow[]
  totalCount: number
  answers: readonly AnswerValue[]
}

/**
 * Reads every page of an attendee list for the CSV export of the table and returns all rows. The answers of every page are written into `store` (the same map the answer columns
 * read), so the exported file has the answer cells of every row and not only of the page on screen.
 */
export const loadAllPages = async <TRow>(fetchPage: (pageNumber: number, pageSize: number) => Promise<ExportPage<TRow>>, store: Map<string, string>): Promise<TRow[]> => {
  const rows: TRow[] = []
  for (let pageNumber = 1; pageNumber <= EXPORT_MAX_PAGES; pageNumber += 1) {
    const page = await fetchPage(pageNumber, EXPORT_PAGE_SIZE)
    rows.push(...page.items)
    page.answers.forEach((item) => { store.set(answerKey(item.attendeeId, item.questionId), item.answer) })
    if (page.items.length === 0 || rows.length >= page.totalCount) break
  }
  return rows
}

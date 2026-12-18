import { ALL_ROWS_PAGE_SIZE } from '@app/components/dataTable/types'
import type { ApiResult, PagedResult } from './unwrapEnvelope'

/** The page size used to collect every row: the largest page the API accepts (backend `Constant.Paging.MaxPageSize`). */
export const EXPORT_PAGE_SIZE = 100

/** The most pages `fetchAllPages` reads (10,000 rows at the default page size); a bigger answer is refused instead of filling the browser's memory. */
export const EXPORT_MAX_PAGES = 100

/** The text of the refusal when the list is bigger than the export limit: it tells the person what to do. */
export const EXPORT_TOO_MANY_ROWS = 'Too Many Rows To Export. Narrow The Search And Try Again.'

/** What a page of a server list holds: the rows of the page and the total of rows that match. */
export interface PageOfRows<T> {
  items: T[]
  totalCount: number
}

/**
 * Reads every page of a server-paged list (page 1, 2, ... at `pageSize` rows) and returns all rows in order, for an export of the whole
 * filtered list. It stops when the rows collected reach the total, or when a page comes back empty, and throws `EXPORT_TOO_MANY_ROWS`
 * after `EXPORT_MAX_PAGES` pages. `fetchPage` carries the current search, sort and filters of the table.
 */
export async function fetchAllPages<T>(fetchPage: (pageNumber: number, pageSize: number) => Promise<PageOfRows<T>>, pageSize: number = EXPORT_PAGE_SIZE): Promise<T[]> {
  const rows: T[] = []
  for (let pageNumber = 1; pageNumber <= EXPORT_MAX_PAGES; pageNumber++) {
    const page = await fetchPage(pageNumber, pageSize)
    rows.push(...page.items)
    if (page.items.length === 0 || rows.length >= page.totalCount) return rows
  }
  throw new Error(EXPORT_TOO_MANY_ROWS)
}

/**
 * Runs a list call for one page, or for "All" (a page size from the table's All choice): then every page is read at `EXPORT_PAGE_SIZE` rows and answered as one page that holds all rows.
 * Only a list opted in with the table's `server.allowAll` can ask for it; the page cap of the API (100) and `EXPORT_MAX_PAGES` still apply.
 */
export async function fetchPageOrAll<Q extends { pageNumber: number; pageSize: number }, T>(query: Q, fetchPage: (query: Q) => Promise<ApiResult<PagedResult<T>>>): Promise<ApiResult<PagedResult<T>>> {
  if (query.pageSize < ALL_ROWS_PAGE_SIZE) return fetchPage(query)
  let last: ApiResult<PagedResult<T>> | undefined
  const items = await fetchAllPages<T>(async (pageNumber, pageSize) => {
    last = await fetchPage({ ...query, pageNumber, pageSize })
    return last.data
  })
  return { data: { items, totalCount: items.length, pageNumber: 1, pageSize: items.length }, statusCode: last?.statusCode ?? 200, statusMessage: last?.statusMessage ?? '' }
}

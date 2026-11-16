import { describe, expect, it } from 'vitest'
import { EXPORT_MAX_PAGES, EXPORT_TOO_MANY_ROWS, fetchAllPages, type PageOfRows } from './fetchAllPages'

/** A server list of `total` numbered rows, answered page by page as the API would. */
const serverOf = (total: number) => {
  const calls: number[][] = []
  const fetchPage = (pageNumber: number, pageSize: number): Promise<PageOfRows<number>> => {
    calls.push([pageNumber, pageSize])
    const start = (pageNumber - 1) * pageSize
    const items = Array.from({ length: Math.max(0, Math.min(pageSize, total - start)) }, (_, i) => start + i + 1)
    return Promise.resolve({ items, totalCount: total })
  }
  return { calls, fetchPage }
}

describe('fetchAllPages', () => {
  it('collects every row of several pages in order', async () => {
    const server = serverOf(250)
    const rows = await fetchAllPages(server.fetchPage)
    expect(rows).toHaveLength(250)
    expect(rows[0]).toBe(1)
    expect(rows[249]).toBe(250)
    expect(server.calls).toEqual([[1, 100], [2, 100], [3, 100]])
  })

  it('returns nothing for an empty list after one call', async () => {
    const server = serverOf(0)
    expect(await fetchAllPages(server.fetchPage)).toEqual([])
    expect(server.calls).toHaveLength(1)
  })

  it('stops after the last page when the total is an exact multiple of the page size', async () => {
    const server = serverOf(200)
    expect(await fetchAllPages(server.fetchPage)).toHaveLength(200)
    expect(server.calls).toHaveLength(2)
  })

  it('uses the page size it is given', async () => {
    const server = serverOf(7)
    expect(await fetchAllPages(server.fetchPage, 3)).toHaveLength(7)
    expect(server.calls).toEqual([[1, 3], [2, 3], [3, 3]])
  })

  it('refuses a list longer than the page cap instead of reading it all', async () => {
    const server = serverOf(EXPORT_MAX_PAGES * 100 + 1)
    await expect(fetchAllPages(server.fetchPage)).rejects.toThrow(EXPORT_TOO_MANY_ROWS)
    expect(server.calls).toHaveLength(EXPORT_MAX_PAGES)
  })

  it('stops when a page comes back empty although the total says more', async () => {
    const rows = await fetchAllPages((pageNumber): Promise<PageOfRows<number>> => Promise.resolve({ items: pageNumber === 1 ? [1, 2] : [], totalCount: 99 }))
    expect(rows).toEqual([1, 2])
  })
})

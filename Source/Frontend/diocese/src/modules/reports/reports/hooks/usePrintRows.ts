import { useCallback, useEffect, useRef, useState } from 'react'
import { flushSync } from 'react-dom'
import { notify } from '@app/components/feedback'

/** What a report hands its page so the page-header Print button can print it: `print` reads every row of the current list and opens the print dialog; `printing` is true while it works. */
export interface ReportPrinter {
  print: () => Promise<void>
  printing: boolean
}

/**
 * Print of a whole report list: `print` reads EVERY page of the list with the current search, sort and filters (`loadAll`, the one the CSV export uses), puts the rows in `rows` (the
 * print-only sheet renders them) and opens the browser's print dialog; the rows are dropped when printing ends. A failed read shows the toast titled with the page title.
 */
export function usePrintRows<T>(loadAll: () => Promise<T[]>, pageTitle: string) {
  //#region States
  const [rows, setRows] = useState<T[] | undefined>(undefined)
  const [printing, setPrinting] = useState(false)
  const loadRef = useRef(loadAll)
  //#endregion

  //#region Effects
  useEffect(() => { loadRef.current = loadAll })
  useEffect(() => {
    const clear = () => { setRows(undefined) }
    window.addEventListener('afterprint', clear)
    return () => { window.removeEventListener('afterprint', clear) }
  }, [])
  //#endregion

  //#region Handlers
  const print = useCallback(async () => {
    setPrinting(true)
    try {
      const all = await loadRef.current()
      flushSync(() => { setRows(all) })
      window.print()
    } catch (error) {
      notify.failure(pageTitle, error)
    } finally {
      setPrinting(false)
    }
  }, [pageTitle])
  //#endregion

  return { rows, printing, print }
}

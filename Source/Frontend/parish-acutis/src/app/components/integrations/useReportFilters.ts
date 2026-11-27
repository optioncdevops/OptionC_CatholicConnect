import { useState } from 'react'

/** The filters of a report page: each value by the Report API's parameter name ('' = all). */
export type ReportFilterValues = Record<string, string>

/** What `useReportFilters` gives a report page. */
export interface ReportFiltersState<T extends ReportFilterValues> {
  /** The filters as the user is editing them; bind each control's value to one of these. */
  filters: T
  /** Sets one filter; `null` (a cleared select) becomes '' (all). Use it in every control's onChange. */
  setFilter: (name: keyof T, value: string | null) => void
  /** The filters of the last Print, for `ReportViewer`; `null` before the first Print (no report is shown). */
  printedFilters: T | null
  /** The Print button's handler: shows the report for the current filters, with new data every time. */
  print: () => void
}

/**
 * The filter state of a report page, the same for every report: the values being edited, one setter for every control, and Print.
 * Each Print hands `ReportViewer` a new copy of the filters, which makes it load the report again from the server.
 */
export function useReportFilters<T extends ReportFilterValues>(initialFilters: T): ReportFiltersState<T> {
  const [filters, setFilters] = useState<T>(initialFilters)
  const [printedFilters, setPrintedFilters] = useState<T | null>(null)

  const setFilter = (name: keyof T, value: string | null) => {
    setFilters((current) => ({ ...current, [name]: value ?? '' }))
  }

  const print = () => {
    setPrintedFilters({ ...filters })
  }

  return { filters, setFilter, printedFilters, print }
}

import { lazy, Suspense } from 'react'
import { PrimaryCard, Skeleton } from '@app/components/ui'

// The DevExpress viewer is heavy, so it is downloaded only when a report is first shown.
const ReportDocumentViewer = lazy(() => import('./ReportDocumentViewer'))

/** The parameters of a report, by the names the Report API reads (`PrintCatalog`); an empty value means "all" and is not sent. */
export type ReportParameters = Readonly<Record<string, string | undefined>>

// Each parameters object gets its own number; a new object (every Print, from useReportFilters) gets a new number, so the report reloads.
const loadNumbers = new WeakMap<ReportParameters, number>()
let lastLoadNumber = 0
const loadNumberOf = (parameters: ReportParameters): number => {
  const known = loadNumbers.get(parameters)
  if (known !== undefined) return known
  lastLoadNumber += 1
  loadNumbers.set(parameters, lastLoadNumber)
  return lastLoadNumber
}

/** The props of the report viewer. */
export interface ReportViewerProps {
  /** The id of the card around the report, for example `cardDioceseReport`. */
  id: string
  /** The report name in the Report API (`PrintCatalog`), for example `DioceseList`. */
  report: string
  /** The filter values by the API's parameter names (`printedFilters` of `useReportFilters`); nothing is shown while it is `null`. */
  parameters: ReportParameters | null
  /** The height of the report; 75% of the window by default. */
  height?: string
}

/**
 * Shows a report of the Report API in a card: the DevExpress viewer (preview, print and export from its own toolbar), with a loader while it opens.
 * It loads the report again whenever it gets new parameters. The report URL, the API address and the token are handled inside.
 */
export function ReportViewer({ id, report, parameters, height = '75vh' }: ReportViewerProps) {
  if (!parameters) return null

  //#region Render
  return (
    <PrimaryCard id={id}>
      <Suspense fallback={<Skeleton height="lg" />}>
        <ReportDocumentViewer key={loadNumberOf(parameters)} report={report} parameters={parameters} height={height} />
      </Suspense>
    </PrimaryCard>
  )
  //#endregion
}

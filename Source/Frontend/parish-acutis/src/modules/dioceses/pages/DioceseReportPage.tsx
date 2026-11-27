import { lazy, Suspense, useState } from 'react'
import { Printer } from '@app/components/icons/fontAwesome'
import { InputField, Select } from '@app/components/formControls'
import { FilterAction, FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Button, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import type { DioceseReportFilters } from '../types/Diocese.types'
import { DIOCESE_REPORT_LIMITS } from '../validators/Diocese.validator'
import { DIOCESE_REPORT_STATUS_OPTIONS, INITIAL_DIOCESE_REPORT_FILTERS, toDioceseReportStatus, toDioceseReportUrl } from '../utils/dioceseUtils'

const DioceseReportViewer = lazy(() => import('./partials/DioceseReportViewer'))

const PAGE_TITLE = 'Diocese Report'

/**
 * The Diocese Report: the Diocese Details list on paper. The filters choose the dioceses; Print loads the Diocese List report of the Report API in
 * the DevExpress viewer, which previews, prints and exports it. The Report API checks the user's right on the Diocese feature and shows its own
 * message in the viewer when it refuses.
 */
export default function DioceseReportPage() {
  //#region States
  const [filters, setFilters] = useState<DioceseReportFilters>(INITIAL_DIOCESE_REPORT_FILTERS)
  const [reportUrl, setReportUrl] = useState<string | null>(null)
  const [printCount, setPrintCount] = useState(0)
  //#endregion

  //#region Handlers
  /** Loads the report for the current filters; a second Print with the same filters reloads it (the key changes). */
  const handlePrint = () => {
    setReportUrl(toDioceseReportUrl(filters))
    setPrintCount((count) => count + 1)
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description="Choose the dioceses and print the list." />
      <FilterBar>
        <InputField
          id="txtSearchDioceseReport"
          label="Search"
          placeholder="Enter code or name"
          autoFocus
          maxLength={DIOCESE_REPORT_LIMITS.search}
          value={filters.search}
          onChange={(e) => { setFilters((current) => ({ ...current, search: e.target.value })) }}
        />
        <Select
          id="ddlStatus"
          label="Status"
          placeholder="Select status"
          searchable={false}
          options={[...DIOCESE_REPORT_STATUS_OPTIONS]}
          value={filters.status}
          onChange={(value) => { setFilters((current) => ({ ...current, status: toDioceseReportStatus(value) })) }}
        />
        <FilterAction>
          <Button id="btnPrintDioceseReport" startIcon={<Icon as={Printer} />} onClick={handlePrint}>Print</Button>
        </FilterAction>
      </FilterBar>
      <Show when={reportUrl}>
        <PrimaryCard id="cardDioceseReport">
          <Suspense fallback={<Skeleton height="lg" />}>
            <DioceseReportViewer key={printCount} reportUrl={reportUrl ?? ''} />
          </Suspense>
        </PrimaryCard>
      </Show>
    </Stack>
  )
  //#endregion
}

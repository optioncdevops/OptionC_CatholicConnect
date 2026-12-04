import { useMemo, useState } from 'react'
import { CalendarCheck, FileSpreadsheet } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, PagePanel, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { toNumberOrUndefined } from '@app/utilities/valueConvert'
import { useReportCatalogue } from '../hooks/useSchoolReports'
import type { CatalogueReport } from '../types/SchoolReport.types'
import { adHocTypeOf } from '../utils/adHocReportUtils'
import { SCHOOL_REPORTS_TITLE, SCHOOL_REPORT_PATHS } from '../utils/schoolReportUtils'
import { ALL_VALUE } from '../validators/SchoolReport.validator'

/**
 * The school report catalogue of the legacy school system (legacy `/report-list`; menu "School Reports", feature 58): the general reports
 * the portal offers and the ad hoc reports the user may see, by category. A report without an API, or one the owner left out (the NYS,
 * Terra Nova, Healthy High Five and Religious Ed exports), is not listed. The legacy API sends the whole catalogue (a few dozen rows), so
 * the table pages and searches in the browser. A row opens its report.
 */
export default function SchoolReportListPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [category, setCategory] = useState<string>(ALL_VALUE)
  //#endregion

  //#region Functions
  const catalogue = useReportCatalogue(toNumberOrUndefined(category) ?? -1)
  const categoryOptions = useMemo(() => [{ value: ALL_VALUE, label: 'All Categories' }, ...(catalogue.data?.categories ?? [])], [catalogue.data])
  //#endregion

  //#region Handlers
  const handleOpen = (report: CatalogueReport) => {
    const { target } = report
    if (target.kind === 'schoolDays') void navigate(SCHOOL_REPORT_PATHS.schoolDays)
    else if (target.kind === 'report') void navigate(SCHOOL_REPORT_PATHS.report, { state: { report: target.report } })
    else {
      const type = adHocTypeOf(target.typeId)
      if (type) void navigate(SCHOOL_REPORT_PATHS.editAdHoc, { state: { type, id: target.id } })
    }
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CatalogueReport>[]>(() => [
    { id: 'id', header: 'Report Number', accessorKey: 'id' },
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'category', header: 'Category', accessorKey: 'category' },
    { id: 'type', header: 'Type', accessorKey: 'type' },
    { id: 'description', header: 'Description', accessorKey: 'description', enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  const actions = (
    <Row gap={2}>
      <Button id="btnSchoolDays" variant="outline" startIcon={<Icon as={CalendarCheck} />} onClick={() => { void navigate(SCHOOL_REPORT_PATHS.schoolDays) }}>School Days</Button>
      <Button id="btnAdHocReports" startIcon={<Icon as={FileSpreadsheet} />} onClick={() => { void navigate(SCHOOL_REPORT_PATHS.adHocList) }}>Ad Hoc Reports</Button>
    </Row>
  )
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={SCHOOL_REPORTS_TITLE} actions={actions} />
      <PagePanel>
        <Show when={catalogue.error}>
          <Alert tone="danger" title={SCHOOL_REPORTS_TITLE}>{errorMessage(catalogue.error)}</Alert>
        </Show>
        <FilterBar>
          <Select id="filterCategory" label="Category" placeholder="Select category" clearable={false} options={categoryOptions} value={category} onChange={(value) => { setCategory(value ?? ALL_VALUE) }} />
        </FilterBar>
        <DataTable
          id="tblSchoolReports"
          level="secondary"
          columns={columns}
          data={catalogue.data?.reports ?? []}
          getRowId={(row) => row.key}
          loading={catalogue.isLoading || catalogue.isFetching}
          exportFileName="school-reports"
          onRowClick={handleOpen}
          emptyTitle="No Reports Found"
          emptyDescription="The school system lists no report of this category."
        />
      </PagePanel>
    </Stack>
  )
  //#endregion
}

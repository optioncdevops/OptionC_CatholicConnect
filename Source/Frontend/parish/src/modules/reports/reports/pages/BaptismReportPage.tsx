import { useMemo, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Award } from '@app/components/icons/fontAwesome'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useBaptismReport } from '../hooks/useReports'
import type { BaptismReportRow, ReportRangeFormValues } from '../types/Report.types'
import { REPORT_PATHS, defaultYearFilters, godparentNames, registerReference, toRangeFilter, toRangeQuery } from '../utils/reportUtils'
import { RangeFilterForm } from './partials/RangeFilterForm'
import { ReportActions } from './partials/ReportActions'

const PAGE_TITLE = 'Baptism Report'

/**
 * Baptism Report (legacy `baptism-report`, feature 79; P78): the live baptism entries of the parish dated in the range, oldest first (the legacy page
 * called the Diocese report with the diocese and a parish select from the browser). Sorted on the server (`code`, `name`, `baptismDate`, `ministerName`). The last twelve months by default; Print and Export To Excel (the export also holds the parents and the register book reference in
 * their own columns). The certificate icon of a row opens its Baptism Certificate (DevExpress, Report API) at `/baptism-report-certificate`.
 */
export default function BaptismReportPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [filters, setFilters] = useState<ReportRangeFormValues>(defaultYearFilters)
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useBaptismReport(toRangeQuery(filters, state))
  //#endregion

  //#region Handlers
  const apply = (values: ReportRangeFormValues) => {
    setFilters(values)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<BaptismReportRow>[]>(() => [
    { id: 'code', header: 'Baptism Code', accessorKey: 'code' },
    { id: 'name', header: 'Name', accessorKey: 'personName' },
    { id: 'familyName', header: 'Family Name', accessorFn: (row) => row.familyName ?? '', enableSorting: false },
    { id: 'baptismName', header: 'Baptism Name', accessorKey: 'baptismName', enableSorting: false },
    { id: 'fatherName', header: 'Father Name', accessorKey: 'fatherName', enableSorting: false },
    { id: 'motherName', header: 'Mother Name', accessorKey: 'motherName', enableSorting: false },
    { id: 'godparents', header: 'Godparents', accessorFn: (row) => godparentNames(row), enableSorting: false },
    { id: 'dateOfBirth', header: 'Date Of Birth', accessorFn: (row) => formatDate(row.dateOfBirth), enableSorting: false },
    { id: 'baptismDate', header: 'Baptism Date', accessorFn: (row) => formatDate(row.baptismDate) },
    { id: 'place', header: 'Place', accessorKey: 'place', enableSorting: false },
    { id: 'ministerName', header: 'Minister', accessorKey: 'ministerName' },
    { id: 'register', header: 'Register', accessorFn: (row) => registerReference(row), enableSorting: false },
    actionsColumn<BaptismReportRow>((row) => [
      { key: 'certificate', id: 'ibtnBaptismCertificate', label: 'Generate Certificate', icon: <Icon as={Award} />, onSelect: () => { void navigate(REPORT_PATHS.baptismCertificate, { state: { id: row.id } }) } },
    ], (row) => row.personName),
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <RangeFilterForm id="formBaptismReport" pageTitle={PAGE_TITLE} defaultValues={filters} loading={isFetching} onApply={apply} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblBaptismReport"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => intToText(row.id)}
        loading={isLoading || isFetching}
        toolbarActions={<ReportActions request={{ kind: 'baptisms', filter: toRangeFilter(filters, state) }} pageTitle={PAGE_TITLE} backTo={REPORT_PATHS.baptisms} disabled={!data || data.totalCount === 0} />}
        emptyTitle="No Baptisms Found"
        emptyDescription="No entry is dated in this range. Try a different range or search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}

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
import { useEucharistReport } from '../hooks/useReports'
import type { EucharistReportRow, ReportRangeFormValues } from '../types/Report.types'
import { REPORT_PATHS, defaultYearFilters, registerReference, toRangeFilter, toRangeQuery } from '../utils/reportUtils'
import { RangeFilterForm } from './partials/RangeFilterForm'
import { ReportActions } from './partials/ReportActions'

const PAGE_TITLE = 'Holy Eucharist Report'

/**
 * Holy Eucharist Report (legacy `eucharist-report`, feature 80; P78): the live first holy communion entries of the parish dated in the range, oldest
 * first (the legacy filtered on the member's current parish). Sorted on the server (`code`, `name`, `eucharistDate`, `ministerName`). The last twelve months by default; Print and Export To Excel (the export also holds the parents and the register book reference in
 * their own columns). The certificate icon of a row opens its First Holy Communion Certificate (DevExpress, Report API) at `/holy-communion-report-certificate`.
 */
export default function EucharistReportPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [filters, setFilters] = useState<ReportRangeFormValues>(defaultYearFilters)
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useEucharistReport(toRangeQuery(filters, state))
  //#endregion

  //#region Handlers
  const apply = (values: ReportRangeFormValues) => {
    setFilters(values)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<EucharistReportRow>[]>(() => [
    { id: 'code', header: 'Holy Eucharist Code', accessorKey: 'code' },
    { id: 'name', header: 'Name', accessorKey: 'personName' },
    { id: 'familyName', header: 'Family Name', accessorFn: (row) => row.familyName ?? '', enableSorting: false },
    { id: 'fatherName', header: 'Father Name', accessorFn: (row) => row.fatherName ?? '', enableSorting: false },
    { id: 'motherName', header: 'Mother Name', accessorFn: (row) => row.motherName ?? '', enableSorting: false },
    { id: 'eucharistDate', header: 'Holy Eucharist Date', accessorFn: (row) => formatDate(row.eucharistDate) },
    { id: 'reconciliationDate', header: 'First Reconciliation Date', accessorFn: (row) => formatDate(row.reconciliationDate), enableSorting: false },
    { id: 'place', header: 'Place', accessorKey: 'place', enableSorting: false },
    { id: 'ministerName', header: 'Minister', accessorKey: 'ministerName' },
    { id: 'register', header: 'Register', accessorFn: (row) => registerReference(row), enableSorting: false },
    actionsColumn<EucharistReportRow>((row) => [
      { key: 'certificate', id: 'ibtnHolyCommunionCertificate', label: 'Generate Certificate', icon: <Icon as={Award} />, onSelect: () => { void navigate(REPORT_PATHS.holyCommunionCertificate, { state: { id: row.id } }) } },
    ], (row) => row.personName),
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <RangeFilterForm id="formEucharistReport" pageTitle={PAGE_TITLE} defaultValues={filters} loading={isFetching} onApply={apply} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblEucharistReport"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => intToText(row.id)}
        loading={isLoading || isFetching}
        toolbarActions={<ReportActions request={{ kind: 'eucharists', filter: toRangeFilter(filters, state) }} pageTitle={PAGE_TITLE} backTo={REPORT_PATHS.eucharists} disabled={!data || data.totalCount === 0} />}
        emptyTitle="No Holy Eucharist Entries Found"
        emptyDescription="No entry is dated in this range. Try a different range or search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}

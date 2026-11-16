import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useMatrimonyReport } from '../hooks/useReports'
import type { MatrimonyReportRow, ReportRangeFormValues } from '../types/Report.types'
import { REPORT_PATHS, defaultYearFilters, registerReference, toRangeFilter, toRangeQuery } from '../utils/reportUtils'
import { RangeFilterForm } from './partials/RangeFilterForm'
import { ReportActions } from './partials/ReportActions'

const PAGE_TITLE = 'Matrimony Report'

/**
 * Matrimony Report (legacy `marriage-report`, feature 82; P78): the live marriages of the parish dated in the range, oldest first (the legacy page
 * showed one page of the register without a range). Sorted on the server (`code`, `groomName`, `brideName`, `marriageDate`, `ministerName`). The last twelve months by default; Print and Export To Excel (the export also holds the parents and the register book reference in
 * their own columns).
 */
export default function MatrimonyReportPage() {
  //#region States
  const [filters, setFilters] = useState<ReportRangeFormValues>(defaultYearFilters)
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useMatrimonyReport(toRangeQuery(filters, state))
  //#endregion

  //#region Handlers
  const apply = (values: ReportRangeFormValues) => {
    setFilters(values)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MatrimonyReportRow>[]>(() => [
    { id: 'code', header: 'Matrimony Id', accessorKey: 'code' },
    { id: 'groomName', header: 'Bridegroom', accessorKey: 'groomName' },
    { id: 'brideName', header: 'Bride', accessorKey: 'brideName' },
    { id: 'marriageDate', header: 'Marriage Date', accessorFn: (row) => formatDate(row.marriageDate) },
    { id: 'firstWitnessName', header: 'First Witness', accessorKey: 'firstWitnessName', enableSorting: false },
    { id: 'secondWitnessName', header: 'Second Witness', accessorKey: 'secondWitnessName', enableSorting: false },
    { id: 'place', header: 'Place', accessorKey: 'place', enableSorting: false },
    { id: 'ministerName', header: 'Minister', accessorKey: 'ministerName' },
    { id: 'register', header: 'Register', accessorFn: (row) => registerReference(row), enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <RangeFilterForm id="formMatrimonyReport" pageTitle={PAGE_TITLE} defaultValues={filters} loading={isFetching} onApply={apply} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblMatrimonyReport"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => intToText(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by bridegroom, bride or matrimony id"
        toolbarActions={<ReportActions request={{ kind: 'matrimonies', filter: toRangeFilter(filters, state) }} pageTitle={PAGE_TITLE} backTo={REPORT_PATHS.matrimonies} disabled={!data || data.totalCount === 0} />}
        emptyTitle="No Marriages Found"
        emptyDescription="No entry is dated in this range. Try a different range or search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}

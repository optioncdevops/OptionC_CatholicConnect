import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useFuneralReport } from '../hooks/useReports'
import type { FuneralReportRow, ReportRangeFormValues } from '../types/Report.types'
import { REPORT_PATHS, defaultYearFilters, registerReference, toRangeFilter, toRangeQuery } from '../utils/reportUtils'
import { RangeFilterForm } from './partials/RangeFilterForm'
import { ReportActions } from './partials/ReportActions'

const PAGE_TITLE = 'Bereavement And Funeral Report'

/**
 * Bereavement And Funeral Report (legacy `burial-report`, feature 83; P78): the live funeral entries of the parish whose date of death is in the
 * range, oldest first. Sorted on the server (`code`, `name`, `dateOfDeath`, `burialDate`, `ministerName`). The last twelve months by default; Print and Export To Excel (the export also holds the parents and the register book reference in
 * their own columns).
 */
export default function FuneralReportPage() {
  //#region States
  const [filters, setFilters] = useState<ReportRangeFormValues>(defaultYearFilters)
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useFuneralReport(toRangeQuery(filters, state))
  //#endregion

  //#region Handlers
  const apply = (values: ReportRangeFormValues) => {
    setFilters(values)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<FuneralReportRow>[]>(() => [
    { id: 'code', header: 'Funeral Id', accessorKey: 'code' },
    { id: 'name', header: 'Name', accessorKey: 'personName' },
    { id: 'familyName', header: 'Family Name', accessorFn: (row) => row.familyName ?? '', enableSorting: false },
    { id: 'dateOfDeath', header: 'Date Of Death', accessorFn: (row) => formatDate(row.dateOfDeath) },
    { id: 'placeOfDeath', header: 'Place Of Death', accessorKey: 'placeOfDeath', enableSorting: false },
    { id: 'causeOfDeath', header: 'Cause Of Death', accessorFn: (row) => row.causeOfDeath ?? '', enableSorting: false },
    { id: 'burialDate', header: 'Burial Date', accessorFn: (row) => formatDate(row.burialDate) },
    { id: 'burialPlace', header: 'Burial Place', accessorFn: (row) => row.burialPlace ?? '', enableSorting: false },
    { id: 'ministerName', header: 'Minister', accessorKey: 'ministerName' },
    { id: 'register', header: 'Register', accessorFn: (row) => registerReference(row), enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <RangeFilterForm id="formFuneralReport" pageTitle={PAGE_TITLE} defaultValues={filters} loading={isFetching} onApply={apply} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblFuneralReport"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => intToText(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name or funeral id"
        toolbarActions={<ReportActions request={{ kind: 'funerals', filter: toRangeFilter(filters, state) }} pageTitle={PAGE_TITLE} backTo={REPORT_PATHS.funerals} disabled={!data || data.totalCount === 0} />}
        emptyTitle="No Funerals Found"
        emptyDescription="No entry is dated in this range. Try a different range or search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}

import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Stack } from '@app/components/layout'
import { formatDate } from '@app/utilities/dateFormat'
import { ReportTable, type ReportTabProps } from '../../components/ReportTable'
import { useCongregationWorkReport } from '../../hooks/useReports'
import type { CongregationWorkReportRow } from '../../types/CongregationReport.types'
import { ACTIVE_OPTIONS, EMPTY_REPORT_FILTER, congregationText, toPlaceQuery, type CongregationReportFilter } from '../../utils/congregationReportUtils'
import { REPORT_TITLES, activeText } from '../../utils/reportUtils'
import { CongregationReportFilterBar } from './CongregationReportFilterBar'

/**
 * The Works tab of the Congregation Report: the works (schools, hospitals, ...) of every congregation present in the diocese with their type, parish, city and head (the current
 * Principal or Administrator), paged, sorted and searched (work or congregation name) on the server.
 */
export function CongregationWorksTab({ onPrintChange }: ReportTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filter, setFilter] = useState<CongregationReportFilter>(EMPTY_REPORT_FILTER)
  //#endregion

  //#region Functions
  const { list, loadAll } = useCongregationWorkReport(toPlaceQuery(state, filter))
  //#endregion

  //#region Handlers
  const handleFilterChange = (next: CongregationReportFilter) => {
    setFilter(next)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CongregationWorkReportRow>[]>(() => [
    { id: 'congregation', header: 'Congregation', accessorFn: (row) => congregationText(row) },
    { id: 'name', header: 'Work', accessorKey: 'name' },
    { id: 'type', header: 'Type', accessorKey: 'workTypeName' },
    { id: 'parish', header: 'Parish', accessorFn: (row) => row.parishName ?? '-' },
    { id: 'city', header: 'City', accessorFn: (row) => row.city ?? '-' },
    { id: 'head', header: 'Head', accessorFn: (row) => row.headName ?? '-', enableSorting: false },
    { id: 'startedOn', header: 'Started On', accessorFn: (row) => (row.startedOn === null ? '-' : formatDate(row.startedOn)) },
    { id: 'active', header: 'Status', accessorFn: (row) => activeText(row.isActive) },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <CongregationReportFilterBar
        idPart="Works"
        filter={filter}
        onChange={handleFilterChange}
        extra={{ id: 'filterWorksActive', label: 'Status', placeholder: 'All', options: ACTIVE_OPTIONS }}
      />
      <ReportTable
        id="tblCongregationReportWorks"
        pageTitle={REPORT_TITLES.congregations}
        columns={columns}
        page={list.data}
        loading={list.isLoading || list.isFetching}
        error={list.error}
        state={state}
        onStateChange={setState}
        loadAll={loadAll}
        exportFileName="congregation-works"
        getRowId={(row) => String(row.id)}
        searchPlaceholder="Search by work or congregation..."
        printSubtitle={['Works']}
        onPrintChange={onPrintChange}
        emptyTitle="No Works Found"
        emptyDescription="Try a different search or filter."
      />
    </Stack>
  )
  //#endregion
}

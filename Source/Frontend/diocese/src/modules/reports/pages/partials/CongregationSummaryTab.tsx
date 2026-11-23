import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Stack } from '@app/components/layout'
import { ReportTable, type ReportTabProps } from '../../components/ReportTable'
import { useCongregationSummaryReport } from '../../hooks/useReports'
import type { CongregationSummaryRow } from '../../types/CongregationReport.types'
import {
  EMPTY_REPORT_FILTER,
  PRESENCE_STATUS_OPTIONS,
  congregationText,
  congregationTypeText,
  presenceStatusText,
  toSummaryQuery,
  type CongregationReportFilter,
} from '../../utils/congregationReportUtils'
import { REPORT_TITLES } from '../../utils/reportUtils'
import { CongregationReportFilterBar } from './CongregationReportFilterBar'

/**
 * The Summary tab of the Congregation Report: one row per congregation present in the diocese with its houses, members (status 1 to 5) and the members by status, in formation
 * (the RC3 rule), away now, overdue, works and parishes, paged, sorted (congregation, type, province, status, houses, members, away now) and searched on the server.
 */
export function CongregationSummaryTab({ onPrintChange }: ReportTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filter, setFilter] = useState<CongregationReportFilter>(EMPTY_REPORT_FILTER)
  //#endregion

  //#region Functions
  const { list, loadAll } = useCongregationSummaryReport(toSummaryQuery(state, filter))
  //#endregion

  //#region Handlers
  const handleFilterChange = (next: CongregationReportFilter) => {
    setFilter(next)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CongregationSummaryRow>[]>(() => [
    { id: 'congregation', header: 'Congregation', accessorFn: (row) => congregationText(row) },
    { id: 'type', header: 'Type', accessorFn: (row) => congregationTypeText(row.congregationType) },
    { id: 'province', header: 'Province', accessorFn: (row) => row.provinceName ?? '-' },
    { id: 'status', header: 'Status', accessorFn: (row) => presenceStatusText(row.presenceStatus) },
    { id: 'houses', header: 'Houses', accessorKey: 'houseCount', meta: { align: 'right' } },
    { id: 'members', header: 'Members', accessorKey: 'memberCount', meta: { align: 'right' } },
    { id: 'active', header: 'Active', accessorKey: 'statusActiveCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'inFormation', header: 'In Formation', accessorKey: 'inFormationCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'retired', header: 'Retired', accessorKey: 'statusRetiredCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'infirm', header: 'Infirm', accessorKey: 'statusInfirmCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'exclaustrated', header: 'Exclaustrated', accessorKey: 'statusExclaustratedCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'left', header: 'Left', accessorKey: 'statusLeftCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'deceased', header: 'Deceased', accessorKey: 'statusDeceasedCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'awayNow', header: 'Away Now', accessorKey: 'awayNowCount', meta: { align: 'right' } },
    { id: 'overdue', header: 'Overdue', accessorKey: 'overdueCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'works', header: 'Works', accessorKey: 'workCount', enableSorting: false, meta: { align: 'right' } },
    { id: 'parishes', header: 'Parishes', accessorKey: 'parishCount', enableSorting: false, meta: { align: 'right' } },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <CongregationReportFilterBar
        idPart="Summary"
        filter={filter}
        onChange={handleFilterChange}
        status={{ id: 'filterSummaryStatus', label: 'Status', placeholder: 'All Statuses', options: PRESENCE_STATUS_OPTIONS }}
      />
      <ReportTable
        id="tblCongregationReportSummary"
        pageTitle={REPORT_TITLES.congregations}
        columns={columns}
        page={list.data}
        loading={list.isLoading || list.isFetching}
        error={list.error}
        state={state}
        onStateChange={setState}
        loadAll={loadAll}
        exportFileName="congregation-summary"
        getRowId={(row) => String(row.presenceId)}
        searchPlaceholder="Search by congregation, abbreviation or diocese..."
        printSubtitle={['Summary']}
        onPrintChange={onPrintChange}
        emptyTitle="No Congregations Found"
        emptyDescription="Try a different search or filter."
      />
    </Stack>
  )
  //#endregion
}

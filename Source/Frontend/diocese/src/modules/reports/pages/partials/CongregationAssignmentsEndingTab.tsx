import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Stack } from '@app/components/layout'
import { Badge } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { ReportTable, type ReportTabProps } from '../../components/ReportTable'
import { useCongregationAssignmentsEndingReport } from '../../hooks/useReports'
import type { CongregationAssignmentEndingRow } from '../../types/CongregationReport.types'
import {
  DEFAULT_ENDING_DAYS,
  EMPTY_REPORT_FILTER,
  ENDING_DAYS_OPTIONS,
  ENDING_STATUS_OPTIONS,
  assignmentKindText,
  congregationText,
  countText,
  endingStatusText,
  overdueTone,
  reportMemberName,
  toAssignmentsEndingQuery,
  type CongregationReportFilter,
} from '../../utils/congregationReportUtils'
import { REPORT_TITLES } from '../../utils/reportUtils'
import { CongregationReportFilterBar } from './CongregationReportFilterBar'

/**
 * The Assignments Ending tab of the Congregation Report: the temporary assignments that end within the chosen window (30 days by default) or are already past their expected end,
 * soonest first, with the days left (negative when overdue), paged, sorted and searched on the server.
 */
export function CongregationAssignmentsEndingTab({ onPrintChange }: ReportTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filter, setFilter] = useState<CongregationReportFilter>({ ...EMPTY_REPORT_FILTER, extra: DEFAULT_ENDING_DAYS })
  //#endregion

  //#region Functions
  const { list, loadAll } = useCongregationAssignmentsEndingReport(toAssignmentsEndingQuery(state, filter))
  //#endregion

  //#region Handlers
  const handleFilterChange = (next: CongregationReportFilter) => {
    setFilter({ ...next, extra: next.extra === '' ? DEFAULT_ENDING_DAYS : next.extra })
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CongregationAssignmentEndingRow>[]>(() => [
    { id: 'member', header: 'Member', accessorFn: (row) => reportMemberName(row) },
    { id: 'congregation', header: 'Congregation', accessorFn: (row) => congregationText(row) },
    { id: 'kind', header: 'Kind', accessorFn: (row) => assignmentKindText(row.assignmentKind) },
    { id: 'place', header: 'Place', accessorFn: (row) => row.targetName ?? '-' },
    { id: 'role', header: 'Role', accessorKey: 'roleName' },
    { id: 'startDate', header: 'Start Date', accessorFn: (row) => formatDate(row.startDate) },
    { id: 'expectedEndDate', header: 'Expected End Date', accessorFn: (row) => formatDate(row.expectedEndDate) },
    { id: 'daysLeft', header: 'Days Left', accessorFn: (row) => countText(row.daysLeft), enableSorting: false, meta: { align: 'right' } },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => endingStatusText(row.assignmentStatus),
      cell: ({ row }) => <Badge tone={overdueTone(row.original.assignmentStatus)} dot>{endingStatusText(row.original.assignmentStatus)}</Badge>,
    },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <CongregationReportFilterBar
        idPart="Ending"
        filter={filter}
        onChange={handleFilterChange}
        status={{ id: 'filterEndingStatus', label: 'Status', placeholder: 'All', options: ENDING_STATUS_OPTIONS }}
        extra={{ id: 'filterEndingDays', label: 'Within', placeholder: 'Select window', options: ENDING_DAYS_OPTIONS, clearable: false }}
      />
      <ReportTable
        id="tblCongregationReportAssignmentsEnding"
        pageTitle={REPORT_TITLES.congregations}
        columns={columns}
        page={list.data}
        loading={list.isLoading || list.isFetching}
        error={list.error}
        state={state}
        onStateChange={setState}
        loadAll={loadAll}
        exportFileName="congregation-assignments-ending"
        getRowId={(row) => String(row.id)}
        searchPlaceholder="Search by member or place..."
        printSubtitle={['Assignments Ending']}
        onPrintChange={onPrintChange}
        emptyTitle="No Assignments Ending"
        emptyDescription="Try a longer window or a different filter."
      />
    </Stack>
  )
  //#endregion
}

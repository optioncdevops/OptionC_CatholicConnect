import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Stack } from '@app/components/layout'
import { Badge } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { ReportTable, type ReportTabProps } from '../../components/ReportTable'
import { useCongregationAwayReport } from '../../hooks/useReports'
import type { CongregationAwayRow } from '../../types/CongregationReport.types'
import {
  ABROAD_OPTIONS,
  AWAY_STATUS_OPTIONS,
  EMPTY_REPORT_FILTER,
  awayStatusText,
  congregationText,
  countText,
  overdueTone,
  reportMemberName,
  toAwayQuery,
  type CongregationReportFilter,
} from '../../utils/congregationReportUtils'
import { REPORT_TITLES, yesNoText } from '../../utils/reportUtils'
import { CongregationReportFilterBar } from './CongregationReportFilterBar'

/**
 * The Away & Overdue tab of the Congregation Report: the religious of the diocese away now (an absence started on or before today and not returned) or only the overdue ones, with
 * the abroad flag (the country differs from the diocese's), the days overdue and the contact while away, paged, sorted and searched on the server.
 */
export function CongregationAwayTab({ onPrintChange }: ReportTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filter, setFilter] = useState<CongregationReportFilter>(EMPTY_REPORT_FILTER)
  //#endregion

  //#region Functions
  const { list, loadAll } = useCongregationAwayReport(toAwayQuery(state, filter))
  //#endregion

  //#region Handlers
  const handleFilterChange = (next: CongregationReportFilter) => {
    setFilter(next)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CongregationAwayRow>[]>(() => [
    { id: 'member', header: 'Member', accessorFn: (row) => reportMemberName(row) },
    { id: 'congregation', header: 'Congregation', accessorFn: (row) => congregationText(row) },
    { id: 'purpose', header: 'Purpose', accessorKey: 'absencePurposeName' },
    { id: 'country', header: 'Country', accessorKey: 'countryName' },
    { id: 'abroad', header: 'Abroad', accessorFn: (row) => yesNoText(row.isAbroad), enableSorting: false },
    { id: 'city', header: 'City', accessorFn: (row) => row.city ?? '-' },
    { id: 'hostInstitution', header: 'Host Institution', accessorFn: (row) => row.hostInstitution ?? '-', enableSorting: false },
    { id: 'startDate', header: 'Start Date', accessorFn: (row) => formatDate(row.startDate) },
    { id: 'expectedReturnDate', header: 'Expected Return Date', accessorFn: (row) => (row.expectedReturnDate === null ? '-' : formatDate(row.expectedReturnDate)) },
    { id: 'daysOverdue', header: 'Days Overdue', accessorFn: (row) => countText(row.daysOverdue), enableSorting: false, meta: { align: 'right' } },
    { id: 'contactPhone', header: 'Contact Phone', accessorFn: (row) => row.contactPhone ?? '-', enableSorting: false },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => awayStatusText(row.absenceStatus),
      cell: ({ row }) => <Badge tone={overdueTone(row.original.absenceStatus)} dot>{awayStatusText(row.original.absenceStatus)}</Badge>,
    },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <CongregationReportFilterBar
        idPart="Away"
        filter={filter}
        onChange={handleFilterChange}
        status={{ id: 'filterAwayStatus', label: 'Status', placeholder: 'Away Now', options: AWAY_STATUS_OPTIONS }}
        extra={{ id: 'filterAwayAbroad', label: 'Abroad', placeholder: 'All', options: ABROAD_OPTIONS }}
      />
      <ReportTable
        id="tblCongregationReportAway"
        pageTitle={REPORT_TITLES.congregations}
        columns={columns}
        page={list.data}
        loading={list.isLoading || list.isFetching}
        error={list.error}
        state={state}
        onStateChange={setState}
        loadAll={loadAll}
        exportFileName="congregation-away-overdue"
        getRowId={(row) => String(row.id)}
        searchPlaceholder="Search by member, city or host institution..."
        printSubtitle={['Away & Overdue']}
        onPrintChange={onPrintChange}
        emptyTitle="No Religious Away"
        emptyDescription="Try a different search or filter."
      />
    </Stack>
  )
  //#endregion
}

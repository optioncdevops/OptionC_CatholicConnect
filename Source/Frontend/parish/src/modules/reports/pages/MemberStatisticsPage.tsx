import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useRegisteredMembers } from '../hooks/useReports'
import type { MemberListReportRow, ReportRangeFormValues } from '../types/Report.types'
import { REPORT_PATHS, defaultRecentFilters, statusText, toRangeFilter, toRangeQuery } from '../utils/reportUtils'
import { RangeFilterForm } from './partials/RangeFilterForm'
import { ReportActions } from './partials/ReportActions'

const PAGE_TITLE = 'Member Statistics'

/**
 * Member Statistics (legacy `member-statistic`, feature 74): the members of the parish added in the range (the legacy counted every role and sorted the dates as
 * text), the last six months by default, latest first. Paged, searched and sorted on the server (`registeredOn`, `name`, `familyName`, `code`, `status`), with
 * Print and Export To Excel.
 */
export default function MemberStatisticsPage() {
  //#region States
  const [filters, setFilters] = useState<ReportRangeFormValues>(defaultRecentFilters)
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useRegisteredMembers(toRangeQuery(filters, state))
  //#endregion

  //#region Handlers
  const apply = (values: ReportRangeFormValues) => {
    setFilters(values)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MemberListReportRow>[]>(() => [
    { id: 'code', header: 'Id', accessorKey: 'code' },
    { id: 'name', header: 'Member Name', accessorKey: 'fullName' },
    { id: 'familyName', header: 'Family Name', accessorKey: 'familyName' },
    { id: 'email', header: 'Email', accessorFn: (row) => row.email ?? '', enableSorting: false },
    { id: 'mobile', header: 'Mobile Number', accessorKey: 'mobile', enableSorting: false },
    { id: 'dateOfBirth', header: 'Date Of Birth', accessorFn: (row) => formatDate(row.dateOfBirth), enableSorting: false },
    { id: 'registeredOn', header: 'Registered Date', accessorFn: (row) => formatDate(row.registeredOn) },
    { id: 'city', header: 'City', accessorKey: 'city', enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => statusText(row.isActive), cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'}>{statusText(row.original.isActive)}</Badge> },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <RangeFilterForm id="formMemberStatistics" pageTitle={PAGE_TITLE} defaultValues={filters} loading={isFetching} onApply={apply} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblMemberStatistics"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name, id or family"
        toolbarActions={<ReportActions request={{ kind: 'registeredMembers', filter: toRangeFilter(filters, state) }} pageTitle={PAGE_TITLE} backTo={REPORT_PATHS.registeredMembers} disabled={!data || data.totalCount === 0} />}
        emptyTitle="No Members Found"
        emptyDescription="No member was added in this range. Try a different range or search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}

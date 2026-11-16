import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useBirthdays } from '../hooks/useReports'
import type { MemberReportRow, ReportRangeFormValues } from '../types/Report.types'
import { REPORT_PATHS, defaultBirthdayFilters, toRangeFilter, toRangeQuery } from '../utils/reportUtils'
import { RangeFilterForm } from './partials/RangeFilterForm'
import { ReportActions } from './partials/ReportActions'

const PAGE_TITLE = 'Birthday Report'

/**
 * Birthday Report (legacy `birthday-reports`, feature 72): the active members of the parish whose birthday (month and day) falls in the range, which may cross
 * the new year (a year or more lists everyone); this month by default, in the order of the birthdays. Paged, searched (prefix of the name, id or family) and
 * sorted on the server (`birthday`, `name`, `familyName`, `code`), with Print and Export To Excel.
 */
export default function BirthdayReportPage() {
  //#region States
  const [filters, setFilters] = useState<ReportRangeFormValues>(defaultBirthdayFilters)
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useBirthdays(toRangeQuery(filters, state))
  //#endregion

  //#region Handlers
  const apply = (values: ReportRangeFormValues) => {
    setFilters(values)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MemberReportRow>[]>(() => [
    { id: 'code', header: 'Id', accessorKey: 'code' },
    { id: 'name', header: 'Member Name', accessorKey: 'fullName' },
    { id: 'familyName', header: 'Family Name', accessorKey: 'familyName' },
    { id: 'birthday', header: 'Date Of Birth', accessorFn: (row) => formatDate(row.dateOfBirth) },
    { id: 'mobile', header: 'Mobile Number', accessorKey: 'mobile', enableSorting: false },
    { id: 'email', header: 'Email', accessorFn: (row) => row.email ?? '', enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <RangeFilterForm id="formBirthdayReport" pageTitle={PAGE_TITLE} defaultValues={filters} loading={isFetching} onApply={apply} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblBirthdayReport"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name, id or family"
        toolbarActions={<ReportActions request={{ kind: 'birthdays', filter: toRangeFilter(filters, state) }} pageTitle={PAGE_TITLE} backTo={REPORT_PATHS.birthdays} disabled={!data || data.totalCount === 0} />}
        emptyTitle="No Birthdays Found"
        emptyDescription="Try a different range or search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}

import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useMinistries } from '../hooks/useReports'
import type { MinistryReportRow } from '../types/Report.types'
import { MINISTRY_KIND_OPTIONS, REPORT_PATHS, ministryKindText, statusText, toMinistryFilter, toMinistryQuery } from '../utils/reportUtils'
import { ReportActions } from './partials/ReportActions'

const PAGE_TITLE = 'Parish Ministries Report'

/**
 * Parish Ministries Report (legacy `parish-ministries-custom-report`, feature 97; P77): the councils, associations and communities of the parish, one kind or
 * all, with the active directors, the establishment date, the status and the active member count (commissions are not migrated, P40). Paged, searched and
 * sorted on the server (`kind`, `name`, `establishedOn`, `status`), with Print and Export To Excel.
 */
export default function ParishMinistriesReportPage() {
  //#region States
  const [kind, setKind] = useState('')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const { data, isLoading, isFetching, error } = useMinistries(toMinistryQuery(kind, state))
  //#endregion

  //#region Handlers
  const changeKind = (value: string) => {
    setKind(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MinistryReportRow>[]>(() => [
    { id: 'kind', header: 'Ministry Type', accessorFn: (row) => ministryKindText(row.kind) },
    { id: 'name', header: 'Ministry Name', accessorKey: 'name' },
    { id: 'directorNames', header: 'Ministry Head', accessorFn: (row) => row.directorNames ?? '', enableSorting: false },
    { id: 'establishedOn', header: 'Date Established', accessorFn: (row) => formatDate(row.establishedOn) },
    { id: 'status', header: 'Status', accessorFn: (row) => statusText(row.isActive), cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'}>{statusText(row.original.isActive)}</Badge> },
    { id: 'activeMemberCount', header: 'Active Members', accessorFn: (row) => intToText(row.activeMemberCount), enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <FilterBar>
        <Select id="ddlMinistryType" label="Ministry Type" value={kind} placeholder="All" options={[...MINISTRY_KIND_OPTIONS]} searchable={false} onChange={(value) => { changeKind((value ?? '')) }} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblParishMinistries"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => intToText(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by ministry name"
        toolbarActions={<ReportActions request={{ kind: 'ministries', filter: toMinistryFilter(kind, state) }} pageTitle={PAGE_TITLE} backTo={REPORT_PATHS.ministries} disabled={!data || data.totalCount === 0} />}
        emptyTitle="No Ministries Found"
        emptyDescription="Try a different ministry type or search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}

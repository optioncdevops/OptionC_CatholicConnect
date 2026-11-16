import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { NativeSelect } from '@app/components/form'
import { Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, PrimaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useMinistryMembers, useMinistryOptions } from '../hooks/useReports'
import type { MinistryKind, MinistryMemberReportRow } from '../types/Report.types'
import { MINISTRY_KIND_OPTIONS, REPORT_PATHS, ministryMemberStatusText, toMinistryKind, toMinistryMemberFilter, toMinistryMemberQuery } from '../utils/reportUtils'
import { ReportActions } from './partials/ReportActions'

const PAGE_TITLE = 'Ministry Members'

/** The kind the page opens with: the councils (the first of the select). */
const DEFAULT_KIND: MinistryKind = 2

/**
 * Ministry Members (legacy `view-tags`, menu "Tags", feature 95; P77): the members of the councils, associations or communities of the parish, every ministry of
 * the kind or one, with the person type, the role, the dates of joining and exit and the status (the legacy listed every parish's association members; its
 * birthday and family tags are the Birthday Report and the directory's family drill-down). Paged, searched and sorted on the server (`ministryName`, `name`,
 * `role`, `status`, `dateFrom`), with Print and Export To Excel.
 */
export default function MinistryMembersReportPage() {
  //#region States
  const [kind, setKind] = useState<MinistryKind>(DEFAULT_KIND)
  const [ministryId, setMinistryId] = useState('')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const ministries = useMinistryOptions(kind)
  const { data, isLoading, isFetching, error } = useMinistryMembers(toMinistryMemberQuery(kind, ministryId, state))
  //#endregion

  //#region Handlers
  const changeKind = (value: string) => {
    setKind(toMinistryKind(value) ?? DEFAULT_KIND)
    setMinistryId('')
    setState(INITIAL_TABLE_STATE)
  }
  const changeMinistry = (value: string) => {
    setMinistryId(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MinistryMemberReportRow>[]>(() => [
    { id: 'ministryName', header: 'Ministry Name', accessorKey: 'ministryName' },
    { id: 'name', header: 'Name', accessorKey: 'personName' },
    { id: 'personType', header: 'Person Type', accessorKey: 'personTypeName', enableSorting: false },
    { id: 'role', header: 'Role', accessorKey: 'managementRoleName' },
    { id: 'dateFrom', header: 'Date Of Joining', accessorFn: (row) => formatDate(row.dateFrom) },
    { id: 'dateTo', header: 'Date Of Exit', accessorFn: (row) => (row.dateTo ? formatDate(row.dateTo) : ''), enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => ministryMemberStatusText(row.status), cell: ({ row }) => <Badge tone={row.original.status === 1 ? 'success' : 'neutral'}>{ministryMemberStatusText(row.original.status)}</Badge> },
  ], [])
  //#endregion

  //#region Render
  const ministryOptions = (ministries.data ?? []).map((ministry) => ({ value: intToText(ministry.id), label: ministry.name }))
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PrimaryCard>
        <Grid cols={2}>
          <NativeSelect id="ddlMinistryType" label="Ministry Type" value={intToText(kind)} options={[...MINISTRY_KIND_OPTIONS]} onChange={(e) => { changeKind(e.target.value) }} />
          <NativeSelect id="ddlMinistry" label="Ministry" value={ministryId} placeholder="All" options={ministryOptions} disabled={ministries.isLoading} onChange={(e) => { changeMinistry(e.target.value) }} />
        </Grid>
      </PrimaryCard>
      <Show when={error ?? ministries.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error ?? ministries.error)}</Alert>
      </Show>
      <DataTable
        id="tblMinistryMembers"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => intToText(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name or ministry"
        toolbarActions={<ReportActions request={{ kind: 'ministryMembers', filter: toMinistryMemberFilter(kind, ministryId, state) }} pageTitle={PAGE_TITLE} backTo={REPORT_PATHS.ministryMembers} disabled={!data || data.totalCount === 0} />}
        emptyTitle="No Ministry Members Found"
        emptyDescription="Try a different ministry type, ministry or search."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}

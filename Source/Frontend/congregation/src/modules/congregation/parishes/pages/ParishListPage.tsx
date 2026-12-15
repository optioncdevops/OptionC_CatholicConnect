import { useMemo, useState } from 'react'
import { Send } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { useParishPresences, useParishes } from '../hooks/useParishes'
import type { ParishLink } from '../types/Parish.types'
import { APPROVAL_STATUS_OPTIONS, LINK_KIND_OPTIONS, PARISH_PATHS, PARISH_STATUS_OPTIONS, approvalStatusTone, statusText, toParishQuery, toPresenceOptions } from '../utils/parishUtils'

const PAGE_TITLE = 'Parishes'

/**
 * Parishes: the parishes the congregation serves in or is entrusted with, in every diocese of the scope (`Parish/GetParishes`): Parish, Diocese, Link,
 * Started On, Agreement Valid To, Ended On and the approval chip of a portal proposal, paged, sorted and searched on the server, with the Diocese, Link, Status
 * and Approval filters. The diocese owns the links (RC14); the portal only proposes one (Propose Parish, Pending until the diocese approves, RC19).
 */
export default function ParishListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PORTAL_PATHS.parishes)
  const presences = useParishPresences()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [presenceId, setPresenceId] = useState<string | null>(null)
  const [linkKind, setLinkKind] = useState<string | null>(null)
  const [status, setStatus] = useState<string | null>(null)
  const [approval, setApproval] = useState<string | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useParishes(toParishQuery(state, presenceId, linkKind, status, approval))
  //#endregion

  //#region Handlers
  const resetPage = () => { setState({ ...state, pageIndex: 0 }) }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ParishLink>[]>(() => [
    { id: 'parish', header: 'Parish', accessorFn: (row) => joinFilled([row.parishName, row.parishCity]) },
    { id: 'diocese', header: 'Diocese', accessorKey: 'dioceseName' },
    { id: 'linkKind', header: 'Link', accessorFn: (row) => statusText(LINK_KIND_OPTIONS, row.linkKind) },
    { id: 'startedOn', header: 'Started On', accessorFn: (row) => formatDate(row.startedOn) },
    { id: 'agreementValidTo', header: 'Agreement Valid To', accessorFn: (row) => formatDate(row.agreementValidTo) },
    { id: 'endedOn', header: 'Ended On', accessorFn: (row) => formatDate(row.endedOn) },
    {
      id: 'approval',
      header: 'Approval',
      accessorFn: (row) => statusText(APPROVAL_STATUS_OPTIONS, row.approvalStatus) || '-',
      enableSorting: false,
      cell: ({ row }) => (row.original.approvalStatus === null ? '-' : <Badge tone={approvalStatusTone(row.original.approvalStatus)}>{statusText(APPROVAL_STATUS_OPTIONS, row.original.approvalStatus)}</Badge>),
    },
    { id: 'approvalNote', header: 'Diocese Note', accessorFn: (row) => row.approvalNote ?? '-', enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? <Button id="btnProposeParish" startIcon={<Icon as={Send} />} onClick={() => { void navigate(PARISH_PATHS.propose) }}>Propose Parish</Button> : undefined}
      />
      <FilterBar fourAcross>
        <Select id="filterParishDiocese" label="Diocese" placeholder="All" clearable options={toPresenceOptions(presences.data ?? [])} value={presenceId} onChange={(value) => { setPresenceId(value); resetPage() }} loading={presences.isFetching} />
        <Select id="filterParishLink" label="Link" placeholder="All" clearable searchable={false} options={[...LINK_KIND_OPTIONS]} value={linkKind} onChange={(value) => { setLinkKind(value); resetPage() }} />
        <Select id="filterParishStatus" label="Status" placeholder="All" clearable searchable={false} options={[...PARISH_STATUS_OPTIONS]} value={status} onChange={(value) => { setStatus(value); resetPage() }} />
        <Select id="filterParishApproval" label="Approval" placeholder="All" clearable searchable={false} options={[...APPROVAL_STATUS_OPTIONS]} value={approval} onChange={(value) => { setApproval(value); resetPage() }} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblParishes"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by parish..."
        exportFileName="parishes"
        emptyTitle="No Parishes Found"
        emptyDescription={access.canWrite ? 'Try a different search, or propose a parish to the diocese.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
    </Stack>
  )
  //#endregion
}

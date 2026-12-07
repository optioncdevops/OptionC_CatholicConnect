import { useMemo, useState } from 'react'
import { CalendarCheck, Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterAction, FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useCongregationParishes, useDeleteCongregationParish } from '../../hooks/useCongregationDetails'
import type { CongregationDetailTabProps, CongregationParishLink } from '../../types/Congregation.types'
import { APPROVAL_STATUS_OPTIONS, LINK_KIND_OPTIONS, PARISH_STATUS_OPTIONS, approvalStatusTone, congregationRecordPath, linkKindOptions, statusText, toParishQuery, toRecordState } from '../../utils/congregationUtils'
import { EndParishLinkModal } from './EndParishLinkModal'

/**
 * The Parishes tab (decision RC13): the parishes the congregation serves in or is entrusted with (Entrusted on the Men menu only), paged on the server, with Link and Status
 * filters, Add Parish and Edit (the parish link form page), End Link (a current link, a dialog) and Delete.
 */
export function CongregationParishesTab({ kind, presence, canWrite }: CongregationDetailTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const remove = useDeleteCongregationParish(kind)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [linkKind, setLinkKind] = useState<string | null>(null)
  const [status, setStatus] = useState<string | null>(null)
  const [toEnd, setToEnd] = useState<CongregationParishLink | null>(null)
  const [toDelete, setToDelete] = useState<CongregationParishLink | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useCongregationParishes(kind, toParishQuery(presence.id, state, linkKind, status))
  //#endregion

  //#region Handlers
  const handleLinkKindChange = (value: string | null) => {
    setLinkKind(value)
    setState({ ...state, pageIndex: 0 })
  }

  const handleStatusChange = (value: string | null) => {
    setStatus(value)
    setState({ ...state, pageIndex: 0 })
  }

  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(kind.title, result); setToDelete(null) },
      onError: (e) => { notify.failure(kind.title, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CongregationParishLink>[]>(() => [
    { id: 'parish', header: 'Parish', accessorKey: 'parishName' },
    {
      id: 'linkKind',
      header: 'Link',
      accessorFn: (row) => statusText(LINK_KIND_OPTIONS, row.linkKind),
      cell: ({ row }) => <Badge tone={row.original.linkKind === 2 ? 'warning' : 'neutral'}>{statusText(LINK_KIND_OPTIONS, row.original.linkKind)}</Badge>,
    },
    { id: 'startedOn', header: 'Started On', accessorFn: (row) => formatDate(row.startedOn) },
    { id: 'agreementValidTo', header: 'Agreement Valid To', accessorFn: (row) => formatDate(row.agreementValidTo) },
    { id: 'endedOn', header: 'Ended On', accessorFn: (row) => formatDate(row.endedOn) },
    {
      id: 'approval',
      header: 'Approval',
      enableSorting: false,
      accessorFn: (row) => (row.approvalStatus === null ? '-' : statusText(APPROVAL_STATUS_OPTIONS, row.approvalStatus)),
      cell: ({ row }) => (row.original.approvalStatus === null ? '-' : <Badge tone={approvalStatusTone(row.original.approvalStatus)}>{statusText(APPROVAL_STATUS_OPTIONS, row.original.approvalStatus)}</Badge>),
    },    actionsColumn<CongregationParishLink>((row) => (canWrite
      ? [
          { key: 'edit', id: `menuItemEdit${kind.label}Parish`, label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(congregationRecordPath(kind, 'parish', 'edit'), { state: toRecordState(presence.id, undefined, row) }) } },
          ...(row.endedOn === null
            ? [{ key: 'end', id: `menuItemEnd${kind.label}Parish`, label: 'End Link', icon: <Icon as={CalendarCheck} />, onSelect: () => { setToEnd(row) } }]
            : []),
          { key: 'delete', id: `menuItemDelete${kind.label}Parish`, label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
      : [{ key: 'view', id: `menuItemView${kind.label}Parish`, label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(congregationRecordPath(kind, 'parish', 'edit'), { state: toRecordState(presence.id, undefined, row) }) } }])),
  ], [canWrite, kind, navigate, presence.id])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <FilterBar>
        <Select id={`filter${kind.label}ParishLink`} label="Link" placeholder="All" clearable searchable={false} options={linkKindOptions(kind)} value={linkKind} onChange={handleLinkKindChange} />
        <Select id={`filter${kind.label}ParishStatus`} label="Status" placeholder="All" clearable searchable={false} options={[...PARISH_STATUS_OPTIONS]} value={status} onChange={handleStatusChange} />
        <Show when={canWrite}>
          <FilterAction>
            <Button id={`btnAdd${kind.label}Parish`} startIcon={<Icon as={Plus} />} onClick={() => { void navigate(congregationRecordPath(kind, 'parish', 'add'), { state: toRecordState(presence.id) }) }}>Add Parish</Button>
          </FilterAction>
        </Show>
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={kind.title}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={`tbl${kind.label}Parishes`}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName={`${kind.exportFileName}-parishes`}
        emptyTitle="No Parishes Found"
        emptyDescription={canWrite ? 'Try a different search, or add the first parish.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      {toEnd ? <EndParishLinkModal kind={kind} link={toEnd} onClose={() => { setToEnd(null) }} /> : null}
      <ConfirmDialog
        id={`dlgDelete${kind.label}Parish`}
        open={toDelete !== null}
        title="Delete Parish Link"
        message="Are you sure to delete this Parish Link? This cannot be undone."
        recordName={toDelete?.parishName}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={handleConfirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}

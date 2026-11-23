import { useMemo, useState } from 'react'
import { CalendarCheck, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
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
import { APPROVAL_STATUS_OPTIONS, LINK_KIND_OPTIONS, PARISH_STATUS_OPTIONS, approvalStatusTone, linkKindOptions, statusText, toParishQuery } from '../../utils/congregationUtils'
import { EndParishLinkModal } from './EndParishLinkModal'
import { ParishLinkModal } from './ParishLinkModal'

/** The dialog state of the tab: closed, adding, editing or ending one link. */
type ParishDialog = { mode: 'closed' } | { mode: 'add' } | { mode: 'edit'; link: CongregationParishLink } | { mode: 'end'; link: CongregationParishLink }

/**
 * The Parishes tab (decision RC13): the parishes the congregation serves in or is entrusted with (Entrusted on the Men menu only), paged on the server, with Link and Status
 * filters, Add Parish, Edit, End Link (a current link) and Delete.
 */
export function CongregationParishesTab({ kind, presence, canWrite }: CongregationDetailTabProps) {
  //#region Hooks
  const remove = useDeleteCongregationParish(kind)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [linkKind, setLinkKind] = useState<string | null>(null)
  const [status, setStatus] = useState<string | null>(null)
  const [dialog, setDialog] = useState<ParishDialog>({ mode: 'closed' })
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
    },    ...(canWrite
      ? [actionsColumn<CongregationParishLink>((row) => [
          { key: 'edit', id: `menuItemEdit${kind.label}Parish`, label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setDialog({ mode: 'edit', link: row }) } },
          ...(row.endedOn === null
            ? [{ key: 'end', id: `menuItemEnd${kind.label}Parish`, label: 'End Link', icon: <Icon as={CalendarCheck} />, onSelect: () => { setDialog({ mode: 'end', link: row }) } }]
            : []),
          { key: 'delete', id: `menuItemDelete${kind.label}Parish`, label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ])]
      : []),
  ], [canWrite, kind])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <FilterBar>
        <Select id={`filter${kind.label}ParishLink`} label="Link" placeholder="All" clearable searchable={false} options={linkKindOptions(kind)} value={linkKind} onChange={handleLinkKindChange} />
        <Select id={`filter${kind.label}ParishStatus`} label="Status" placeholder="All" clearable searchable={false} options={[...PARISH_STATUS_OPTIONS]} value={status} onChange={handleStatusChange} />
        <Show when={canWrite}>
          <FilterAction>
            <Button id={`btnAdd${kind.label}Parish`} startIcon={<Icon as={Plus} />} onClick={() => { setDialog({ mode: 'add' }) }}>Add Parish</Button>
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
        searchPlaceholder="Search by parish name..."
        exportFileName={`${kind.exportFileName}-parishes`}
        emptyTitle="No Parishes Found"
        emptyDescription={canWrite ? 'Try a different search, or add the first parish.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <Show when={dialog.mode === 'add' || dialog.mode === 'edit'}>
        <ParishLinkModal kind={kind} presenceId={presence.id} link={dialog.mode === 'edit' ? dialog.link : undefined} onClose={() => { setDialog({ mode: 'closed' }) }} />
      </Show>
      {dialog.mode === 'end' ? <EndParishLinkModal kind={kind} link={dialog.link} onClose={() => { setDialog({ mode: 'closed' }) }} /> : null}
      <ConfirmDialog
        id={`dlgDelete${kind.label}Parish`}
        open={toDelete !== null}
        title="Delete Parish Link"
        message={`Delete The Link To ${toDelete?.parishName ?? 'This Parish'}? This Cannot Be Undone.`}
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

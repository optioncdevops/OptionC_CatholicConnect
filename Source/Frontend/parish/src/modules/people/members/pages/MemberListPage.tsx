import { useMemo, useState } from 'react'
import { Archive, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useArchiveMember, useDeleteMember, useMemberList } from '../hooks/useMembers'
import type { MemberRow } from '../types/Member.types'
import { memberStatusTone, toMemberQuery } from '../utils/memberUtils'

const PAGE_TITLE = 'Members'

/**
 * Members (legacy `members`): the live, not archived members of the signed-in user's parish, paged, searched (prefix of the name, id or family)
 * and sorted on the server (the column ids are the sort keys the API whitelists: `code`, `name`, `familyName`, `familyCode`, `registeredOn`,
 * `status`). The head of a family cannot be archived or deleted (the API refuses it with its message); an archived member moves to the Archived
 * Users screen.
 */
export default function MemberListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/members')
  const archive = useArchiveMember()
  const remove = useDeleteMember()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toArchive, setToArchive] = useState<MemberRow | null>(null)
  const [toDelete, setToDelete] = useState<MemberRow | null>(null)
  const { data, isLoading, isFetching, error } = useMemberList(toMemberQuery(state))
  //#endregion

  //#region Handlers
  const backAPage = (removed: boolean) => {
    if (removed && data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
  }

  const confirmArchive = () => {
    if (!toArchive) return
    archive.mutate(toArchive.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToArchive(null); backAPage(true) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToArchive(null) },
    })
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToDelete(null); backAPage(true) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MemberRow>[]>(() => [
    { id: 'code', header: 'Id', accessorKey: 'code' },
    { id: 'name', header: 'Name', accessorKey: 'fullName' },
    { id: 'familyCode', header: 'Family Id', accessorKey: 'familyCode' },
    { id: 'familyName', header: 'Family Name', accessorKey: 'familyName' },
    { id: 'mobile', header: 'Mobile Number', accessorKey: 'mobile', enableSorting: false },
    { id: 'registeredOn', header: 'Registered On', accessorFn: (row) => formatDate(row.registeredOn) },
    { id: 'status', header: 'Status', accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'), cell: ({ row }) => (
      <Stack gap={1}>
        <Badge tone={memberStatusTone(row.original.isActive)} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>
        <Show when={row.original.isHead}><Badge tone="gold">Head</Badge></Show>
      </Stack>
    ) },
    actionsColumn<MemberRow>((row) => [
      { key: 'edit', id: access.canWrite ? 'menuItemEditMember' : 'menuItemViewMember', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-member', { state: { id: row.id } }) } },
      ...(access.canWrite
        ? [
            { key: 'archive', id: 'menuItemArchiveMember', label: 'Archive', icon: <Icon as={Archive} />, onSelect: () => { setToArchive(row) } },
            { key: 'delete', id: 'menuItemDeleteMember', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : []),
    ]),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddMember" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-member') }}>Add Member</Button>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblMembers"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/edit-member', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="members"
        emptyTitle="No Members Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first member.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgArchiveMember"
        open={toArchive !== null}
        title="Archive Member"
        message={toArchive ? `${toArchive.fullName} Will Be Archived And Lose Sign-In Access.` : ''}
        confirmLabel="Archive"
        loading={archive.isPending}
        onConfirm={confirmArchive}
        onCancel={() => { setToArchive(null) }}
      />
      <ConfirmDialog
        id="dlgDeleteMember"
        open={toDelete !== null}
        title="Delete Member"
        message={toDelete ? `${toDelete.fullName} Will Be Deleted. This Cannot Be Undone.` : ''}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}

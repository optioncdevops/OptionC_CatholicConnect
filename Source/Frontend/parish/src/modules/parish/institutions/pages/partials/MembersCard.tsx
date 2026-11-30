import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteInstitutionMember, useInstitutionMembers } from '../../hooks/useInstitutionMembers'
import type { InstitutionMember, InstitutionOptions } from '../../types/Institution.types'
import { MemberDialog } from './MemberDialog'

export interface MembersCardProps {
  institutionId: number
  /** The establishment date of the institution (`yyyy-MM-dd`): Date From cannot be earlier. */
  establishedOn: string
  options: InstitutionOptions
  canWrite: boolean
  pageTitle: string
}

/** The Members card of the institution form (edit only, legacy "Institution Members"): the office bearers, the active first, with the add and edit dialog and the removal. */
export function MembersCard({ institutionId, establishedOn, options, canWrite, pageTitle }: MembersCardProps) {
  //#region Hooks
  const members = useInstitutionMembers(institutionId)
  const remove = useDeleteInstitutionMember()
  //#endregion

  //#region States
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editId, setEditId] = useState<number>()
  const [toDelete, setToDelete] = useState<InstitutionMember | null>(null)
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<InstitutionMember>[]>(() => [
    { id: 'member', header: 'Member', accessorKey: 'personName', enableSorting: false },
    { id: 'memberType', header: 'Member Type', accessorKey: 'personTypeName', enableSorting: false },
    { id: 'role', header: 'Role', accessorKey: 'managementRoleName', enableSorting: false },
    { id: 'dateFrom', header: 'Date From', accessorFn: (row) => formatDate(row.dateFrom), enableSorting: false },
    { id: 'dateTo', header: 'Date To', accessorFn: (row) => (row.dateTo ? formatDate(row.dateTo) : '-'), enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'), enableSorting: false, cell: ({ row }) => (
      <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>
    ) },
    actionsColumn<InstitutionMember>((row) => (canWrite
      ? [
          { key: 'edit', id: 'menuItemEditMember', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditId(row.id); setDialogOpen(true) } },
          { key: 'delete', id: 'menuItemDeleteMember', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
      : [])),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={members.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(members.error)}</Alert>
      </Show>
      <SecondaryCard
        title="Members"
        actions={canWrite ? <Button size="sm" id="btnAddMember" startIcon={<Icon as={Plus} />} onClick={() => { setEditId(undefined); setDialogOpen(true) }}>Add Member</Button> : undefined}
      >
        <DataTable level="tertiary"
          id="tblInstitutionMembers"
          columns={columns}
          data={members.data ?? []}
          getRowId={(row) => String(row.id)}
          loading={members.isLoading || members.isFetching}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Members Found"
          emptyDescription={canWrite ? 'Add the office bearers of the institution.' : 'The institution has no office bearers.'}
        />
      </SecondaryCard>
      <Show when={dialogOpen}>
        <MemberDialog institutionId={institutionId} establishedOn={establishedOn} options={options} open={dialogOpen} editId={editId} pageTitle={pageTitle} onClose={() => { setDialogOpen(false); setEditId(undefined) }} />
      </Show>
      <ConfirmDialog
        id="dlgDeleteMember"
        open={toDelete !== null}
        title="Delete Member"
        message={toDelete ? `${toDelete.personName} Will Be Removed From ${toDelete.managementRoleName}.` : ''}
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

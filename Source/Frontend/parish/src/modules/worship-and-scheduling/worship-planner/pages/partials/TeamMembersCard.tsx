import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useFieldArray, type Control } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Show, Stack } from '@app/components/layout'
import { Button, Icon, SecondaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import type { WorshipMemberFormRow, WorshipTeamFormValues, WorshipTeamOptions } from '../../types/WorshipPlanner.types'
import { WORSHIP_FIELD_LIMITS } from '../../validators/WorshipPlanner.validator'
import { TeamMemberDialog } from './TeamMemberDialog'

/** A grid row: the form row and the stable key react-hook-form gives it. */
type MemberGridRow = WorshipMemberFormRow & { key: string; index: number }

export interface TeamMembersCardProps {
  control: Control<WorshipTeamFormValues>
  serviceId?: number
  options: WorshipTeamOptions
  canWrite: boolean
  pageTitle: string
}

/** The members grid of the team form (legacy member grid): added, edited and removed here and saved with the team (at most 100). */
export function TeamMembersCard({ control, serviceId, options, canWrite, pageTitle }: TeamMembersCardProps) {
  //#region Hooks
  const { fields, append, update, remove } = useFieldArray({ control, name: 'members', keyName: 'key' })
  /** Adding a role from Add Member needs the Teams And Roles write right (the role API's feature). */
  const canWriteRoles = useFeatureAccess('/teams-roles').canWrite
  //#endregion

  //#region States
  const [dialogOpen, setDialogOpen] = useState(false)
  const [editIndex, setEditIndex] = useState<number>()
  //#endregion

  //#region Handlers
  const close = () => { setDialogOpen(false); setEditIndex(undefined) }
  const save = (row: WorshipMemberFormRow) => {
    if (editIndex === undefined) append(row)
    else update(editIndex, row)
    close()
  }
  //#endregion

  //#region Columns
  const rows = useMemo<MemberGridRow[]>(() => fields.map((field, index) => ({ ...field, index })), [fields])
  const columns = useMemo<ColumnDef<MemberGridRow>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'userName', enableSorting: false },
    { id: 'role', header: 'Role', accessorKey: 'roleName', enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => (row.status === 'active' ? 'Active' : 'Inactive'), enableSorting: false },
    actionsColumn<MemberGridRow>((row) => (canWrite
      ? [
          { key: 'edit', id: 'menuItemEditTeamMember', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditIndex(row.index); setDialogOpen(true) } },
          { key: 'delete', id: 'menuItemDeleteTeamMember', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { remove(row.index) } },
        ]
      : [])),
  ], [canWrite, remove])
  //#endregion

  //#region Render
  const editing = editIndex === undefined ? undefined : fields[editIndex]
  const takenUserIds = fields.filter((_, index) => index !== editIndex).map((field) => field.userId)
  return (
    <Stack gap={4}>
      <SecondaryCard
        title="Team Members"
        actions={canWrite && options.roles.length > 0 && fields.length < WORSHIP_FIELD_LIMITS.membersMax
          ? <Button size="sm" id="btnAddTeamMember" startIcon={<Icon as={Plus} />} onClick={() => { setEditIndex(undefined); setDialogOpen(true) }}>Add Member</Button>
          : undefined}
      >
        <DataTable
          level="tertiary"
          id="tblTeamMembers"
          columns={columns}
          data={rows}
          getRowId={(row) => row.key}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Members Added"
          emptyDescription={canWrite ? 'Add the members of the team.' : 'No members are recorded.'}
        />
      </SecondaryCard>
      <Show when={dialogOpen}>
        <TeamMemberDialog serviceId={serviceId} row={editing} takenUserIds={takenUserIds} options={options} pageTitle={pageTitle} canAddRole={canWrite && canWriteRoles} onSave={save} onClose={close} />
      </Show>
    </Stack>
  )
  //#endregion
}
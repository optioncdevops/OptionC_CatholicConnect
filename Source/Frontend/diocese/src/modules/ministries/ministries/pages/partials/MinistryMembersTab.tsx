import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import type { MinistryMemberDialogValues, MinistryMemberRow, MinistryRoleOption } from '../../types/Ministry.types'
import { memberStatusLabel, nextMemberKey, type MinistryKindConfig } from '../../utils/ministryUtils'
import { MINISTRY_MEMBER_STATUS } from '../../validators/Ministry.validator'
import { MinistryMemberDialog } from './MinistryMemberDialog'

export interface MinistryMembersTabProps {
  kind: MinistryKindConfig
  rows: readonly MinistryMemberRow[]
  onChange: (rows: MinistryMemberRow[]) => void
  roles: readonly MinistryRoleOption[]
  establishedOn: string
  /** A member can be added, edited or removed (the user may write). */
  canWrite: boolean
  /** The body is Active: the legacy form (and the server) refuse a new member in an inactive body. */
  bodyIsActive: boolean
}

/** The Members tab of a ministry form: the grid of members and the dialog that adds or edits one. The rows live in the form and are saved together with the body. */
export function MinistryMembersTab({ kind, rows, onChange, roles, establishedOn, canWrite, bodyIsActive }: MinistryMembersTabProps) {
  //#region States
  const [editing, setEditing] = useState<string | 'new' | null>(null)
  //#endregion

  //#region Handlers
  const handleSave = (values: MinistryMemberDialogValues, personName: string, roleName: string) => {
    const key = editing !== null && editing !== 'new' ? editing : nextMemberKey(rows)
    const stored = editing === 'new' ? undefined : rows.find((candidate) => candidate.key === key)
    const saved: MinistryMemberRow = { key, id: stored?.id ?? '', personName, managementRoleName: roleName, ...values }
    onChange(editing === 'new' ? [...rows, saved] : rows.map((candidate) => (candidate.key === key ? saved : candidate)))
    setEditing(null)
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MinistryMemberRow>[]>(() => [
    { id: 'personName', header: 'Member', accessorKey: 'personName' },
    { id: 'managementRoleName', header: 'Role', accessorKey: 'managementRoleName' },
    { id: 'dateFrom', header: 'Date Of Joining', accessorFn: (member) => formatDate(member.dateFrom) },
    { id: 'dateTo', header: 'Date Of Exit', accessorFn: (member) => (member.dateTo === '' ? '-' : formatDate(member.dateTo)) },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (member) => memberStatusLabel(member.status),
      cell: ({ row }) => (
        <Badge tone={row.original.status === MINISTRY_MEMBER_STATUS.active ? 'success' : row.original.status === MINISTRY_MEMBER_STATUS.exit ? 'danger' : 'neutral'} dot>
          {memberStatusLabel(row.original.status)}
        </Badge>
      ),
    },
    ...(canWrite
      ? [actionsColumn<MinistryMemberRow>((member) => [
          { key: 'edit', id: `menuItemEdit${kind.label}Member`, label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(member.key) } },
          { key: 'delete', id: `menuItemDelete${kind.label}Member`, label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { onChange(rows.filter((candidate) => candidate.key !== member.key)) } },
        ])]
      : []),
  ], [canWrite, kind, onChange, rows])
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <SecondaryCard title="Members" actions={canWrite ? <Button size="sm" id={`btnAdd${kind.label}Member`} startIcon={<Icon as={Plus} />} disabled={!bodyIsActive} onClick={() => { setEditing('new') }}>Add Member</Button> : undefined}>
        <DataTable level="tertiary" id={`tbl${kind.label}Members`} columns={columns} data={[...rows]} getRowId={(member) => member.key} searchable={false} columnMenu={false} emptyTitle="No Members Added" />
      </SecondaryCard>
      <Show when={canWrite}>
        <Show when={!bodyIsActive}>
          <Text id={`txt${kind.label}MemberInactiveHint`} tone="muted">An inactive {kind.noun} cannot get new members. Set the status to Active first.</Text>
        </Show>
      </Show>
      <Show when={editing !== null}>
        <MinistryMemberDialog
          kind={kind}
          row={editing === 'new' ? undefined : rows.find((candidate) => candidate.key === editing)}
          roles={roles}
          establishedOn={establishedOn}
          onSave={handleSave}
          onClose={() => { setEditing(null) }}
        />
      </Show>
    </Stack>
  )
  //#endregion
}

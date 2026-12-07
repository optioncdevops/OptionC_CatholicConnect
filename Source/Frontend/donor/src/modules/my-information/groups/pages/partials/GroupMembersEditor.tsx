import { useMemo, useState } from 'react'
import { Save, Trash2, Undo2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { CommonCheckbox, Select } from '@app/components/formControls'
import { Row, Show, Stack } from '@app/components/layout'
import { Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatPhoneMask } from '@app/utilities/phoneFormat'
import { idToText } from '@app/utilities/valueConvert'
import { useRemoveGroupMember, useUpdateGroupMembers } from '../../hooks/useGroups'
import type { GroupDetail, GroupMember, GroupMemberUpdate, RelationType } from '../../types/Group.types'
import { canRemoveMember, isActiveMember, relationFromText, relationOptions, toMemberUpdates } from '../../utils/groupUtils'
import { GROUP_MESSAGES, isGroupRelationType } from '../../validators/Group.validator'

interface GroupMembersEditorProps {
  group: GroupDetail
  relationTypes: readonly RelationType[]
  /** True when the signed-in donor administers the group; otherwise the table is read-only. */
  canManage: boolean
  pageTitle: string
}

/**
 * The members table of the edit form (legacy group-add members table): the invited and joined members with Is Admin (the creator always,
 * disabled) and, for a family group, the Relation Type (Mother, Father). Changed rows are sent together with Save; a member other than the
 * creator and oneself can be removed (confirmed first).
 */
export function GroupMembersEditor({ group, relationTypes, canManage, pageTitle }: GroupMembersEditorProps) {
  //#region Hooks
  const save = useUpdateGroupMembers()
  const remove = useRemoveGroupMember()
  //#endregion

  //#region States
  const [changes, setChanges] = useState<Record<number, GroupMemberUpdate>>({})
  const [toRemove, setToRemove] = useState<GroupMember | null>(null)
  const members = useMemo(() => group.members.filter(isActiveMember), [group.members])
  const options = useMemo(() => relationOptions(relationTypes), [relationTypes])
  const changedCount = Object.keys(changes).length
  //#endregion

  //#region Handlers
  const handleChange = (member: GroupMember, next: Partial<GroupMemberUpdate>) => {
    setChanges((current) => {
      const merged: GroupMemberUpdate = {
        memberId: member.memberId,
        isGroupAdmin: current[member.memberId]?.isGroupAdmin ?? member.isGroupAdmin,
        relationType: current[member.memberId]?.relationType ?? member.relationType,
        ...next,
      }
      const copy = { ...current }
      if (merged.isGroupAdmin === member.isGroupAdmin && merged.relationType === member.relationType) delete copy[member.memberId]
      else copy[member.memberId] = merged
      return copy
    })
  }

  const handleSave = () => {
    const rows = toMemberUpdates(changes)
    if (rows.some((row) => !isGroupRelationType(row.relationType))) {
      notify.error(pageTitle, GROUP_MESSAGES.relationTypeInvalid)
      return
    }
    save.mutate({ groupId: group.groupId, members: rows }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setChanges({}) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const confirmRemove = () => {
    if (!toRemove) return
    remove.mutate({ groupId: group.groupId, memberId: toRemove.memberId }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToRemove(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToRemove(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<GroupMember>[]>(() => {
    const relationColumn: ColumnDef<GroupMember> = {
      id: 'relation',
      header: 'Relation Type',
      enableSorting: false,
      accessorFn: (row) => row.relationTypeName || '-',
      cell: ({ row }) => (
        <Select
          id={`ddlRelationType${idToText(row.original.memberId)}`}
          label="Relation Type"
          hideLabel
          compact
          searchable={false}
          placeholder="Select relation type"
          options={options}
          value={idToText(changes[row.original.memberId]?.relationType ?? row.original.relationType)}
          disabled={!canManage}
          onChange={(value) => { handleChange(row.original, { relationType: relationFromText(value ?? '') }) }}
        />
      ),
    }
    return [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'phone', header: 'Phone Number', accessorFn: (row) => formatPhoneMask(row.phoneNumber) || '-', meta: { nowrap: true } },
    {
      id: 'groupAdmin',
      header: 'Is Admin',
      enableSorting: false,
      accessorFn: (row) => ((changes[row.memberId]?.isGroupAdmin ?? row.isGroupAdmin) ? 'Yes' : 'No'),
      cell: ({ row }) => (
        <CommonCheckbox
          name={`chkGroupAdmin${idToText(row.original.memberId)}`}
          label="Is Admin"
          checked={row.original.isCreator || (changes[row.original.memberId]?.isGroupAdmin ?? row.original.isGroupAdmin)}
          disabled={!canManage || row.original.isCreator}
          onCheckedChange={(checked) => { handleChange(row.original, { isGroupAdmin: checked }) }}
        />
      ),
    },
    ...(group.isFamilyGroup ? [relationColumn] : []),
    { id: 'status', header: 'Invited Status', accessorKey: 'statusName' },
    actionsColumn<GroupMember>((row) => (canManage && canRemoveMember(row, group.myMemberId)
      ? [{ key: 'remove', id: 'menuItemRemoveGroupMember', label: 'Remove', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToRemove(row) } }]
      : [])),
    ]
  }, [changes, canManage, group.isFamilyGroup, group.myMemberId, options])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <DataTable
        level="secondary"
        id="tblGroupMembersEdit"
        columns={columns}
        data={members}
        getRowId={(row) => idToText(row.memberId)}
        emptyTitle="No Members Found"
        emptyDescription="Invite members by their email address."
      />
      <Show when={canManage}>
        <Row gap={2} justify="center" wrap>
          <Button id="btnSaveGroupMembers" startIcon={<Icon as={Save} />} disabled={changedCount === 0} loading={save.isPending} onClick={handleSave}>Save</Button>
          <Button id="btnResetGroupMembers" variant="outline" startIcon={<Icon as={Undo2} />} disabled={changedCount === 0 || save.isPending} onClick={() => { setChanges({}) }}>Reset</Button>
        </Row>
      </Show>
      <ConfirmDialog
        id="dlgRemoveGroupMember"
        open={toRemove !== null}
        title="Remove Member"
        message="Are you sure to remove this Member from the group?"
        confirmLabel="Remove"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmRemove}
        onCancel={() => { setToRemove(null) }}
      />
    </Stack>
  )
  //#endregion
}

import { useCallback, useMemo, useState, type ReactNode } from 'react'
import { Check, Eye, LogOut, Pencil, Plus, Share2, Trash2, UserPlus, Users, X } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack, PagePanel } from '@app/components/layout'
import { Alert, Badge, Button, ButtonNavbar, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { idToText } from '@app/utilities/valueConvert'
import { useCreatedGroups, useDeleteGroup, useExitGroup, useMarkGroupRead, useReferredGroups, useRespondToGroup } from '../hooks/useGroups'
import type { GroupSummary } from '../types/Group.types'
import { GROUP_PATHS, canDeleteGroup, canEditGroup, canExitGroup, groupTypeLabel, isInvitation, toPageQuery } from '../utils/groupUtils'
import { GroupMembersModal } from './partials/GroupMembersModal'
import { SharedEventsTable } from './partials/SharedEventsTable'

const PAGE_TITLE = 'Group Details'

type GroupTab = 'created' | 'referred' | 'shared'

const TABS: { key: GroupTab; id: string; label: string; icon: ReactNode }[] = [
  { key: 'created', id: 'tabCreatedGroups', label: 'Created Groups', icon: <Icon as={Users} /> },
  { key: 'referred', id: 'tabReferredGroups', label: 'Referred Groups', icon: <Icon as={UserPlus} /> },
  { key: 'shared', id: 'tabSharedEvents', label: 'Shared Events', icon: <Icon as={Share2} /> },
]

type GroupActionKind = 'join' | 'reject' | 'exit' | 'delete'

/** A row action waiting for its confirmation. */
interface PendingAction {
  kind: GroupActionKind
  group: GroupSummary
}

/** The columns only Referred Groups shows: who invited the donor and his status. */
const referredColumns: ColumnDef<GroupSummary>[] = [
  { id: 'invitedBy', header: 'Invited By', accessorFn: (row) => row.invitedBy || '-', enableSorting: false },
  {
    id: 'status',
    header: 'Status',
    enableSorting: false,
    accessorFn: (row) => (isInvitation(row) ? 'Invited' : 'Joined'),
    cell: ({ row }) => <Badge tone={isInvitation(row.original) ? 'warning' : 'success'}>{isInvitation(row.original) ? 'Invited' : 'Joined'}</Badge>,
  },
]

const CONFIRM: Record<GroupActionKind, { title: string; message: string; label: string; tone: 'primary' | 'warning' | 'danger' }> = {
  join: { title: 'Join Group', message: 'Are you sure to join this Group?', label: 'Join', tone: 'primary' },
  reject: { title: 'Reject Group', message: 'Are you sure to reject this Group?', label: 'Reject', tone: 'warning' },
  exit: { title: 'Exit Group', message: 'Are you sure to exit this Group?', label: 'Exit', tone: 'warning' },
  delete: { title: 'Delete Group', message: 'Are you sure to delete this Group? This cannot be undone.', label: 'Delete', tone: 'danger' },
}

/**
 * Group Details (`/groups`, Donor; legacy `group-list`): Created Groups (groups the donor created and still belongs to) and Referred Groups
 * (his open invitations and the groups he joined but did not create), each paged, sorted (`name`, `created`) and searched on the server.
 * Row actions follow the legacy rules (Join / Reject for an invitation, Edit for a group admin, Exit for a joined member, Delete for the
 * creator or a group admin); the API enforces them again. Shared Events (phase 4) lists the events shared in the groups the donor has joined.
 * Group chat and the group donations are not part of this phase.
 */
export default function GroupListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(GROUP_PATHS.list)
  const respond = useRespondToGroup()
  const exit = useExitGroup()
  const remove = useDeleteGroup()
  const { mutate: markRead } = useMarkGroupRead()
  //#endregion

  //#region States
  const [tab, setTab] = useState<GroupTab>('created')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [membersOf, setMembersOf] = useState<GroupSummary | null>(null)
  const [pending, setPending] = useState<PendingAction | null>(null)
  const query = toPageQuery(state)
  const created = useCreatedGroups(query, tab === 'created')
  const referred = useReferredGroups(query, tab === 'referred')
  const list = tab === 'created' ? created : referred
  const busy = respond.isPending || exit.isPending || remove.isPending
  //#endregion

  //#region Handlers
  const handleAdd = () => { void navigate(GROUP_PATHS.add) }

  const handleTab = (next: GroupTab) => {
    setTab(next)
    setState(INITIAL_TABLE_STATE)
  }

  const handleView = useCallback((row: GroupSummary) => {
    setMembersOf(row)
    if (isInvitation(row) && !row.isRead) markRead(row.groupId, { onError: (e) => { notify.failure(PAGE_TITLE, e) } })
  }, [markRead])

  const handleConfirm = () => {
    if (!pending) return
    const { kind, group } = pending
    const done = {
      onSuccess: (result: { statusCode: number; statusMessage: string }) => { notify.result(PAGE_TITLE, result); setPending(null) },
      onError: (e: unknown) => { notify.failure(PAGE_TITLE, e); setPending(null) },
    }
    if (kind === 'join' || kind === 'reject') respond.mutate({ groupId: group.groupId, accept: kind === 'join' }, done)
    else if (kind === 'exit') exit.mutate(group.groupId, done)
    else remove.mutate(group.groupId, done)
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<GroupSummary>[]>(() => [
    { id: 'name', header: 'Group Name', accessorKey: 'groupName' },
    {
      id: 'type',
      header: 'Group Type',
      enableSorting: false,
      accessorFn: (row) => groupTypeLabel(row.isFamilyGroup),
      cell: ({ row }) => <Badge tone={row.original.isFamilyGroup ? 'info' : 'neutral'}>{groupTypeLabel(row.original.isFamilyGroup)}</Badge>,
    },
    { id: 'purpose', header: 'Purpose', accessorFn: (row) => row.purpose || '-', enableSorting: false },
    { id: 'members', header: 'Active Members', accessorKey: 'activeMemberCount', enableSorting: false, meta: { align: 'right' } },
    ...(tab === 'referred' ? referredColumns : []),
    { id: 'created', header: 'Created Date', accessorFn: (row) => formatDate(row.createdDate) },
    actionsColumn<GroupSummary>((row) => [
      { key: 'view', id: 'menuItemViewGroupMembers', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { handleView(row) } },
      ...(access.canWrite && isInvitation(row)
        ? [
            { key: 'join', id: 'menuItemJoinGroup', label: 'Join', icon: <Icon as={Check} />, onSelect: () => { setPending({ kind: 'join', group: row }) } },
            { key: 'reject', id: 'menuItemRejectGroup', label: 'Reject', icon: <Icon as={X} />, tone: 'danger' as const, onSelect: () => { setPending({ kind: 'reject', group: row }) } },
          ]
        : []),
      ...(access.canWrite && canEditGroup(row)
        ? [{ key: 'edit', id: 'menuItemEditGroup', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(GROUP_PATHS.edit, { state: { id: row.groupId } }) } }]
        : []),
      ...(access.canWrite && canExitGroup(row)
        ? [{ key: 'exit', id: 'menuItemExitGroup', label: 'Exit', icon: <Icon as={LogOut} />, onSelect: () => { setPending({ kind: 'exit', group: row }) } }]
        : []),
      ...(access.canWrite && canDeleteGroup(row)
        ? [{ key: 'delete', id: 'menuItemDeleteGroup', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setPending({ kind: 'delete', group: row }) } }]
        : []),
    ]),
  ], [tab, navigate, access.canWrite, handleView])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? <Button id="btnAddGroup" startIcon={<Icon as={Plus} />} onClick={handleAdd}>Add Group</Button> : undefined}
      />
      <PagePanel>
      <ButtonNavbar id="navGroups" ariaLabel="Choose List" items={TABS} value={tab} onChange={handleTab} />
      <Show when={tab === 'shared'}>
        <SharedEventsTable pageTitle={PAGE_TITLE} />
      </Show>
      <Show when={tab !== 'shared' && list.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(list.error)}</Alert>
      </Show>
      <Show when={tab !== 'shared'}>
        <DataTable
          id={tab === 'created' ? 'tblCreatedGroups' : 'tblReferredGroups'}
          columns={columns}
          data={list.data?.items ?? []}
          getRowId={(row) => idToText(row.groupId)}
          loading={list.isLoading || list.isFetching}
          onRowClick={handleView}
          emptyTitle="No Groups Found"
          emptyDescription={tab === 'created' ? 'Try a different search, or add the first group.' : 'Groups you are invited to or have joined appear here.'}
          server={{ total: list.data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </Show>
      <GroupMembersModal group={membersOf} pageTitle={PAGE_TITLE} onClose={() => { setMembersOf(null) }} />
      <ConfirmDialog
        id="dlgGroupAction"
        open={pending !== null}
        title={pending ? CONFIRM[pending.kind].title : ''}
        message={pending ? CONFIRM[pending.kind].message : ''}
        recordName={pending?.group.groupName}
        confirmLabel={pending ? CONFIRM[pending.kind].label : undefined}
        tone={pending ? CONFIRM[pending.kind].tone : undefined}
        loading={busy}
        onConfirm={handleConfirm}
        onCancel={() => { setPending(null) }}
      />
      </PagePanel>
    </Stack>
  )
  //#endregion
}

import { useMemo, useState } from 'react'
import { CalendarCheck, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterAction, FilterBar, Show, Stack } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { usePortalRole } from '@app/hooks/usePortalRole'
import { formatDate } from '@app/utilities/dateFormat'
import { useAssignments, useDeleteAssignment, useMemberPresences } from '../hooks/useMembers'
import type { Assignment, MemberRef, MemberTabProps } from '../types/Member.types'
import {
  APPROVAL_STATUS_OPTIONS,
  ASSIGNMENT_KIND_OPTIONS,
  ASSIGNMENT_STATUS_ENDED,
  ASSIGNMENT_STATUS_FILTER_OPTIONS,
  ASSIGNMENT_STATUS_OPTIONS,
  MEMBER_PATHS,
  approvalStatusTone,
  assignmentPlace,
  assignmentRole,
  assignmentStatusTone,
  memberListName,
  statusText,
  toAssignmentQuery,
  toMemberRef,
  toPresenceOptions,
} from '../utils/memberUtils'
import { EndAssignmentModal } from './EndAssignmentModal'

export interface AssignmentsListProps {
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
  /** The member of the Member Details page (its timeline), or `undefined` for every member of the scope (with a Member and a Diocese column and the Diocese filter). */
  member?: MemberRef
  /** Add, edit, end and delete (Provincial only: "only the Provincial assigns", README 10.1). */
  canManage: boolean
}

/**
 * The assignments of the scope or of one member: Kind, Place, Role, Temporary, Start, Expected End, End, the status chip the API derives (Current, Ending Soon,
 * Overdue, Ended) and the approval chip of a proposal that needs the diocese (kinds 4 and 5, and kind 2 at another owner's institution: Pending, Approved, Declined, RC19), paged, sorted and searched on the server, with the Kind,
 * Status and Approval filters, Add Assignment, Edit, End Assignment (a current one) and Delete.
 */
export function AssignmentsList({ pageTitle, member, canManage }: AssignmentsListProps) {
  //#region Hooks
  const navigate = useNavigate()
  const remove = useDeleteAssignment()
  const presences = useMemberPresences()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [presenceId, setPresenceId] = useState<string | null>(null)
  const [assignmentKind, setAssignmentKind] = useState<string | null>(null)
  const [status, setStatus] = useState<string | null>(null)
  const [approval, setApproval] = useState<string | null>(null)
  const [toEnd, setToEnd] = useState<Assignment | null>(null)
  const [toDelete, setToDelete] = useState<Assignment | null>(null)
  //#endregion

  //#region Functions
  const showMember = member === undefined
  const idPart = showMember ? '' : 'Member'
  const { data, isLoading, isFetching, error } = useAssignments(toAssignmentQuery(state, member ? { memberId: member.id } : { presenceId }, assignmentKind, status, approval))
  //#endregion

  //#region Handlers
  const resetPage = () => { setState({ ...state, pageIndex: 0 }) }

  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<Assignment>[]>(() => [
    ...(showMember
      ? [
          { id: 'member', header: 'Member', accessorFn: (row: Assignment) => memberListName(row) },
          { id: 'diocese', header: 'Diocese', accessorFn: (row: Assignment) => row.dioceseName },
        ]
      : []),
    { id: 'kind', header: 'Kind', accessorFn: (row) => statusText(ASSIGNMENT_KIND_OPTIONS, row.assignmentKind) },
    { id: 'place', header: 'Place', accessorFn: (row) => assignmentPlace(row) },
    { id: 'role', header: 'Role', accessorFn: (row) => assignmentRole(row) },
    { id: 'temporary', header: 'Temporary', accessorFn: (row) => (row.isTemporary ? 'Yes' : 'No'), enableSorting: false },
    { id: 'startDate', header: 'Start Date', accessorFn: (row) => formatDate(row.startDate) },
    { id: 'expectedEndDate', header: 'Expected End Date', accessorFn: (row) => formatDate(row.expectedEndDate) },
    { id: 'endDate', header: 'End Date', accessorFn: (row) => formatDate(row.endDate) },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => statusText(ASSIGNMENT_STATUS_OPTIONS, row.assignmentStatus),
      cell: ({ row }) => <Badge tone={assignmentStatusTone(row.original.assignmentStatus)} dot>{statusText(ASSIGNMENT_STATUS_OPTIONS, row.original.assignmentStatus)}</Badge>,
    },
    {
      id: 'approval',
      header: 'Approval',
      accessorFn: (row) => statusText(APPROVAL_STATUS_OPTIONS, row.approvalStatus) || '-',
      enableSorting: false,
      cell: ({ row }) => (row.original.approvalStatus === null ? '-' : <Badge tone={approvalStatusTone(row.original.approvalStatus)}>{statusText(APPROVAL_STATUS_OPTIONS, row.original.approvalStatus)}</Badge>),
    },
    { id: 'approvalNote', header: 'Diocese Note', accessorFn: (row) => row.approvalNote ?? '-', enableSorting: false },
    ...(canManage
      ? [actionsColumn<Assignment>((row) => [
          { key: 'edit', id: 'menuItemEditAssignment', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(MEMBER_PATHS.editAssignment, { state: { memberId: row.memberId, id: row.id, ...(member ? { tab: 'assignments' } : {}) } }) } },
          ...(row.assignmentStatus !== ASSIGNMENT_STATUS_ENDED
            ? [{ key: 'end', id: 'menuItemEndAssignment', label: 'End Assignment', icon: <Icon as={CalendarCheck} />, onSelect: () => { setToEnd(row) } }]
            : []),
          { key: 'delete', id: 'menuItemDeleteAssignment', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ])]
      : []),
  ], [canManage, member, navigate, showMember])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <FilterBar fourAcross={canManage && !showMember}>
        <Show when={showMember}>
          <Select id="filterAssignmentDiocese" label="Diocese" placeholder="All" clearable options={toPresenceOptions(presences.data ?? [])} value={presenceId} onChange={(value) => { setPresenceId(value); resetPage() }} loading={presences.isFetching} />
        </Show>
        <Select id={`filter${idPart}AssignmentKind`} label="Kind" placeholder="All" clearable searchable={false} options={[...ASSIGNMENT_KIND_OPTIONS]} value={assignmentKind} onChange={(value) => { setAssignmentKind(value); resetPage() }} />
        <Select id={`filter${idPart}AssignmentStatus`} label="Status" placeholder="All" clearable searchable={false} options={[...ASSIGNMENT_STATUS_FILTER_OPTIONS]} value={status} onChange={(value) => { setStatus(value); resetPage() }} />
        <Select id={`filter${idPart}AssignmentApproval`} label="Approval" placeholder="All" clearable searchable={false} options={[...APPROVAL_STATUS_OPTIONS]} value={approval} onChange={(value) => { setApproval(value); resetPage() }} />
        {/* On Assignments, Add Assignment sits on the right of the page title (PageHeader actions); a member's tab keeps it beside its filter. */}
        <Show when={canManage && !showMember}>
          <FilterAction flush>
            <Button id={`btnAdd${idPart}Assignment`} startIcon={<Icon as={Plus} />} onClick={() => { void navigate(MEMBER_PATHS.addAssignment, { state: member ? { memberId: member.id, tab: 'assignments' } : {} }) }}>Add Assignment</Button>
          </FilterAction>
        </Show>
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        level={showMember ? 'primary' : 'secondary'}
        id={`tbl${idPart}Assignments`}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder={showMember ? 'Search by member or place...' : 'Search by place...'}
        exportFileName="assignments"
        emptyTitle="No Assignments Found"
        emptyDescription={canManage ? 'Try a different search, or add the first assignment.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      {toEnd ? <EndAssignmentModal pageTitle={pageTitle} assignment={toEnd} onClose={() => { setToEnd(null) }} /> : null}
      <ConfirmDialog
        id="dlgDeleteAssignment"
        open={toDelete !== null}
        title="Delete Assignment"
        message="Are you sure to delete this Assignment? This cannot be undone."
        recordName={toDelete ? assignmentPlace(toDelete) : undefined}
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

/** The Assignments tab of Member Details: the member's assignments (Provincial: add, edit, end, delete). */
export function MemberAssignmentsTab({ member }: MemberTabProps) {
  const access = useFeatureAccess(PORTAL_PATHS.assignments)
  const role = usePortalRole()
  return <AssignmentsList pageTitle="Member Details" member={toMemberRef(member)} canManage={access.canWrite && role.isProvincial} />
}

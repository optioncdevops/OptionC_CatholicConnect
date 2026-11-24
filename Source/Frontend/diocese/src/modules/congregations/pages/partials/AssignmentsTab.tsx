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
import { joinFilled } from '@app/utilities/valueConvert'
import { useCongregationAssignments, useDeleteCongregationAssignment } from '../../hooks/useCongregationDetails'
import type { CongregationAssignment, CongregationDetailTabProps, CongregationMemberTabProps } from '../../types/Congregation.types'
import {
  ASSIGNMENT_KIND_OPTIONS,
  ASSIGNMENT_STATUS_ENDED,
  ASSIGNMENT_STATUS_FILTER_OPTIONS,
  ASSIGNMENT_STATUS_OPTIONS,
  assignmentPlace,
  assignmentRole,
  assignmentStatusTone,
  APPROVAL_STATUS_OPTIONS,
  approvalStatusTone,
  statusText,
  toAssignmentQuery,
  type CongregationKindConfig,
} from '../../utils/congregationUtils'
import { AssignmentFormModal } from './AssignmentFormModal'
import { EndAssignmentModal } from './EndAssignmentModal'

/** The dialog state of the tab: closed, adding, editing or ending one assignment. */
type AssignmentDialog = { mode: 'closed' } | { mode: 'add' } | { mode: 'edit'; row: CongregationAssignment } | { mode: 'end'; row: CongregationAssignment }

interface AssignmentsListProps {
  kind: CongregationKindConfig
  presenceId: number
  /** The member of the Member Details page (its timeline), or `undefined` for every member of the congregation. */
  member?: { id: number; firstName: string; lastName: string }
  canWrite: boolean
}

/**
 * The assignments of a congregation (every member, with a Member column) or of one member (decision RC7): Kind, Place, Role, Temporary, Start, Expected End, End and the
 * status chip the API derives (Current, Ending Soon, Overdue, Ended), paged, sorted and searched on the server, with Kind and Status (Current, Ending In 30 Days, Overdue,
 * Ended) filters, Add Assignment, Edit, End Assignment (a current one) and Delete.
 */
function AssignmentsList({ kind, presenceId, member, canWrite }: AssignmentsListProps) {
  //#region Hooks
  const remove = useDeleteCongregationAssignment(kind)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [assignmentKind, setAssignmentKind] = useState<string | null>(null)
  const [status, setStatus] = useState<string | null>(null)
  const [dialog, setDialog] = useState<AssignmentDialog>({ mode: 'closed' })
  const [toDelete, setToDelete] = useState<CongregationAssignment | null>(null)
  //#endregion

  //#region Functions
  const scope = member === undefined ? { presenceId } : { presenceId, memberId: member.id }
  const { data, isLoading, isFetching, error } = useCongregationAssignments(kind, toAssignmentQuery(scope, state, assignmentKind, status))
  const showMember = member === undefined
  const idPart = showMember ? 'Congregation' : 'Member'
  //#endregion

  //#region Handlers
  const handleKindChange = (value: string | null) => {
    setAssignmentKind(value)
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
  const columns = useMemo<ColumnDef<CongregationAssignment>[]>(() => [
    ...(showMember ? [{ id: 'member', header: 'Member', accessorFn: (row: CongregationAssignment) => joinFilled([row.lastName, row.firstName]) }] : []),
    { id: 'kind', header: 'Kind', accessorFn: (row) => statusText(ASSIGNMENT_KIND_OPTIONS, row.assignmentKind) },
    { id: 'place', header: 'Place', accessorFn: (row) => assignmentPlace(row) },
    { id: 'role', header: 'Role', accessorFn: (row) => assignmentRole(row) },
    { id: 'temporary', header: 'Temporary', accessorFn: (row) => (row.isTemporary ? 'Yes' : 'No'), enableSorting: false },
    { id: 'startDate', header: 'Start Date', accessorFn: (row) => formatDate(row.startDate) },
    { id: 'expectedEndDate', header: 'Expected End Date', accessorFn: (row) => formatDate(row.expectedEndDate) },
    { id: 'endDate', header: 'End Date', accessorFn: (row) => formatDate(row.endDate) },
    {
      id: 'approval',
      header: 'Approval',
      enableSorting: false,
      accessorFn: (row) => (row.approvalStatus === null ? '-' : statusText(APPROVAL_STATUS_OPTIONS, row.approvalStatus)),
      cell: ({ row }) => (row.original.approvalStatus === null ? '-' : <Badge tone={approvalStatusTone(row.original.approvalStatus)}>{statusText(APPROVAL_STATUS_OPTIONS, row.original.approvalStatus)}</Badge>),
    },    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => statusText(ASSIGNMENT_STATUS_OPTIONS, row.assignmentStatus),
      cell: ({ row }) => <Badge tone={assignmentStatusTone(row.original.assignmentStatus)} dot>{statusText(ASSIGNMENT_STATUS_OPTIONS, row.original.assignmentStatus)}</Badge>,
    },
    ...(canWrite
      ? [actionsColumn<CongregationAssignment>((row) => [
          { key: 'edit', id: `menuItemEdit${kind.label}Assignment`, label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setDialog({ mode: 'edit', row }) } },
          ...(row.assignmentStatus !== ASSIGNMENT_STATUS_ENDED
            ? [{ key: 'end', id: `menuItemEnd${kind.label}Assignment`, label: 'End Assignment', icon: <Icon as={CalendarCheck} />, onSelect: () => { setDialog({ mode: 'end', row }) } }]
            : []),
          { key: 'delete', id: `menuItemDelete${kind.label}Assignment`, label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ])]
      : []),
  ], [canWrite, kind, showMember])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <FilterBar>
        <Select id={`filter${kind.label}${idPart}AssignmentKind`} label="Kind" placeholder="All" clearable searchable={false} options={[...ASSIGNMENT_KIND_OPTIONS]} value={assignmentKind} onChange={handleKindChange} />
        <Select id={`filter${kind.label}${idPart}AssignmentStatus`} label="Status" placeholder="All" clearable searchable={false} options={[...ASSIGNMENT_STATUS_FILTER_OPTIONS]} value={status} onChange={handleStatusChange} />
        <Show when={canWrite}>
          <FilterAction>
            <Button id={`btnAdd${kind.label}${idPart}Assignment`} startIcon={<Icon as={Plus} />} onClick={() => { setDialog({ mode: 'add' }) }}>Add Assignment</Button>
          </FilterAction>
        </Show>
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={kind.title}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={`tbl${kind.label}${idPart}Assignments`}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder={showMember ? 'Search by member or place...' : 'Search by place...'}
        exportFileName={`${kind.exportFileName}-assignments`}
        emptyTitle="No Assignments Found"
        emptyDescription={canWrite ? 'Try a different search, or add the first assignment.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <Show when={dialog.mode === 'add' || dialog.mode === 'edit'}>
        <AssignmentFormModal kind={kind} presenceId={presenceId} member={member} assignment={dialog.mode === 'edit' ? dialog.row : undefined} onClose={() => { setDialog({ mode: 'closed' }) }} />
      </Show>
      {dialog.mode === 'end' ? <EndAssignmentModal kind={kind} assignment={dialog.row} onClose={() => { setDialog({ mode: 'closed' }) }} /> : null}
      <ConfirmDialog
        id={`dlgDelete${kind.label}Assignment`}
        open={toDelete !== null}
        title="Delete Assignment"
        message={`Delete The Assignment To ${toDelete ? assignmentPlace(toDelete) : 'This Place'}? This Cannot Be Undone.`}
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

/** The Assignments tab of Congregation Details: every member's assignments. */
export function CongregationAssignmentsTab({ kind, presence, canWrite }: CongregationDetailTabProps) {
  return <AssignmentsList kind={kind} presenceId={presence.id} canWrite={canWrite} />
}

/** The Assignments tab of Member Details: the member's assignments (timeline, newest first by default after the name). */
export function MemberAssignmentsTab({ kind, member, canWrite }: CongregationMemberTabProps) {
  return <AssignmentsList kind={kind} presenceId={member.presenceId} member={member} canWrite={canWrite} />
}

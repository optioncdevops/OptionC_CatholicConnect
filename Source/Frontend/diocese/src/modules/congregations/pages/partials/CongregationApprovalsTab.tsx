import { useMemo, useState } from 'react'
import { Ban, Check } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { Select } from '@app/components/formControls'
import { FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { useCongregationApprovals } from '../../hooks/useCongregationApprovals'
import type { CongregationApprovalItem } from '../../types/Congregation.types'
import {
  APPROVAL_ITEM_KIND_OPTIONS,
  APPROVAL_STATUS_OPTIONS,
  APPROVAL_STATUS_PENDING_VALUE,
  approvalItemKindText,
  approvalStatusTone,
  statusText,
  toApprovalQuery,
  type CongregationKindConfig,
} from '../../utils/congregationUtils'
import { ApprovalDecisionModal } from './ApprovalDecisionModal'

export interface CongregationApprovalsTabProps {
  kind: CongregationKindConfig
  canWrite: boolean
  /** The congregation of the Approvals tab of Congregation Details; none for the Approvals tab of the list page (every congregation of the type). */
  presenceId?: number
}

/** The decision dialog state: closed, or approving / declining one item. */
type DecisionDialog = { mode: 'closed' } | { mode: 'decide'; item: CongregationApprovalItem; approve: boolean }

/**
 * The Approvals inbox (RC8, decision RC19): the assignments to diocesan posts and the parish links the congregations proposed in their portal, paged, searched and sorted on
 * the server, Pending first and filtered to Pending by default, with Kind and Status filters and Approve / Decline (with a note) on a pending item.
 */
export function CongregationApprovalsTab({ kind, canWrite, presenceId }: CongregationApprovalsTabProps) {
  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [itemKind, setItemKind] = useState<string | null>(null)
  const [status, setStatus] = useState<string | null>(APPROVAL_STATUS_PENDING_VALUE)
  const [dialog, setDialog] = useState<DecisionDialog>({ mode: 'closed' })
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useCongregationApprovals(kind, toApprovalQuery(presenceId, state, itemKind, status))
  //#endregion

  //#region Handlers
  const handleItemKindChange = (value: string | null) => {
    setItemKind(value)
    setState({ ...state, pageIndex: 0 })
  }

  const handleStatusChange = (value: string | null) => {
    setStatus(value)
    setState({ ...state, pageIndex: 0 })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CongregationApprovalItem>[]>(() => [
    { id: 'kind', header: 'Kind', accessorFn: (row) => approvalItemKindText(row) },
    ...(presenceId === undefined ? [{ id: 'congregation', header: 'Congregation', accessorFn: (row: CongregationApprovalItem) => row.congregationAbbreviation ?? row.congregationName }] : []),
    { id: 'member', header: 'Member', accessorFn: (row) => (row.itemKind === 1 ? joinFilled([row.firstName, row.lastName], ' ') : '-') },
    { id: 'place', header: 'Place', accessorFn: (row) => joinFilled([row.placeName, row.placeDetail], ', ') },
    { id: 'role', header: 'Role', accessorFn: (row) => row.roleName ?? '-', enableSorting: false },
    { id: 'startDate', header: 'Start Date', accessorFn: (row) => formatDate(row.startDate) },
    { id: 'proposedOn', header: 'Proposed On', accessorFn: (row) => formatDate(row.proposedOn) },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => statusText(APPROVAL_STATUS_OPTIONS, row.approvalStatus),
      cell: ({ row }) => <Badge tone={approvalStatusTone(row.original.approvalStatus)} dot>{statusText(APPROVAL_STATUS_OPTIONS, row.original.approvalStatus)}</Badge>,
    },
    { id: 'note', header: 'Note', accessorFn: (row) => row.approvalNote ?? '-', enableSorting: false },
    ...(canWrite
      ? [actionsColumn<CongregationApprovalItem>((row) => (row.approvalStatus === 1
          ? [
              { key: 'approve', id: `menuItemApprove${kind.label}Approval`, label: 'Approve', icon: <Icon as={Check} />, onSelect: () => { setDialog({ mode: 'decide', item: row, approve: true }) } },
              { key: 'decline', id: `menuItemDecline${kind.label}Approval`, label: 'Decline', icon: <Icon as={Ban} />, tone: 'danger' as const, onSelect: () => { setDialog({ mode: 'decide', item: row, approve: false }) } },
            ]
          : []))]
      : []),
  ], [canWrite, kind, presenceId])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <FilterBar>
        <Select id={`filter${kind.label}ApprovalKind`} label="Kind" placeholder="All" clearable searchable={false} options={[...APPROVAL_ITEM_KIND_OPTIONS]} value={itemKind} onChange={handleItemKindChange} />
        <Select id={`filter${kind.label}ApprovalStatus`} label="Status" placeholder="All" clearable searchable={false} options={[...APPROVAL_STATUS_OPTIONS]} value={status} onChange={handleStatusChange} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={kind.title}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={`tbl${kind.label}Approvals`}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => `${String(row.itemKind)}-${String(row.id)}`}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by member, congregation or place..."
        exportFileName={`${kind.exportFileName}-approvals`}
        emptyTitle="No Approvals Found"
        emptyDescription="Nothing waits for a decision with these filters."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      {dialog.mode === 'decide' ? <ApprovalDecisionModal kind={kind} item={dialog.item} approve={dialog.approve} onClose={() => { setDialog({ mode: 'closed' }) }} /> : null}
    </Stack>
  )
  //#endregion
}

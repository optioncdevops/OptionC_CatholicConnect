import { useMemo, useState } from 'react'
import { CalendarCheck, Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterAction, FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { useCongregationAbsences, useDeleteCongregationAbsence } from '../../hooks/useCongregationDetails'
import type { CongregationAbsence, CongregationDetailTabProps, CongregationMemberTabProps } from '../../types/Congregation.types'
import {
  ABSENCE_STATUS_FILTER_OPTIONS,
  ABSENCE_STATUS_OPTIONS,
  ABSENCE_STATUS_RETURNED,
  absenceStatusTone,
  congregationRecordPath,
  statusText,
  toAbsenceQuery,
  toRecordState,
  type CongregationKindConfig,
} from '../../utils/congregationUtils'
import { RecordReturnModal } from './RecordReturnModal'

interface AbsencesListProps {
  kind: CongregationKindConfig
  presenceId: number
  /** The member of the Member Details page, or `undefined` for every member of the congregation. */
  member?: { id: number; firstName: string; lastName: string }
  canWrite: boolean
}

/**
 * The absences of a congregation (every member, with a Member column) or of one member (decision RC8): Purpose, Country (with an Abroad chip when it differs from the diocese's),
 * City, Host Institution, Start, Expected Return, Return and the status chip the API derives (Planned, Away, Overdue, Returned), paged, sorted and searched on the server, with the
 * Status filter (Away Now, Overdue, Planned, Returned), Add Absence and Edit (the absence form page, which returns to this tab), Record Return (not returned, a dialog) and Delete.
 */
function AbsencesList({ kind, presenceId, member, canWrite }: AbsencesListProps) {
  //#region Hooks
  const navigate = useNavigate()
  const remove = useDeleteCongregationAbsence(kind)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [status, setStatus] = useState<string | null>(null)
  const [toReturn, setToReturn] = useState<CongregationAbsence | null>(null)
  const [toDelete, setToDelete] = useState<CongregationAbsence | null>(null)
  //#endregion

  //#region Functions
  const scope = member === undefined ? { presenceId } : { presenceId, memberId: member.id }
  const { data, isLoading, isFetching, error } = useCongregationAbsences(kind, toAbsenceQuery(scope, state, status))
  const showMember = member === undefined
  const idPart = showMember ? 'Congregation' : 'Member'
  //#endregion

  //#region Handlers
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
  const columns = useMemo<ColumnDef<CongregationAbsence>[]>(() => [
    ...(showMember ? [{ id: 'member', header: 'Member', accessorFn: (row: CongregationAbsence) => joinFilled([row.lastName, row.firstName]) }] : []),
    { id: 'purpose', header: 'Purpose', accessorKey: 'absencePurposeName' },
    {
      id: 'country',
      header: 'Country',
      accessorKey: 'countryName',
      cell: ({ row }) => (row.original.isAbroad ? <Badge tone="info">{`${row.original.countryName} (Abroad)`}</Badge> : row.original.countryName),
    },
    { id: 'city', header: 'City', accessorKey: 'city' },
    { id: 'hostInstitution', header: 'Host Institution', accessorFn: (row) => row.hostInstitution ?? '-', enableSorting: false },
    { id: 'startDate', header: 'Start Date', accessorFn: (row) => formatDate(row.startDate) },
    { id: 'expectedReturnDate', header: 'Expected Return Date', accessorFn: (row) => formatDate(row.expectedReturnDate) },
    { id: 'returnDate', header: 'Return Date', accessorFn: (row) => formatDate(row.returnDate) },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => statusText(ABSENCE_STATUS_OPTIONS, row.absenceStatus),
      cell: ({ row }) => <Badge tone={absenceStatusTone(row.original.absenceStatus)} dot>{statusText(ABSENCE_STATUS_OPTIONS, row.original.absenceStatus)}</Badge>,
    },
    actionsColumn<CongregationAbsence>((row) => (canWrite
      ? [
          { key: 'edit', id: `menuItemEdit${kind.label}Absence`, label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(congregationRecordPath(kind, 'absence', 'edit'), { state: toRecordState(presenceId, member, row) }) } },
          ...(row.absenceStatus !== ABSENCE_STATUS_RETURNED
            ? [{ key: 'return', id: `menuItemReturn${kind.label}Absence`, label: 'Record Return', icon: <Icon as={CalendarCheck} />, onSelect: () => { setToReturn(row) } }]
            : []),
          { key: 'delete', id: `menuItemDelete${kind.label}Absence`, label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
      : [{ key: 'view', id: `menuItemView${kind.label}Absence`, label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(congregationRecordPath(kind, 'absence', 'edit'), { state: toRecordState(presenceId, member, row) }) } }])),
  ], [canWrite, kind, member, navigate, presenceId, showMember])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <FilterBar>
        <Select id={`filter${kind.label}${idPart}AbsenceStatus`} label="Status" placeholder="All" clearable searchable={false} options={[...ABSENCE_STATUS_FILTER_OPTIONS]} value={status} onChange={handleStatusChange} />
        <Show when={canWrite}>
          <FilterAction>
            <Button id={`btnAdd${kind.label}${idPart}Absence`} startIcon={<Icon as={Plus} />} onClick={() => { void navigate(congregationRecordPath(kind, 'absence', 'add'), { state: toRecordState(presenceId, member) }) }}>Add Absence</Button>
          </FilterAction>
        </Show>
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={kind.title}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={`tbl${kind.label}${idPart}Absences`}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName={`${kind.exportFileName}-away-and-abroad`}
        emptyTitle="No Absences Found"
        emptyDescription={canWrite ? 'Try a different search, or add the first absence.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      {toReturn ? <RecordReturnModal kind={kind} absence={toReturn} onClose={() => { setToReturn(null) }} /> : null}
      <ConfirmDialog
        id={`dlgDelete${kind.label}Absence`}
        open={toDelete !== null}
        title="Delete Absence"
        message="Are you sure to delete this Absence? This cannot be undone."
        recordName={toDelete ? `${toDelete.absencePurposeName}, ${formatDate(toDelete.startDate)}` : undefined}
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

/** The Away & Abroad tab of Congregation Details: every member's absences. */
export function CongregationAbsencesTab({ kind, presence, canWrite }: CongregationDetailTabProps) {
  return <AbsencesList kind={kind} presenceId={presence.id} canWrite={canWrite} />
}

/** The Away & Abroad tab of Member Details: the member's absences. */
export function MemberAbsencesTab({ kind, member, canWrite }: CongregationMemberTabProps) {
  return <AbsencesList kind={kind} presenceId={member.presenceId} member={member} canWrite={canWrite} />
}

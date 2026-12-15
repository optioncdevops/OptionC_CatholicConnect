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
import { formatDate } from '@app/utilities/dateFormat'
import { useAbsences, useDeleteAbsence, useMemberPresences } from '../hooks/useMembers'
import type { Absence, MemberRef, MemberTabProps } from '../types/Member.types'
import {
  ABSENCE_STATUS_FILTER_OPTIONS,
  ABSENCE_STATUS_OPTIONS,
  ABSENCE_STATUS_RETURNED,
  MEMBER_PATHS,
  absenceStatusTone,
  memberListName,
  statusText,
  toAbsenceQuery,
  toMemberRef,
  toPresenceOptions,
} from '../utils/memberUtils'
import { RecordReturnModal } from './RecordReturnModal'

export interface AbsencesListProps {
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
  /** The member of the Member Details page, or `undefined` for every member of the scope (with a Member and a Diocese column and the Diocese filter). */
  member?: MemberRef
  /** Add, edit, record the return and delete (Provincial and Local Superior: the own house's residents). */
  canWrite: boolean
}

/**
 * The absences of the scope or of one member (record only, no approval): Purpose, Country (with an Abroad chip when it differs from the diocese's), City, Host
 * Institution, Start, Expected Return, Return and the status chip the API derives (Planned, Away, Overdue, Returned), paged, sorted and searched on the server,
 * with the Status filter (Away Now, Overdue, Planned, Returned), Add Absence, Edit, Record Return (not returned) and Delete.
 */
export function AbsencesList({ pageTitle, member, canWrite }: AbsencesListProps) {
  //#region Hooks
  const navigate = useNavigate()
  const remove = useDeleteAbsence()
  const presences = useMemberPresences()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [presenceId, setPresenceId] = useState<string | null>(null)
  const [status, setStatus] = useState<string | null>(null)
  const [toReturn, setToReturn] = useState<Absence | null>(null)
  const [toDelete, setToDelete] = useState<Absence | null>(null)
  //#endregion

  //#region Functions
  const showMember = member === undefined
  const idPart = showMember ? '' : 'Member'
  const { data, isLoading, isFetching, error } = useAbsences(toAbsenceQuery(state, member ? { memberId: member.id } : { presenceId }, status))
  //#endregion

  //#region Handlers
  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<Absence>[]>(() => [
    ...(showMember
      ? [
          { id: 'member', header: 'Member', accessorFn: (row: Absence) => memberListName(row) },
          { id: 'diocese', header: 'Diocese', accessorFn: (row: Absence) => row.dioceseName },
        ]
      : []),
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
    ...(canWrite
      ? [actionsColumn<Absence>((row) => [
          { key: 'edit', id: 'menuItemEditAbsence', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(MEMBER_PATHS.editAbsence, { state: { memberId: row.memberId, id: row.id, ...(member ? { tab: 'absences' } : {}) } }) } },
          ...(row.absenceStatus !== ABSENCE_STATUS_RETURNED
            ? [{ key: 'return', id: 'menuItemReturnAbsence', label: 'Record Return', icon: <Icon as={CalendarCheck} />, onSelect: () => { setToReturn(row) } }]
            : []),
          { key: 'delete', id: 'menuItemDeleteAbsence', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ])]
      : []),
  ], [canWrite, member, navigate, showMember])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <FilterBar>
        <Show when={showMember}>
          <Select id="filterAbsenceDiocese" label="Diocese" placeholder="All" clearable options={toPresenceOptions(presences.data ?? [])} value={presenceId} onChange={(value) => { setPresenceId(value); setState({ ...state, pageIndex: 0 }) }} loading={presences.isFetching} />
        </Show>
        <Select id={`filter${idPart}AbsenceStatus`} label="Status" placeholder="All" clearable searchable={false} options={[...ABSENCE_STATUS_FILTER_OPTIONS]} value={status} onChange={(value) => { setStatus(value); setState({ ...state, pageIndex: 0 }) }} />
        {/* On Away & Abroad, Add Absence sits on the right of the page title (PageHeader actions); a member's tab keeps it beside its filter. */}
        <Show when={canWrite && !showMember}>
          <FilterAction flush>
            <Button id={`btnAdd${idPart}Absence`} startIcon={<Icon as={Plus} />} onClick={() => { void navigate(MEMBER_PATHS.addAbsence, { state: member ? { memberId: member.id, tab: 'absences' } : {} }) }}>Add Absence</Button>
          </FilterAction>
        </Show>
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        level={showMember ? 'primary' : 'secondary'}
        id={`tbl${idPart}Absences`}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder={showMember ? 'Search by member, city or host institution...' : 'Search by city or host institution...'}
        exportFileName="away-and-abroad"
        emptyTitle="No Absences Found"
        emptyDescription={canWrite ? 'Try a different search, or add the first absence.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      {toReturn ? <RecordReturnModal pageTitle={pageTitle} absence={toReturn} onClose={() => { setToReturn(null) }} /> : null}
      <ConfirmDialog
        id="dlgDeleteAbsence"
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

/** The Away & Abroad tab of Member Details: the member's absences. */
export function MemberAbsencesTab({ member }: MemberTabProps) {
  const access = useFeatureAccess(PORTAL_PATHS.absences)
  return <AbsencesList pageTitle="Member Details" member={toMemberRef(member)} canWrite={access.canWrite} />
}

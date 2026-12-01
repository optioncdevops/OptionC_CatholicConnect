import { useMemo, useState, type ReactNode } from 'react'
import { ArrowDownCircle, ArrowUpCircle, Eye, FileUp, HandCoins, Pencil, Plus, Trash2, Undo2, User, Users } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { TextField, type DateRange } from '@app/components/form'
import { FilterBar, PageHeader, Row, Show, Stack, PagePanel } from '@app/components/layout'
import { Alert, Badge, Button, ButtonNavbar, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { formatDate, isoDatePart } from '@app/utilities/dateFormat'
import { formatPhoneMask } from '@app/utilities/phoneFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { loadAllDonors, useChangeDonorRole, useDeleteDonor, useDonorDateRange, useDonorList, useDonorRevertList } from '../hooks/useDonors'
import type { DonorListQuery, DonorRoleId, DonorSummary } from '../types/Donor.types'
import { DONOR_PATHS, DONOR_ROLE, canDeleteDonor, canDemoteDonor, canPromoteDonor, donorName, genderLabel, roleLabel, toPageQuery } from '../utils/donorUtils'
import { DONOR_MESSAGES, isValidDateRange } from '../validators/Donor.validator'
import { DonorDetailsModal } from './partials/DonorDetailsModal'
import { DonorGroupsTable } from './partials/DonorGroupsTable'
import { RevertImportModal } from './partials/RevertImportModal'

const PAGE_TITLE = 'Donor Details'

type DonorTab = 'individual' | 'group'

/** The one-row page that tells whether the last import has anything to revert (the legacy page hid Revert otherwise). */
const REVERT_PROBE = Object.freeze({ pageNumber: 1, pageSize: 1 })

const TABS: { key: DonorTab; id: string; label: string; icon: ReactNode }[] = [
  { key: 'individual', id: 'tabIndividualDonors', label: 'Individual Donors', icon: <Icon as={User} /> },
  { key: 'group', id: 'tabGroupDonors', label: 'Group Donors', icon: <Icon as={Users} /> },
]

/** A role change waiting for its confirmation. */
interface RoleChange {
  donor: DonorSummary
  roleId: DonorRoleId
}

/**
 * Donor Details (`/donors`, Admin; legacy `donor-list`): the members of the signed-in Admin's organisation, Admins included, paged, sorted and
 * searched on the server (sort keys `name`, `email`, `joined`) with a join-date filter; the Group Donors tab lists the organisation's groups.
 * Row actions follow the legacy rules (Delete and Promote for a donor, Demote for an Admin promoted from donor and not oneself); the API enforces
 * them again. Import Donors opens the import wizard; Revert Last Import (shown while the last import has donors to revert, legacy) opens the
 * revert list in a dialog.
 */
export default function DonorListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(DONOR_PATHS.list)
  const currentUserId = useSession((session) => toPositiveInt(session.user?.id))
  const remove = useDeleteDonor()
  const changeRole = useChangeDonorRole()
  const { data: revertProbe } = useDonorRevertList(REVERT_PROBE, access.canWrite)
  //#endregion

  //#region States
  const [tab, setTab] = useState<DonorTab>('individual')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [chosenDates, setDates] = useState<DateRange | null>(null)
  const [viewId, setViewId] = useState<number>()
  const [toDelete, setToDelete] = useState<DonorSummary | null>(null)
  const [roleChange, setRoleChange] = useState<RoleChange | null>(null)
  const [revertOpen, setRevertOpen] = useState(false)
  const dateRange = useDonorDateRange()
  // Until the user changes a date, the filter shows the default range the API reads from the donors' joined dates.
  const dates: DateRange = chosenDates ?? { from: isoDatePart(dateRange.data?.dateFrom), to: isoDatePart(dateRange.data?.dateTo) }
  const datesValid = isValidDateRange(dates.from, dates.to)
  const query: DonorListQuery = {
    ...toPageQuery(state),
    dateFrom: datesValid ? emptyToUndefined(dates.from) : undefined,
    dateTo: datesValid ? emptyToUndefined(dates.to) : undefined,
  }
  const { data, isLoading, isFetching, error } = useDonorList(query, tab === 'individual' && !dateRange.isPending)
  //#endregion

  //#region Handlers
  const handleAdd = () => { void navigate(DONOR_PATHS.add) }
  const handleImport = () => { void navigate(DONOR_PATHS.import) }

  const handleDates = (value: DateRange) => {
    setDates(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate(toDelete.userId, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }

  const confirmRoleChange = () => {
    if (!roleChange) return
    changeRole.mutate({ donorId: roleChange.donor.userId, roleId: roleChange.roleId }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setRoleChange(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setRoleChange(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DonorSummary>[]>(() => [
    { id: 'name', header: 'Name', accessorFn: (row) => donorName(row) },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'phone', header: 'Phone Number', accessorFn: (row) => formatPhoneMask(row.phoneNumber) || '-', enableSorting: false },
    { id: 'gender', header: 'Gender', accessorFn: (row) => genderLabel(row.gender) ?? '-', enableSorting: false },
    {
      id: 'role',
      header: 'Role',
      enableSorting: false,
      accessorFn: (row) => roleLabel(row.roleId),
      cell: ({ row }) => <Badge tone={row.original.roleId === DONOR_ROLE.admin ? 'info' : 'neutral'}>{roleLabel(row.original.roleId)}</Badge>,
    },
    { id: 'joined', header: 'Joined Date', accessorFn: (row) => formatDate(row.joinedDate) },
    actionsColumn<DonorSummary>((row) => [
      { key: 'view', id: 'menuItemViewDonor', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setViewId(row.userId) } },
      { key: 'donations', id: 'menuItemDonorDonations', label: 'Donations', icon: <Icon as={HandCoins} />, onSelect: () => { void navigate(DONOR_PATHS.donations, { state: { donorId: row.userId } }) } },
      ...(access.canWrite
        ? [
            { key: 'edit', id: 'menuItemEditDonor', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(DONOR_PATHS.edit, { state: { id: row.userId } }) } },
            ...(canPromoteDonor(row) ? [{ key: 'promote', id: 'menuItemPromoteDonor', label: 'Promote To Admin', icon: <Icon as={ArrowUpCircle} />, onSelect: () => { setRoleChange({ donor: row, roleId: DONOR_ROLE.admin }) } }] : []),
            ...(canDemoteDonor(row, currentUserId) ? [{ key: 'demote', id: 'menuItemDemoteDonor', label: 'Demote To Donor', icon: <Icon as={ArrowDownCircle} />, onSelect: () => { setRoleChange({ donor: row, roleId: DONOR_ROLE.donor }) } }] : []),
            ...(canDeleteDonor(row) ? [{ key: 'delete', id: 'menuItemDeleteDonor', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }] : []),
          ]
        : []),
    ]),
  ], [navigate, access.canWrite, currentUserId])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite
          ? (
              <Row wrap>
                <Show when={(revertProbe?.totalCount ?? 0) > 0}>
                  <Button id="btnRevertLastImport" variant="outline" startIcon={<Icon as={Undo2} />} onClick={() => { setRevertOpen(true) }}>Revert Last Import</Button>
                </Show>
                <Button id="btnImportDonors" variant="outline" startIcon={<Icon as={FileUp} />} onClick={handleImport}>Import Donors</Button>
                <Button id="btnAddDonor" startIcon={<Icon as={Plus} />} onClick={handleAdd}>Add Donor</Button>
              </Row>
            )
          : undefined}
      />
      <PagePanel>
      <ButtonNavbar id="navDonors" ariaLabel="Choose Donor Type" items={TABS} value={tab} onChange={setTab} />
      <Show when={tab === 'individual'} fallback={<DonorGroupsTable pageTitle={PAGE_TITLE} />}>
        <FilterBar>
          <TextField id="dtpJoinedDateFrom" label="Joined Date From" type="date" max={dates.to || undefined} value={dates.from} onChange={(e) => { handleDates({ ...dates, from: e.target.value }) }} />
          <TextField id="dtpJoinedDateTo" label="Joined Date To" type="date" min={dates.from || undefined} value={dates.to} error={datesValid ? undefined : DONOR_MESSAGES.dateRangeInvalid} onChange={(e) => { handleDates({ ...dates, to: e.target.value }) }} />
        </FilterBar>
        <Show when={error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <DataTable
          id="tblDonors"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => idToText(row.userId)}
          loading={isLoading || isFetching}
          exportFileName="donors"
          onRowClick={(row) => { setViewId(row.userId) }}
          emptyTitle="No Donors Found"
          emptyDescription={access.canWrite ? 'Try a different search or dates, or add the first donor.' : 'Try a different search or dates.'}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
          exportAll={{ load: () => loadAllDonors(query), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
        />
      </Show>
      <DonorDetailsModal donorId={viewId} pageTitle={PAGE_TITLE} onClose={() => { setViewId(undefined) }} />
      <RevertImportModal open={revertOpen} pageTitle={PAGE_TITLE} onClose={() => { setRevertOpen(false) }} />
      <ConfirmDialog
        id="dlgDeleteDonor"
        open={toDelete !== null}
        title="Delete Donor"
        message="This Donor Will Be Removed From The Organization."
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
      <ConfirmDialog
        id="dlgChangeDonorRole"
        open={roleChange !== null}
        title={roleChange?.roleId === DONOR_ROLE.admin ? 'Promote To Admin' : 'Demote To Donor'}
        message={roleChange?.roleId === DONOR_ROLE.admin ? 'This Donor Will Become An Admin Of The Organization.' : 'This Admin Will Become A Donor Of The Organization.'}
        confirmLabel={roleChange?.roleId === DONOR_ROLE.admin ? 'Promote' : 'Demote'}
        loading={changeRole.isPending}
        onConfirm={confirmRoleChange}
        onCancel={() => { setRoleChange(null) }}
      />
      </PagePanel>
    </Stack>
  )
  //#endregion
}

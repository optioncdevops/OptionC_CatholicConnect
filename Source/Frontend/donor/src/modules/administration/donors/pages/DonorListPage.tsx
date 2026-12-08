import { useMemo, useState, type ReactNode } from 'react'
import { ArrowDownCircle, ArrowUpCircle, Eye, FileUp, Filter, HandCoins, Pencil, Plus, Trash2, User, UserCheck, UserMinus, Users } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DatePicker, type DateRange } from '@app/components/formControls'
import { FilterBar, PageHeader, Row, Show, Stack, PagePanel } from '@app/components/layout'
import { Alert, Badge, Button, ButtonNavbar, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { formatDate, todayIsoDate } from '@app/utilities/dateFormat'
import { formatPhoneMask } from '@app/utilities/phoneFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { loadAllDonors, useChangeDonorRole, useChangeDonorStatus, useDeleteDonor, useDonorList } from '../hooks/useDonors'
import type { DonorListQuery, DonorRoleId, DonorSummary } from '../types/Donor.types'
import { DONOR_PATHS, DONOR_ROLE, canChangeDonorStatus, canDeleteDonor, canDemoteDonor, canPromoteDonor, donorName, genderLabel, roleLabel, statusLabel, toPageQuery } from '../utils/donorUtils'
import { DONOR_MESSAGES, isValidDateRange } from '../validators/Donor.validator'
import { DonorDetailsModal } from './partials/DonorDetailsModal'
import { DonorGroupsTable } from './partials/DonorGroupsTable'

const PAGE_TITLE = 'Donor Details'

type DonorTab = 'individual' | 'group'

/** Every row action shows as an icon (review 2026-12-01: no "..." menu on this list). A click on the row opens nothing: View is the eye icon (owner request 2026-12-07). */
const MAX_DIRECT_ACTIONS = 8

/** The Joined Date filter starts with no From date (every earlier donor is listed) and To = today (owner 2026-12-03); Clear Filters returns to it. */
const initialJoinedDates = (): DateRange => ({ from: '', to: todayIsoDate() })

const TABS: { key: DonorTab; id: string; label: string; icon: ReactNode }[] = [
  { key: 'individual', id: 'tabIndividualDonors', label: 'Individual Donors', icon: <Icon as={User} /> },
  { key: 'group', id: 'tabGroupDonors', label: 'Group Donors', icon: <Icon as={Users} /> },
]

/** A role change waiting for its confirmation. */
interface RoleChange {
  donor: DonorSummary
  roleId: DonorRoleId
}

/** An activate / deactivate waiting for its confirmation. */
interface StatusChange {
  donor: DonorSummary
  isActive: boolean
}

/**
 * Donor Details (`/donors`, Admin; legacy `donor-list`): the members of the signed-in Admin's organisation, Admins included, paged, sorted and
 * searched on the server (sort keys `name`, `email`, `joined`) with a join-date filter that starts with no From date and To = today (each date can be cleared; Clear Filters returns to that); the Group
 * Donors tab lists the organisation's groups. The Action column comes first and shows every action as an icon. Row actions follow the legacy
 * rules (Delete, Promote and Activate / Deactivate for a donor, Demote for an Admin promoted from donor and not oneself); the API enforces them
 * again. Inactive donors stay listed with their status (they cannot sign in). Import Donors opens the import wizard (review 2026-12-01: no
 * Revert Last Import button).
 */
export default function DonorListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(DONOR_PATHS.list)
  const currentUserId = useSession((session) => toPositiveInt(session.user?.id))
  const remove = useDeleteDonor()
  const changeRole = useChangeDonorRole()
  const changeStatus = useChangeDonorStatus()
  //#endregion

  //#region States
  const [tab, setTab] = useState<DonorTab>('individual')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [dates, setDates] = useState<DateRange>(initialJoinedDates)
  const [viewId, setViewId] = useState<number>()
  const [toDelete, setToDelete] = useState<DonorSummary | null>(null)
  const [roleChange, setRoleChange] = useState<RoleChange | null>(null)
  const [statusChange, setStatusChange] = useState<StatusChange | null>(null)
  const datesValid = isValidDateRange(dates.from, dates.to)
  const datesChanged = dates.from !== '' || dates.to !== todayIsoDate()
  const query: DonorListQuery = {
    ...toPageQuery(state),
    dateFrom: datesValid ? emptyToUndefined(dates.from) : undefined,
    dateTo: datesValid ? emptyToUndefined(dates.to) : undefined,
  }
  const { data, isLoading, isFetching, error } = useDonorList(query, tab === 'individual')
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

  const confirmStatusChange = () => {
    if (!statusChange) return
    changeStatus.mutate({ donorId: statusChange.donor.userId, isActive: statusChange.isActive }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setStatusChange(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setStatusChange(null) },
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
    { id: 'name', header: 'Name', accessorFn: (row) => donorName(row), meta: { minWidth: 'lg', nowrap: true } },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'phone', header: 'Phone Number', accessorFn: (row) => formatPhoneMask(row.phoneNumber) || '-', enableSorting: false, meta: { nowrap: true } },
    { id: 'gender', header: 'Gender', accessorFn: (row) => genderLabel(row.gender) ?? '-', enableSorting: false },
    {
      id: 'role',
      header: 'Role',
      enableSorting: false,
      accessorFn: (row) => roleLabel(row.roleId),
      cell: ({ row }) => <Badge tone={row.original.roleId === DONOR_ROLE.admin ? 'info' : 'neutral'}>{roleLabel(row.original.roleId)}</Badge>,
    },
    { id: 'joined', header: 'Joined Date', accessorFn: (row) => formatDate(row.joinedDate) },
    {
      id: 'status',
      header: 'Status',
      enableSorting: false,
      accessorFn: (row) => statusLabel(row.isActive),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'}>{statusLabel(row.original.isActive)}</Badge>,
    },
    // Edit, Delete, then the other actions (owner order 2026-12-07).
    actionsColumn<DonorSummary>((row) => [
      ...(access.canWrite
        ? [
            { key: 'edit', id: 'menuItemEditDonor', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(DONOR_PATHS.edit, { state: { id: row.userId } }) } },
            ...(canDeleteDonor(row) ? [{ key: 'delete', id: 'menuItemDeleteDonor', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }] : []),
          ]
        : []),
      { key: 'view', id: 'menuItemViewDonor', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setViewId(row.userId) } },
      { key: 'donations', id: 'menuItemDonorDonations', label: 'Donations', icon: <Icon as={HandCoins} />, onSelect: () => { void navigate(DONOR_PATHS.donations, { state: { donorId: row.userId } }) } },
      ...(access.canWrite
        ? [
            ...(canPromoteDonor(row) ? [{ key: 'promote', id: 'menuItemPromoteDonor', label: 'Promote To Admin', icon: <Icon as={ArrowUpCircle} />, onSelect: () => { setRoleChange({ donor: row, roleId: DONOR_ROLE.admin }) } }] : []),
            ...(canDemoteDonor(row, currentUserId) ? [{ key: 'demote', id: 'menuItemDemoteDonor', label: 'Demote To Donor', icon: <Icon as={ArrowDownCircle} />, onSelect: () => { setRoleChange({ donor: row, roleId: DONOR_ROLE.donor }) } }] : []),
            ...(canChangeDonorStatus(row)
              ? [row.isActive
                  ? { key: 'deactivate', id: 'menuItemDeactivateDonor', label: 'Deactivate', icon: <Icon as={UserMinus} />, tone: 'danger' as const, onSelect: () => { setStatusChange({ donor: row, isActive: false }) } }
                  : { key: 'activate', id: 'menuItemActivateDonor', label: 'Activate', icon: <Icon as={UserCheck} />, onSelect: () => { setStatusChange({ donor: row, isActive: true }) } }]
              : []),
          ]
        : []),
    ], MAX_DIRECT_ACTIONS),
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
                <Button id="btnImportDonors" variant="outline" startIcon={<Icon as={FileUp} />} onClick={handleImport}>Import Donors</Button>
                <Button id="btnAddDonor" startIcon={<Icon as={Plus} />} onClick={handleAdd}>Add Donor</Button>
              </Row>
            )
          : undefined}
      />
      <PagePanel>
      <ButtonNavbar id="navDonors" ariaLabel="Choose Donor Type" items={TABS} value={tab} onChange={setTab} />
      <Show when={tab === 'individual'} fallback={<DonorGroupsTable pageTitle={PAGE_TITLE} />}>
        <FilterBar actions={<Button id="btnClearDonorFilters" variant="outline" startIcon={<Icon as={Filter} />} disabled={!datesChanged} onClick={() => { handleDates(initialJoinedDates()) }}>Clear Filters</Button>}>
          <DatePicker name="dtpJoinedDateFrom" label="Joined Date From" placeholder="Select joined date from" format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" maxDate={dates.to || undefined} value={dates.from} onChange={(value) => { handleDates({ ...dates, from: value ?? '' }) }} />
          <DatePicker name="dtpJoinedDateTo" label="Joined Date To" placeholder="Select joined date to" format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" minDate={dates.from || undefined} value={dates.to} error={datesValid ? undefined : DONOR_MESSAGES.dateRangeInvalid} onChange={(value) => { handleDates({ ...dates, to: value ?? '' }) }} />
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
          emptyTitle="No Donors Found"
          emptyDescription={access.canWrite ? 'Try a different search or dates, or add the first donor.' : 'Try a different search or dates.'}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
          exportAll={{ load: () => loadAllDonors(query), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
        />
      </Show>
      <DonorDetailsModal donorId={viewId} pageTitle={PAGE_TITLE} onClose={() => { setViewId(undefined) }} />
      <ConfirmDialog
        id="dlgDeleteDonor"
        open={toDelete !== null}
        title="Delete Donor"
        message="Are you sure to delete this Donor from the organization?"
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
      <ConfirmDialog
        id="dlgChangeDonorStatus"
        open={statusChange !== null}
        title={statusChange?.isActive ? 'Activate Donor' : 'Deactivate Donor'}
        message={statusChange?.isActive ? 'Are you sure to activate this Donor? The donor can sign in to the organization again.' : 'Are you sure to deactivate this Donor? The donor can no longer sign in to the organization.'}
        confirmLabel={statusChange?.isActive ? 'Activate' : 'Deactivate'}
        tone={statusChange?.isActive ? 'success' : 'warning'}
        loading={changeStatus.isPending}
        onConfirm={confirmStatusChange}
        onCancel={() => { setStatusChange(null) }}
      />
      <ConfirmDialog
        id="dlgChangeDonorRole"
        open={roleChange !== null}
        title={roleChange?.roleId === DONOR_ROLE.admin ? 'Promote To Admin' : 'Demote To Donor'}
        message={roleChange?.roleId === DONOR_ROLE.admin ? 'Are you sure to promote this Donor? The donor becomes an admin of the organization.' : 'Are you sure to demote this Admin? The admin becomes a donor of the organization.'}
        tone={roleChange?.roleId === DONOR_ROLE.admin ? 'primary' : 'warning'}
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

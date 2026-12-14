import { useMemo, useState } from 'react'
import { ArrowLeft, Link, Pencil, Power, Trash2, UserCheck } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Fact, Grid, PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteHousehold, useHousehold, useSetHouseholdStatus } from '../hooks/useHouseholds'
import type { HouseholdFamily, HouseholdHistory, HouseholdMember } from '../types/Household.types'
import { canRetireHousehold, householdAddress, householdEndReasonLabel, householdIdFromState, householdStatusLabel, householdStatusTone } from '../utils/householdUtils'
import { AssociateFamilyDialog } from './partials/AssociateFamilyDialog'
import { ChangeHouseholdHeadDialog } from './partials/ChangeHouseholdHeadDialog'
import { RemoveFamilyDialog } from './partials/RemoveFamilyDialog'

const PAGE_TITLE = 'Household Details'

/**
 * Household Details (`/household-details`, the id in `location.state`): the household, its current families, the members of those families with the Head of
 * Family and Head of Household flags, and the Association History (bounded lists, bound in the browser). With Read/Write: Edit, Associate Family, Remove
 * Family Association, Change Head Of Household, Activate or Deactivate and Delete. An inactive household only allows removing a family, activating and
 * deleting (owner decision F18); a household with families cannot be deleted (F19) or deactivated (owner request 2026-12-14): both buttons show only
 * when it has none. The server checks every rule again.
 */
export default function HouseholdDetailsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess('/households')
  const id = householdIdFromState(location.state)
  const detail = useHousehold(id)
  const remove = useDeleteHousehold()
  const setStatus = useSetHouseholdStatus()
  //#endregion

  //#region States
  const [associateOpen, setAssociateOpen] = useState(false)
  const [headOpen, setHeadOpen] = useState(false)
  const [toRemove, setToRemove] = useState<HouseholdFamily | null>(null)
  const [confirmDelete, setConfirmDelete] = useState(false)
  const [confirmToggle, setConfirmToggle] = useState(false)
  //#endregion

  //#region Functions
  const goToList = () => { void navigate('/households') }
  const household = detail.data?.household
  const canChange = access.canWrite && household?.isActive === true
  //#endregion

  //#region Handlers
  const deleteHousehold = () => {
    if (id === undefined) return
    remove.mutate(id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setConfirmDelete(false); goToList() },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setConfirmDelete(false) },
    })
  }

  const toggleStatus = () => {
    if (id === undefined || !household) return
    setStatus.mutate({ householdId: id, isActive: !household.isActive }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setConfirmToggle(false) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setConfirmToggle(false) },
    })
  }
  //#endregion

  //#region Columns
  const familyColumns = useMemo<ColumnDef<HouseholdFamily>[]>(() => [
    { id: 'code', header: 'Family Ref', accessorKey: 'code' },
    { id: 'name', header: 'Family Name', accessorKey: 'name' },
    { id: 'headName', header: 'Head Of Family', accessorFn: (row) => row.headName ?? '-' },
    { id: 'memberCount', header: 'Members', accessorKey: 'memberCount', meta: { align: 'right' } },
    { id: 'startedOn', header: 'Associated On', accessorFn: (row) => formatDate(row.startedOn) },
    { id: 'status', header: 'Status', accessorFn: (row) => householdStatusLabel(row.isActive), cell: ({ row }) => <Badge tone={householdStatusTone(row.original.isActive)} dot>{householdStatusLabel(row.original.isActive)}</Badge> },
    ...(access.canWrite
      ? [actionsColumn<HouseholdFamily>((row) => [
          { key: 'remove', id: 'menuItemRemoveHouseholdFamily', label: 'Remove Family Association', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToRemove(row) } },
        ])]
      : []),
  ], [access.canWrite])

  const memberColumns = useMemo<ColumnDef<HouseholdMember>[]>(() => [
    { id: 'fullName', header: 'Name', accessorKey: 'fullName' },
    { id: 'familyName', header: 'Family', accessorKey: 'familyName' },
    { id: 'relationshipName', header: 'Relationship', accessorKey: 'relationshipName' },
    { id: 'flags', header: 'Head', enableSorting: false, cell: ({ row }) => (
      <Stack gap={1}>
        <Show when={row.original.isHouseholdHead}><Badge tone="gold">Head Of Household</Badge></Show>
        <Show when={row.original.isFamilyHead}><Badge tone="info">Head Of Family</Badge></Show>
        <Show when={!row.original.isHouseholdHead && !row.original.isFamilyHead}>-</Show>
      </Stack>
    ) },
    { id: 'status', header: 'Status', accessorFn: (row) => householdStatusLabel(row.isActive), cell: ({ row }) => <Badge tone={householdStatusTone(row.original.isActive)} dot>{householdStatusLabel(row.original.isActive)}</Badge> },
  ], [])

  const historyColumns = useMemo<ColumnDef<HouseholdHistory>[]>(() => [
    { id: 'familyName', header: 'Family', accessorFn: (row) => `${row.familyName} (${row.familyCode})` },
    { id: 'startedOn', header: 'Start Date', accessorFn: (row) => formatDate(row.startedOn) },
    { id: 'endedOn', header: 'End Date', accessorFn: (row) => (row.endedOn ? formatDate(row.endedOn) : '-') },
    { id: 'endReason', header: 'Ended Because', accessorFn: (row) => householdEndReasonLabel(row.endReason) },
    { id: 'reason', header: 'Reason', accessorFn: (row) => row.reason ?? '-', enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => (row.endedOn ? 'Ended' : 'Current'), cell: ({ row }) => <Badge tone={row.original.endedOn ? 'neutral' : 'success'} dot>{row.original.endedOn ? 'Ended' : 'Current'}</Badge> },
  ], [])
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to="/households" replace />
  if (detail.isLoading) return <PageSpinner />
  if (detail.error || !detail.data || !household) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(detail.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        description={`${household.name} (${household.code})`}
        actions={
          <Row gap={2} wrap>
            <Button id="btnBackToHouseholds" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={goToList}>Back To Households</Button>
            <Show when={canChange}>
              <Button id="btnEditHousehold" variant="outline" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate('/edit-household', { state: { id } }) }}>Edit</Button>
              <Button id="btnAssociateFamily" variant="outline" startIcon={<Icon as={Link} />} onClick={() => { setAssociateOpen(true) }}>Associate Family</Button>
              <Button id="btnChangeHouseholdHead" variant="outline" startIcon={<Icon as={UserCheck} />} onClick={() => { setHeadOpen(true) }}>Change Head Of Household</Button>
            </Show>
            <Show when={access.canWrite && (!household.isActive || canRetireHousehold(household.familyCount))}>
              <Button id="btnToggleHousehold" variant={household.isActive ? 'warning' : 'success'} startIcon={<Icon as={Power} />} onClick={() => { setConfirmToggle(true) }}>{household.isActive ? 'Deactivate' : 'Activate'}</Button>
            </Show>
            <Show when={access.canWrite && canRetireHousehold(household.familyCount)}>
              <Button id="btnDeleteHousehold" variant="danger" startIcon={<Icon as={Trash2} />} onClick={() => { setConfirmDelete(true) }}>Delete</Button>
            </Show>
          </Row>
        }
      />
      <Show when={!household.isActive}>
        <Alert tone="warning" title={PAGE_TITLE}>This household is inactive. Its families stay, but it cannot be edited, given a family or a new head until it is activated again.</Alert>
      </Show>
      <PrimaryCard id="sectionHouseholdInformation" title="Household Information">
        <Grid cols={3} gap={4}>
          <Fact id="txtHouseholdReference" label="Household Reference" value={household.code} />
          <Fact id="txtHouseholdName" label="Household Name" value={household.name} />
          <Fact id="txtHouseholdStatus" label="Status" value={<Badge tone={householdStatusTone(household.isActive)} dot>{householdStatusLabel(household.isActive)}</Badge>} />
          <Fact id="txtHeadOfHousehold" label="Head Of Household" value={household.headName ? `${household.headName} (${household.headFamilyName ?? '-'})` : null} />
          <Fact id="txtHouseholdFamilyCount" label="No. Of Families" value={String(household.familyCount)} />
          <Fact id="txtHouseholdMemberCount" label="No. Of Members" value={String(household.memberCount)} />
          <Fact id="txtHouseholdAddress" label="Address" value={householdAddress(household)} />
          <Fact id="txtHouseholdInactiveOn" label="Inactive Since" value={household.inactiveOn ? formatDate(household.inactiveOn) : null} />
          <Fact id="txtHouseholdCreatedAt" label="Created On" value={formatDate(household.createdAt)} />
        </Grid>
      </PrimaryCard>
      <PrimaryCard id="sectionAssociatedFamilies" title="Associated Families">
        <DataTable
          id="tblHouseholdFamilies"
          embedded
          columns={familyColumns}
          data={detail.data.families}
          getRowId={(row) => String(row.id)}
          searchable={false}
          exportFileName="household-families"
          emptyTitle="No Families"
          emptyDescription="No family belongs to this household now."
        />
      </PrimaryCard>
      <PrimaryCard id="sectionHouseholdMembers" title="Household Members">
        <DataTable
          id="tblHouseholdMembers"
          embedded
          columns={memberColumns}
          data={detail.data.members}
          getRowId={(row) => String(row.id)}
          exportFileName="household-members"
          emptyTitle="No Members"
          emptyDescription="The families of this household have no active members."
        />
      </PrimaryCard>
      <PrimaryCard id="sectionAssociationHistory" title="Association History">
        <DataTable
          id="tblHouseholdHistory"
          embedded
          columns={historyColumns}
          data={detail.data.history}
          getRowId={(row) => String(row.id)}
          searchable={false}
          exportFileName="household-history"
          emptyTitle="No History"
          emptyDescription="No family has been associated with this household yet."
        />
      </PrimaryCard>
      <AssociateFamilyDialog householdId={associateOpen ? id : undefined} householdName={household.name} pageTitle={PAGE_TITLE} onClose={() => { setAssociateOpen(false) }} />
      <ChangeHouseholdHeadDialog householdId={headOpen ? id : undefined} currentHeadId={household.headMemberId} householdName={household.name} pageTitle={PAGE_TITLE} onClose={() => { setHeadOpen(false) }} />
      <RemoveFamilyDialog householdId={id} family={toRemove} pageTitle={PAGE_TITLE} onClose={() => { setToRemove(null) }} />
      <ConfirmDialog
        id="dlgDeleteHousehold"
        open={confirmDelete}
        title="Delete Household"
        message={`${household.name} will be deleted. Only a household without families can be deleted; its history is kept.`}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={deleteHousehold}
        onCancel={() => { setConfirmDelete(false) }}
      />
      <ConfirmDialog
        id="dlgToggleHousehold"
        open={confirmToggle}
        title={household.isActive ? 'Deactivate Household' : 'Activate Household'}
        message={household.isActive ? `${household.name} will be deactivated. It cannot be changed until it is activated again.` : `${household.name} will be activated again.`}
        confirmLabel={household.isActive ? 'Deactivate' : 'Activate'}
        tone={household.isActive ? 'warning' : 'primary'}
        loading={setStatus.isPending}
        onConfirm={toggleStatus}
        onCancel={() => { setConfirmToggle(false) }}
      />
    </Stack>
  )
  //#endregion
}

import { useMemo, useState } from 'react'
import { CalendarDays, ClipboardList, DollarSign, Eye, Gift, Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DonutChartCard } from '@app/components/charts'
import { actionsColumn, DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text, MetricBar } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, LinkButton, Skeleton } from '@app/components/ui'
import { Card, CardCell, CardGrid } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { formatCount } from '@app/utilities/format'
import { formatMoney } from '@app/utilities/money'
import { useDeleteDashboardCommitment, useDonorDashboard } from '../../hooks/useDashboard'
import type { DashboardCommitment, DashboardDonation, DashboardEventAmount, DashboardEventInvitation } from '../../types/Dashboard.types'
import {
  DASHBOARD_MESSAGES, DASHBOARD_PATHS, commitmentRowKey, donationRowKey, donationTarget, firstRows, hasMoreRows, isItemPledge, orDash, toDeleteTarget,
  toDonationSlices,
} from '../../utils/dashboardUtils'
import { DashboardKpi } from './DashboardKpi'
import { DonorSessionDialogs } from './DonorSessionDialogs'

interface DonorDashboardViewProps {
  pageTitle: string
}

/**
 * The Donor dashboard (role 3; legacy `donor-dashboard`): the cards Amount Donated, Gifts Donated, Active Events and Commitments; the donut and
 * the table of the 10 recent donations (an organisation donation marked); the upcoming events of the organisation (5 rows, "View More" to Events
 * when a sixth came back); the events shared in the donor's groups; the 10 recent commitments with Edit and Delete as on My Commitments; and, once
 * per sign-in session, the failed donations and wishlist dialogs. Active Events, the upcoming events and the invitations are the token organisation's.
 */
export function DonorDashboardView({ pageTitle }: DonorDashboardViewProps) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(DASHBOARD_PATHS.myCommitments)
  const remove = useDeleteDashboardCommitment()
  const { data, isLoading, isFetching, error } = useDonorDashboard()
  //#endregion

  //#region States
  const [toDelete, setToDelete] = useState<DashboardCommitment | null>(null)
  const donations = useMemo(() => data?.recentDonations ?? [], [data])
  const slices = useMemo(() => toDonationSlices(donations), [donations])
  const hasOrgDonation = donations.some((row) => row.isOrgDonation)
  const upcoming = useMemo(() => data?.upcomingEvents ?? [], [data])
  const totals = data?.totals
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDeleteTarget(toDelete), {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const donationColumns = useMemo<ColumnDef<DashboardDonation>[]>(() => [
    {
      id: 'event',
      header: 'Event Name',
      accessorFn: (row) => donationTarget(row),
      cell: ({ row }) => (
        <Row gap={2} wrap>
          <Text as="span">{donationTarget(row.original)}</Text>
          <Show when={row.original.isOrgDonation}>
            <Badge tone="warning">Organization</Badge>
          </Show>
        </Row>
      ),
    },
    { id: 'groupName', header: 'Group Name', accessorFn: (row) => orDash(row.groupName) },
    { id: 'donationType', header: 'Donation Type', accessorFn: (row) => orDash(row.paymentMethod) },
    { id: 'date', header: 'Donation Date', accessorFn: (row) => formatDate(row.donatedOn) },
    { id: 'amount', header: 'Amount', accessorFn: (row) => formatMoney(row.amount), meta: { align: 'right' } },
  ], [])

  const upcomingColumns = useMemo<ColumnDef<DashboardEventAmount>[]>(() => [
    actionsColumn<DashboardEventAmount>((row) => [
      { key: 'view', id: 'menuItemViewUpcomingEvent', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(DASHBOARD_PATHS.eventDetails, { state: { eventId: row.eventId } }) } },
    ]),
    { id: 'event', header: 'Event Name', accessorKey: 'eventName' },
    { id: 'date', header: 'Event Date', accessorFn: (row) => formatDate(row.startDate) },
    { id: 'goal', header: 'Goal', accessorFn: (row) => formatMoney(row.targetAmount), meta: { align: 'right' } },
    { id: 'raised', header: 'Funds Raised', accessorFn: (row) => formatMoney(row.raisedAmount), meta: { align: 'right' } },
  ], [navigate])

  const invitationColumns = useMemo<ColumnDef<DashboardEventInvitation>[]>(() => [
    {
      id: 'event',
      header: 'Event Name',
      accessorKey: 'eventName',
      cell: ({ row }) => (
        <LinkButton id={`lnkInvitationEvent${row.id}`} onClick={() => { void navigate(DASHBOARD_PATHS.eventDetails, { state: { eventId: row.original.eventId } }) }}>
          {row.original.eventName}
        </LinkButton>
      ),
    },
    { id: 'invitedBy', header: 'Invited By', accessorFn: (row) => orDash(row.invitedBy) },
    { id: 'groupName', header: 'Group Name', accessorFn: (row) => orDash(row.groupName) },
  ], [navigate])

  const commitmentColumns = useMemo<ColumnDef<DashboardCommitment>[]>(() => {
    const action = actionsColumn<DashboardCommitment>((row) => [
      {
        key: 'edit',
        id: 'menuItemEditCommitment',
        label: 'Edit',
        icon: <Icon as={Pencil} />,
        onSelect: () => {
          if (isItemPledge(row)) void navigate(DASHBOARD_PATHS.pledge, { state: { eventId: row.eventId } })
          else void navigate(DASHBOARD_PATHS.donation, { state: { donationId: row.donationId } })
        },
      },
      { key: 'delete', id: 'menuItemDeleteCommitment', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(row) } },
    ])
    return [
      ...(access.canWrite ? [action] : []),
      { id: 'event', header: 'Event Name', accessorFn: (row) => orDash(row.eventName) },
      { id: 'groupName', header: 'Group Name', accessorFn: (row) => orDash(row.groupName) },
      { id: 'giftName', header: 'Gift Name', accessorFn: (row) => orDash(row.giftName) },
      { id: 'date', header: 'Committed Date', accessorFn: (row) => formatDate(row.committedOn) },
      { id: 'committedQuantity', header: 'Committed Quantity', accessorFn: (row) => orDash(row.committedQuantity), meta: { align: 'right' } },
      { id: 'amount', header: 'Committed Amount', accessorFn: (row) => formatMoney(row.amount), meta: { align: 'right' } },
    ]
  }, [access.canWrite, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <CardGrid>
        <Show when={totals} fallback={<><CardCell span="3"><Skeleton height="lg" /></CardCell><CardCell span="3"><Skeleton height="lg" /></CardCell><CardCell span="3"><Skeleton height="lg" /></CardCell><CardCell span="3"><Skeleton height="lg" /></CardCell></>}>
          <CardCell span="12">
            <MetricBar>
              <DashboardKpi tone="success" id="cardAmountDonated" label="Amount Donated" value={formatMoney(totals?.yearToDateAmount)} hint="Year To Date" fact={{ label: 'Overall', value: formatMoney(totals?.overallAmount) }} icon={<Icon as={DollarSign} size="lg" />} />
              <DashboardKpi tone="secondary" id="cardGiftsDonated" label="Gifts Donated" value={formatCount(totals?.giftQuantity)} hint="Gifts Count" fact={{ label: 'Estimated Amount', value: formatMoney(totals?.giftAmount) }} icon={<Icon as={Gift} size="lg" />} />
              <DashboardKpi tone="primary" id="lnkActiveEvents" label="Active Events" value={formatCount(totals?.activeEventCount)} hint="Overall" to={DASHBOARD_PATHS.events} icon={<Icon as={CalendarDays} size="lg" />} />
              <DashboardKpi tone="warning" id="lnkCommitments" label="Commitments" value={formatCount(totals?.commitmentCount)} hint="Overall" to={DASHBOARD_PATHS.myCommitments} icon={<Icon as={ClipboardList} size="lg" />} />
            </MetricBar>
          </CardCell>
        </Show>
        {/* The table and the chart of the Recent 10 Donations fill the row, so the two cards are always the same height (owner request 2026-12-07). */}
        <CardCell span="7" stretch>
          <Card
            id="cardRecentDonations"
            title="Recent 10 Donations"
            actions={donations.length > 0 ? <Button id="btnViewMoreDonations" size="sm" variant="outline" onClick={() => { void navigate(DASHBOARD_PATHS.myGiving) }}>View More</Button> : undefined}
          >
            <Stack gap={3}>
              <DataTable
                id="tblRecentDonations"
                level="secondary"
                columns={donationColumns}
                data={donations}
                getRowId={donationRowKey}
                loading={isLoading || isFetching}
                searchable={false}
                columnMenu={false}
                emptyTitle="No Donations Yet"
              />
              <Show when={hasOrgDonation}>
                <Text tone="muted">{DASHBOARD_MESSAGES.organizationNote}</Text>
              </Show>
            </Stack>
          </Card>
        </CardCell>
        <CardCell span="5" stretch>
          <Show when={!isLoading} fallback={<Skeleton height="lg" />}>
            <DonutChartCard title="Recent 10 Donations" data={slices} totalLabel="Total" formatValue={formatMoney} emptyTitle="No Donations Yet" />
          </Show>
        </CardCell>
        <CardCell span="12">
          <Card
            id="cardUpcomingEvents"
            title="Upcoming Events"
            actions={hasMoreRows(upcoming) ? <Button id="btnViewMoreUpcomingEvents" size="sm" variant="outline" onClick={() => { void navigate(DASHBOARD_PATHS.events) }}>View More</Button> : undefined}
          >
            <DataTable
              id="tblUpcomingEvents"
              level="secondary"
              columns={upcomingColumns}
              data={firstRows(upcoming)}
              getRowId={(row) => String(row.eventId)}
              loading={isLoading || isFetching}
              searchable={false}
              columnMenu={false}
              emptyTitle="No Upcoming Events"
            />
          </Card>
        </CardCell>
        <CardCell span="12">
          <Card id="cardEventInvitations" title="Invitation For Events">
            <DataTable
              id="tblEventInvitations"
              level="secondary"
              columns={invitationColumns}
              data={data?.eventInvitations ?? []}
              getRowId={(row) => String(row.sharedId)}
              loading={isLoading || isFetching}
              searchable={false}
              columnMenu={false}
              emptyTitle="No Event Invitations"
            />
          </Card>
        </CardCell>
        <CardCell span="12">
          <Card
            id="cardRecentCommitments"
            title="Recent 10 Commitments"
            actions={(totals?.commitmentCount ?? 0) > 0 ? <Button id="btnViewMoreCommitments" size="sm" variant="outline" onClick={() => { void navigate(DASHBOARD_PATHS.myCommitments) }}>View More</Button> : undefined}
          >
            <DataTable
              id="tblRecentCommitments"
              level="secondary"
              columns={commitmentColumns}
              data={data?.recentCommitments ?? []}
              getRowId={commitmentRowKey}
              loading={isLoading || isFetching}
              searchable={false}
              columnMenu={false}
              emptyTitle="No Commitments Found"
            />
          </Card>
        </CardCell>
      </CardGrid>
      <ConfirmDialog
        id="dlgDeleteCommitment"
        open={toDelete !== null}
        title="Delete Commitment"
        message={DASHBOARD_MESSAGES.deleteCommitmentQuestion}
        recordName={toDelete?.eventName}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
      <DonorSessionDialogs pageTitle={pageTitle} />
    </Stack>
  )
  //#endregion
}

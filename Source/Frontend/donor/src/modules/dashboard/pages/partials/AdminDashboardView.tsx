import { useMemo } from 'react'
import { CalendarClock, CalendarDays, DollarSign, Eye, Gift, Percent, Users } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { LineChartCard } from '@app/components/charts'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Grid, Show, Stack, StatCard } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, PrimaryCard, ProgressBar, SecondaryCard, Skeleton } from '@app/components/ui'
import { currentYear, formatDate } from '@app/utilities/dateFormat'
import { formatCount, formatPercent } from '@app/utilities/format'
import { formatMoney } from '@app/utilities/money'
import { formatPhoneDisplay } from '@app/utilities/phoneFormat'
import { useAdminDashboard } from '../../hooks/useDashboard'
import type { DashboardEventAmount, DashboardTopDonor } from '../../types/Dashboard.types'
import { DASHBOARD_PATHS, chartMonths, eventAmountScale, firstRows, hasMoreRows, orDash, toChartSeries } from '../../utils/dashboardUtils'
import { AccessPermissionAlert } from './AccessPermissionAlert'

interface AdminDashboardViewProps {
  pageTitle: string
}

/**
 * The Admin dashboard (role 2; legacy `admin-dashboard`) of the token's organisation: the cards Funds Raised, Gifts Received, Donors, Donor
 * Retention, Events and the next event; the chart "Funds Raised In {year}"; Target Exceeded; the upcoming events and the top donors (5 rows,
 * "View More" when a sixth came back); and, once per sign-in session, the access permission alert.
 */
export function AdminDashboardView({ pageTitle }: AdminDashboardViewProps) {
  //#region Hooks
  const navigate = useNavigate()
  const { data, isLoading, isFetching, error } = useAdminDashboard()
  //#endregion

  //#region States
  const funds = data?.funds
  const counts = data?.counts
  const next = data?.nextEvent ?? null
  const upcoming = useMemo(() => data?.upcomingEvents ?? [], [data])
  const topDonors = useMemo(() => data?.topDonors ?? [], [data])
  const months = useMemo(() => chartMonths(data?.chart ?? []), [data])
  const series = useMemo(() => toChartSeries(data?.chart ?? []), [data])
  //#endregion

  //#region Columns
  const upcomingColumns = useMemo<ColumnDef<DashboardEventAmount>[]>(() => [
    actionsColumn<DashboardEventAmount>((row) => [
      { key: 'view', id: 'menuItemViewEvent', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(DASHBOARD_PATHS.eventDetails, { state: { eventId: row.eventId } }) } },
    ]),
    { id: 'event', header: 'Event Name', accessorKey: 'eventName' },
    { id: 'goal', header: 'Goal', accessorFn: (row) => formatMoney(row.targetAmount), meta: { align: 'right' } },
    { id: 'raised', header: 'Funds Raised', accessorFn: (row) => formatMoney(row.raisedAmount), meta: { align: 'right' } },
    { id: 'date', header: 'Event Date', accessorFn: (row) => formatDate(row.startDate) },
  ], [navigate])

  const donorColumns = useMemo<ColumnDef<DashboardTopDonor>[]>(() => [
    actionsColumn<DashboardTopDonor>((row) => [
      { key: 'view', id: 'menuItemViewDonations', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(DASHBOARD_PATHS.donorDonations, { state: { donorId: row.donorId } }) } },
    ]),
    { id: 'name', header: 'Donor Name', accessorKey: 'donorName' },
    { id: 'phone', header: 'Phone Number', accessorFn: (row) => orDash(formatPhoneDisplay(row.phoneNumber)) },
    { id: 'email', header: 'Email', accessorFn: (row) => orDash(row.email) },
    { id: 'gifts', header: 'Estimated Gifts Value', accessorFn: (row) => formatMoney(row.estimatedGiftsValue), meta: { align: 'right' } },
    { id: 'funds', header: 'Funds Raised', accessorFn: (row) => formatMoney(row.fundsRaised), meta: { align: 'right' } },
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Grid cols="cards-3">
        <Show when={funds && counts} fallback={<><Skeleton height="lg" /><Skeleton height="lg" /><Skeleton height="lg" /><Skeleton height="lg" /><Skeleton height="lg" /><Skeleton height="lg" /></>}>
          <StatCard
            id="cardFundsRaised"
            label="Funds Raised"
            value={formatMoney(funds?.yearToDateAmount)}
            hint="Year To Date"
            facts={[{ label: 'Overall', value: formatMoney(funds?.overallAmount) }]}
            icon={<Icon as={DollarSign} />}
          />
          <StatCard
            id="cardGiftsReceived"
            label="Gifts Received"
            value={formatCount(funds?.giftQuantity)}
            hint="Gifts Count"
            facts={[{ label: 'Estimated Amount', value: formatMoney(funds?.giftAmount) }]}
            icon={<Icon as={Gift} />}
            tone="info"
          />
          <StatCard
            id="lnkDonors"
            label="Donors"
            value={formatCount(counts?.donorsYearToDate)}
            hint="Year To Date"
            facts={[{ label: 'Overall', value: formatCount(counts?.donorsOverall) }]}
            to={DASHBOARD_PATHS.donors}
            icon={<Icon as={Users} />}
            tone="warning"
          />
          <StatCard
            id="cardDonorRetention"
            label="Donor Retention"
            value={formatPercent(counts?.retentionYearToDate)}
            hint="Year To Date"
            facts={[{ label: 'Overall', value: formatPercent(counts?.retentionOverall) }]}
            icon={<Icon as={Percent} />}
            tone="danger"
          />
          <StatCard
            id="lnkEvents"
            label="Events"
            value={formatCount(counts?.eventsYearToDate)}
            hint="Year To Date"
            facts={[{ label: 'Overall', value: formatCount(counts?.eventsOverall) }]}
            to={DASHBOARD_PATHS.events}
            icon={<Icon as={CalendarDays} />}
            tone="info"
          />
          <StatCard
            id="cardUpcomingEvent"
            label="Upcoming Events"
            value={next ? next.eventName : 'No Upcoming Events'}
            muted={!next}
            facts={next ? [{ label: 'Goal', value: formatMoney(next.targetAmount) }, { label: 'Raised', value: formatMoney(next.raisedAmount) }] : undefined}
            icon={<Icon as={CalendarClock} />}
          />
        </Show>
      </Grid>
      <Grid cols="2-1">
        <Show when={!isLoading} fallback={<Skeleton height="lg" />}>
          <LineChartCard
            title={`Funds Raised In ${String(currentYear())}`}
            categories={months}
            series={series}
            formatValue={formatMoney}
            emptyTitle="No Funds Raised Yet"
          />
        </Show>
        <PrimaryCard id="cardTargetExceeded" title="Target Exceeded">
          <Show when={!isLoading} fallback={<Skeleton height="lg" />}>
            <Show when={(data?.targetExceeded.length ?? 0) > 0} fallback={<EmptyState compact title="No Events Exceeded Their Target" />}>
              <Stack gap={3}>
                {data?.targetExceeded.map((event) => (
                  <SecondaryCard key={event.eventId} id={`cardTargetExceeded${String(event.eventId)}`} title={event.eventName}>
                    <Stack gap={2}>
                      <ProgressBar label={`Goal ${formatMoney(event.targetAmount)}`} value={event.targetAmount} max={eventAmountScale(event)} tone="primary" />
                      <ProgressBar label={`Raised ${formatMoney(event.raisedAmount)}`} value={event.raisedAmount} max={eventAmountScale(event)} tone="success" />
                    </Stack>
                  </SecondaryCard>
                ))}
              </Stack>
            </Show>
          </Show>
        </PrimaryCard>
      </Grid>
      <PrimaryCard
        id="cardUpcomingEvents"
        title="Upcoming Events"
        actions={hasMoreRows(upcoming) ? <Button id="btnViewMoreUpcomingEvents" size="sm" variant="outline" onClick={() => { void navigate(DASHBOARD_PATHS.upcomingEvents) }}>View More</Button> : undefined}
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
      </PrimaryCard>
      <PrimaryCard
        id="cardTopDonors"
        title="Top Donors"
        actions={hasMoreRows(topDonors) ? <Button id="btnViewMoreTopDonors" size="sm" variant="outline" onClick={() => { void navigate(DASHBOARD_PATHS.topDonors) }}>View More</Button> : undefined}
      >
        <DataTable
          id="tblTopDonors"
          level="secondary"
          columns={donorColumns}
          data={firstRows(topDonors)}
          getRowId={(row) => String(row.donorId)}
          loading={isLoading || isFetching}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Donors Found"
        />
      </PrimaryCard>
      <AccessPermissionAlert daysLeft={counts?.licenceDaysLeft} />
    </Stack>
  )
  //#endregion
}

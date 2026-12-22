import { useMemo } from 'react'
import { CalendarClock, CalendarDays, DollarSign, Eye, Gift, Percent, Users } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { LineChartCard } from '@app/components/charts'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Show, Stack, MetricBar } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, ProgressBar, SecondaryCard, Skeleton } from '@app/components/ui'
import { Card, CardCell, CardGrid } from '@app/components/workspace'
import { currentYear, formatDate } from '@app/utilities/dateFormat'
import { formatCount, formatPercent } from '@app/utilities/format'
import { formatMoney } from '@app/utilities/money'
import { formatPhoneDisplay } from '@app/utilities/phoneFormat'
import { useAdminDashboard } from '../../hooks/useDashboard'
import type { DashboardEventAmount, DashboardTopDonor } from '../../types/Dashboard.types'
import { DASHBOARD_PATHS, chartMonths, eventAmountScale, firstRows, hasMoreRows, nextEventHint, orDash, toChartSeries, topDonorsTitle } from '../../utils/dashboardUtils'
import { AccessPermissionAlert } from './AccessPermissionAlert'
import { DashboardKpi } from './DashboardKpi'

interface AdminDashboardViewProps {
  pageTitle: string
}

/**
 * The Admin dashboard (role 2; legacy `admin-dashboard`) of the token's organisation, as a grid of cards like the Diocese dashboard: the count cards Funds Raised, Gifts Received,
 * Donors, Donor Retention, Events and the next upcoming event (name, start date, goal, raised); the chart "Funds Raised In {year}" beside Target Exceeded; the
 * upcoming events and the top donors (5 rows, "View More" when a sixth came back; the title names how many are shown, "Top 5 Donors"); and, once per
 * sign-in session, the access permission alert. Every figure is the token organisation's (the API reads it from the token).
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
    { id: 'phone', header: 'Phone Number', accessorFn: (row) => orDash(formatPhoneDisplay(row.phoneNumber)), meta: { nowrap: true } },
    { id: 'email', header: 'Email', accessorFn: (row) => orDash(row.email) },
    { id: 'gifts', header: 'Estimated Gifts Value', accessorFn: (row) => formatMoney(row.estimatedGiftsValue), meta: { align: 'right' } },
    { id: 'funds', header: 'Funds Raised', accessorFn: (row) => formatMoney(row.fundsRaised), meta: { align: 'right' } },
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <CardGrid>
        <Show when={funds && counts} fallback={<><CardCell span="4"><Skeleton height="lg" /></CardCell><CardCell span="4"><Skeleton height="lg" /></CardCell><CardCell span="4"><Skeleton height="lg" /></CardCell></>}>
          <CardCell span="12">
            <MetricBar>
              <DashboardKpi tone="success" id="cardFundsRaised" label="Funds Raised" value={formatMoney(funds?.yearToDateAmount)} hint="Year To Date" fact={{ label: 'Overall', value: formatMoney(funds?.overallAmount) }} icon={<Icon as={DollarSign} size="lg" />} />
              <DashboardKpi tone="secondary" id="cardGiftsReceived" label="Gifts Received" value={formatCount(funds?.giftQuantity)} hint="Gifts Count" fact={{ label: 'Estimated Amount', value: formatMoney(funds?.giftAmount) }} icon={<Icon as={Gift} size="lg" />} />
              <DashboardKpi tone="primary" id="lnkDonors" label="Donors" value={formatCount(counts?.donorsYearToDate)} hint="Year To Date" fact={{ label: 'Overall', value: formatCount(counts?.donorsOverall) }} to={DASHBOARD_PATHS.donors} icon={<Icon as={Users} size="lg" />} />
              <DashboardKpi tone="info" id="cardDonorRetention" label="Donor Retention" value={formatPercent(counts?.retentionYearToDate)} hint="Year To Date" fact={{ label: 'Overall', value: formatPercent(counts?.retentionOverall) }} icon={<Icon as={Percent} size="lg" />} />
              <DashboardKpi tone="primary" id="lnkEvents" label="Events" value={formatCount(counts?.eventsYearToDate)} hint="Year To Date" fact={{ label: 'Overall', value: formatCount(counts?.eventsOverall) }} to={DASHBOARD_PATHS.events} icon={<Icon as={CalendarDays} size="lg" />} />
              <DashboardKpi
                tone="warning"
                id="cardUpcomingEvent"
                label="Next Upcoming Event"
                value={next ? next.eventName : 'No Upcoming Events'}
                zero={!next}
                hint={next ? nextEventHint(next) : undefined}
                icon={<Icon as={CalendarClock} size="lg" />}
              />
            </MetricBar>
          </CardCell>
        </Show>
        {/* The chart and Target Exceeded fill the row, so the two cards are always the same height (owner request 2026-12-07). */}
        <CardCell span="7" stretch>
          <Show when={!isLoading} fallback={<Skeleton height="lg" />}>
            <LineChartCard
              title={`Funds Raised In ${String(currentYear())}`}
              categories={months}
              series={series}
              formatValue={formatMoney}
              emptyTitle="No Funds Raised Yet"
            />
          </Show>
        </CardCell>
        <CardCell span="5" stretch>
          <Card id="cardTargetExceeded" title="Target Exceeded">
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
          </Card>
        </CardCell>
        <CardCell span="12">
          <Card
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
          </Card>
        </CardCell>
        <CardCell span="12">
          <Card
            id="cardTopDonors"
            title={topDonorsTitle(firstRows(topDonors).length)}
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
          </Card>
        </CardCell>
      </CardGrid>
      <AccessPermissionAlert daysLeft={counts?.licenceDaysLeft} />
    </Stack>
  )
  //#endregion
}

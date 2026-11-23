import { useState } from 'react'
import { CalendarCheck, CalendarClock, CircleAlert, ClipboardCheck, RefreshCw, Ticket, Wallet } from 'lucide-react'
import { useSearchParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/form'
import { FilterBar, Grid, PageHeader, Row, Show, Stack, StatCard, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, EmptyState, Icon, PageSpinner, PrimaryCard, SecondaryCard } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { formatDate } from '@app/utilities/dateFormat'
import { formatAmount } from '@app/utilities/format'
import { intToText, joinFilled } from '@app/utilities/valueConvert'
import { useCompleteDashboardTask, useDashboard } from '../hooks/useDashboard'
import type { DashboardTask } from '../types/Dashboard.types'
import { CARD_PHASES, MONTH_OPTIONS, PERIOD, PERIOD_OPTIONS, cardsOfPhase, dashboardHeaderLine, dashboardPeriodText, financeRows, toDashboardFilter, toDashboardPeriod, yearOptions } from '../utils/dashboardUtils'
import { DashboardEventCardsSection } from './partials/DashboardEventCardsSection'
import { DashboardLink } from './partials/DashboardLink'

const PAGE_TITLE = 'Dashboard'

/**
 * The dashboard of the Event app (legacy `event-dashboard`): the events by phase, the attendees and bookings, the checklist tasks, the finance of the events per currency and the next
 * events of the signed-in user's parish. Every figure comes from one API call (`Dashboard/GetDashboard`); a parish without events shows zeros. The period filter sits in a
 * `FilterBar` under the page header and lives in the address (`?period=&year=&month=`), so a refresh or a shared link keeps the same view.
 */
export default function DashboardPage() {
  //#region Hooks
  const [searchParams, setSearchParams] = useSearchParams()
  const user = useSession((state) => state.user)
  const period = toDashboardPeriod(searchParams.get('period'), searchParams.get('year'), searchParams.get('month'))
  const dashboard = useDashboard(toDashboardFilter(period))
  const completeTask = useCompleteDashboardTask()
  //#endregion

  //#region States
  const [taskToComplete, setTaskToComplete] = useState<DashboardTask | null>(null)
  //#endregion

  //#region Functions
  const periodText = dashboardPeriodText(period)
  const isFiltered = period.period !== PERIOD.allTime
  const filterHint = period.period === PERIOD.custom && (period.year === '') !== (period.month === '') ? 'Select Both A Month And A Year.' : undefined
  const changePeriod = (next: { period?: string; year?: string; month?: string }) => {
    const merged = { period: period.period, year: period.year, month: period.month, ...next }
    setSearchParams(merged.period === PERIOD.allTime ? {} : merged.period === PERIOD.custom ? { period: merged.period, year: merged.year, month: merged.month } : { period: merged.period }, { replace: true })
  }
  //#endregion

  //#region Handlers
  const confirmComplete = () => {
    if (!taskToComplete) return
    completeTask.mutate({ eventId: taskToComplete.eventId, id: taskToComplete.id }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setTaskToComplete(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setTaskToComplete(null) },
    })
  }
  //#endregion

  //#region Render
  if (dashboard.isLoading) return <PageSpinner />
  if (dashboard.error || !dashboard.data) {
    return (
      <Stack gap={4}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(dashboard.error)}</Alert>
        <Row><Button id="btnRetryDashboard" variant="outline" startIcon={<Icon as={RefreshCw} />} loading={dashboard.isFetching} onClick={() => { void dashboard.refetch() }}>Retry</Button></Row>
      </Stack>
    )
  }

  const data = dashboard.data
  const finance = financeRows(data.revenue, data.income)

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Text id="txtDashboardWelcome" tone="muted">{dashboardHeaderLine(user?.name)}</Text>}
      />
      <FilterBar>
        <Select id="ddlDashboardPeriod" label="Period" placeholder="Select period" options={PERIOD_OPTIONS} value={period.period} onChange={(value) => { changePeriod({ period: value ?? PERIOD.allTime }) }} />
        <Show when={period.period === PERIOD.custom}>
          <Select id="ddlDashboardMonth" label="Month" placeholder="Select month" options={MONTH_OPTIONS} value={period.month} onChange={(value) => { changePeriod({ month: value ?? '' }) }} hint={filterHint} />
          <Select id="ddlDashboardYear" label="Year" placeholder="Select year" options={yearOptions()} value={period.year} onChange={(value) => { changePeriod({ year: value ?? '' }) }} hint={filterHint} />
        </Show>
      </FilterBar>
      <Show when={isFiltered}>
        <Row gap={2} align="center" wrap>
          <Text tone="muted" size="sm">Showing Events Starting In</Text>
          <Badge tone="primary">{periodText}</Badge>
          <Button id="btnClearDashboardFilter" variant="outline" size="sm" onClick={() => { changePeriod({ period: PERIOD.allTime }) }}>Clear All</Button>
        </Row>
      </Show>
      <Grid cols={4}>
        <DashboardLink id="lnkDashboardOngoingEvents" feature="/events" to="/events?tab=ongoing"><StatCard label="Ongoing Events" value={intToText(data.ongoingEvents)} hint={periodText} icon={<Icon as={CalendarCheck} />} tone="info" muted={data.ongoingEvents === 0} /></DashboardLink>
        <DashboardLink id="lnkDashboardUpcomingEvents" feature="/events" to="/events?tab=upcoming"><StatCard label="Upcoming Events" value={intToText(data.upcomingEvents)} hint={periodText} icon={<Icon as={CalendarClock} />} tone="warning" muted={data.upcomingEvents === 0} /></DashboardLink>
        <DashboardLink id="lnkDashboardConfirmedBookings" feature="/orders" to="/orders"><StatCard label="Confirmed Bookings" value={intToText(data.confirmedBookings)} hint={periodText} icon={<Icon as={Ticket} />} muted={data.confirmedBookings === 0} /></DashboardLink>
        <DashboardLink id="lnkDashboardOverdueTasks" feature="/checklist" to="/checklist"><StatCard label="Overdue Tasks" value={intToText(data.overdueTasks)} hint={periodText} icon={<Icon as={CircleAlert} />} tone={data.overdueTasks > 0 ? 'danger' : 'primary'} muted={data.overdueTasks === 0} /></DashboardLink>
      </Grid>
      <PrimaryCard id="sectionTasks" title="Needs Attention">
        {data.tasks.length === 0
          ? <EmptyState compact icon={<Icon as={ClipboardCheck} size="lg" />} title="No Pending Tasks" />
          : (
              <Stack gap={3}>
                {data.tasks.map((task) => (
                  <SecondaryCard key={task.id}>
                    <Row justify="between">
                      <Stack gap={1}>
                        <Text weight="semibold">{task.title}</Text>
                        <Text tone="muted">{joinFilled([task.eventName, task.dueDate === null ? '' : formatDate(task.dueDate)], ' - ')}</Text>
                        <Row gap={2}>
                          {task.isOverdue ? <Badge tone="danger">Overdue</Badge> : null}
                          {task.isImportant ? <Badge tone="warning">Important</Badge> : null}
                        </Row>
                      </Stack>
                      <Button id={`btnCompleteTask${String(task.id)}`} size="sm" variant="outline" loading={completeTask.isPending && completeTask.variables.id === task.id} onClick={() => { setTaskToComplete(task) }}>Complete</Button>
                    </Row>
                  </SecondaryCard>
                ))}
              </Stack>
            )}
      </PrimaryCard>
      <Grid cols={2}>
        <DashboardEventCardsSection
          id="sectionOngoingEvents"
          title="Ongoing Events"
          cards={cardsOfPhase(data.cards, CARD_PHASES.ongoing)}
          total={data.ongoingEvents}
          viewMoreTo="/events?tab=ongoing"
          emptyTitle="No Ongoing Events"
          emptyDescription="Events that have started and not ended appear here."
        />
        <DashboardEventCardsSection
          id="sectionUpcomingEvents"
          title="Upcoming Events"
          cards={cardsOfPhase(data.cards, CARD_PHASES.upcoming)}
          total={data.upcomingEvents}
          viewMoreTo="/events?tab=upcoming"
          emptyTitle="No Upcoming Events"
          emptyDescription="Events that have not started appear here."
        />
      </Grid>
      <PrimaryCard id="sectionFinance" title={`Finance · ${periodText}`}>
        {finance.length === 0
          ? <EmptyState compact icon={<Icon as={Wallet} size="lg" />} title="No Income Yet" description="Confirmed bookings, donations and cash sponsorships appear here by currency." />
          : (
              <Grid cols={2}>
                {finance.map((row) => (
                  <SecondaryCard key={row.currencyCode}>
                    <Stack gap={1}>
                      <Row justify="between"><Text weight="semibold">{`Total (${row.currencyCode})`}</Text><Text weight="semibold">{formatAmount(row.total)}</Text></Row>
                      <Row justify="between"><Text tone="muted">Bookings</Text><Text>{formatAmount(row.bookings)}</Text></Row>
                      <Row justify="between"><Text tone="muted">Donations</Text><Text>{formatAmount(row.donations)}</Text></Row>
                      <Row justify="between"><Text tone="muted">Sponsorships</Text><Text>{formatAmount(row.sponsorships)}</Text></Row>
                    </Stack>
                  </SecondaryCard>
                ))}
              </Grid>
            )}
      </PrimaryCard>
      <Grid cols={3}>
        <DashboardLink id="lnkDashboardTotalEvents" feature="/events" to="/events?tab=all"><StatCard label="Total Events" value={intToText(data.totalEvents)} muted={data.totalEvents === 0} /></DashboardLink>
        <DashboardLink id="lnkDashboardPastEvents" feature="/events" to="/events?tab=past"><StatCard label="Past Events" value={intToText(data.pastEvents)} muted={data.pastEvents === 0} /></DashboardLink>
        <DashboardLink id="lnkDashboardAttendees" feature="/attendees" to="/attendees"><StatCard label="Attendees" value={intToText(data.totalAttendees)} muted={data.totalAttendees === 0} /></DashboardLink>
        <DashboardLink id="lnkDashboardPendingBookings" feature="/orders" to="/orders"><StatCard label="Awaiting Payment" value={intToText(data.pendingBookings)} muted={data.pendingBookings === 0} /></DashboardLink>
        <DashboardLink id="lnkDashboardSpeakers" feature="/speakers" to="/speakers"><StatCard label="Speakers" value={intToText(data.totalSpeakers)} muted={data.totalSpeakers === 0} /></DashboardLink>
        <DashboardLink id="lnkDashboardSponsors" feature="/sponsors" to="/sponsors"><StatCard label="Sponsors" value={intToText(data.totalSponsors)} muted={data.totalSponsors === 0} /></DashboardLink>
      </Grid>
      <ConfirmDialog
        id="dlgCompleteTask"
        open={taskToComplete !== null}
        title="Complete Task"
        message={taskToComplete ? `${taskToComplete.title} Will Be Marked As Completed.` : ''}
        confirmLabel="Complete"
        loading={completeTask.isPending}
        onConfirm={confirmComplete}
        onCancel={() => { setTaskToComplete(null) }}
      />
    </Stack>
  )
  //#endregion
}

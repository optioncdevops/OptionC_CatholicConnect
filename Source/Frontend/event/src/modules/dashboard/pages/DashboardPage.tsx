import { useState } from 'react'
import { CalendarCheck, CalendarClock, CalendarDays, CalendarX, CircleAlert, ClipboardCheck, ClipboardList, Mic, RefreshCw, Ticket, Users, Wallet, Handshake } from 'lucide-react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/form'
import { FilterAction, FilterBar, Grid, PageHeader, Row, Show, Stack, StatCard, Text, WelcomeBanner } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, EmptyState, Icon, PageSpinner, PrimaryCard, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { formatAmount } from '@app/utilities/format'
import { intToText, joinFilled } from '@app/utilities/valueConvert'
import { useCompleteDashboardTask, useDashboard } from '../hooks/useDashboard'
import type { DashboardTask } from '../types/Dashboard.types'
import { CARD_PHASES, MONTH_OPTIONS, cardsOfPhase, dashboardPeriodText, toDashboardFilter, yearOptions } from '../utils/dashboardUtils'
import { DashboardEventCardsSection } from './partials/DashboardEventCardsSection'
import { DashboardLink } from './partials/DashboardLink'

const PAGE_TITLE = 'Dashboard'

/**
 * The dashboard of the Event app (legacy `event-dashboard`): the events by phase, the attendees and bookings, the checklist tasks, the revenue of the Confirmed bookings
 * per currency and the next events of the signed-in user's parish. Every figure comes from one API call (`Dashboard/GetDashboard`); a parish without events shows zeros.
 */
export default function DashboardPage() {
  //#region Hooks
  const [year, setYear] = useState('')
  const [month, setMonth] = useState('')
  const dashboard = useDashboard(toDashboardFilter(year, month))
  const completeTask = useCompleteDashboardTask()
  //#endregion

  //#region States
  const [taskToComplete, setTaskToComplete] = useState<DashboardTask | null>(null)
  //#endregion

  //#region Functions
  const filterHint = (year === '') !== (month === '') ? 'Select Both A Month And A Year To Filter.' : undefined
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

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <WelcomeBanner description="Here's what's happening with your events." />
      <PrimaryCard id="sectionDashboardFilter">
        <FilterBar>
          <Select id="ddlDashboardMonth" label="Month" placeholder="All months" options={MONTH_OPTIONS} value={month} onChange={(value) => { setMonth(value ?? '') }} hint={filterHint} />
          <Select id="ddlDashboardYear" label="Year" placeholder="All years" options={yearOptions()} value={year} onChange={(value) => { setYear(value ?? '') }} hint={filterHint} />
          <FilterAction>
            <Text tone="muted">Showing:</Text>
            <Text weight="semibold">{dashboardPeriodText(year, month)}</Text>
            <Show when={year !== '' || month !== ''}>
              <Button id="btnClearDashboardFilter" variant="outline" size="sm" onClick={() => { setMonth(''); setYear('') }}>Show All Time</Button>
            </Show>
          </FilterAction>
        </FilterBar>
      </PrimaryCard>
      <Grid cols={4}>
        <DashboardLink id="lnkDashboardTotalEvents" feature="/events" to="/events?tab=all"><StatCard label="Total Events" value={intToText(data.totalEvents)} icon={<Icon as={CalendarDays} />} /></DashboardLink>
        <DashboardLink id="lnkDashboardOngoingEvents" feature="/events" to="/events?tab=ongoing"><StatCard label="Ongoing Events" value={intToText(data.ongoingEvents)} icon={<Icon as={CalendarCheck} />} tone="info" /></DashboardLink>
        <DashboardLink id="lnkDashboardUpcomingEvents" feature="/events" to="/events?tab=upcoming"><StatCard label="Upcoming Events" value={intToText(data.upcomingEvents)} icon={<Icon as={CalendarClock} />} tone="warning" /></DashboardLink>
        <DashboardLink id="lnkDashboardPastEvents" feature="/events" to="/events?tab=past"><StatCard label="Past Events" value={intToText(data.pastEvents)} icon={<Icon as={CalendarX} />} /></DashboardLink>
      </Grid>
      <Grid cols={3}>
        <DashboardLink id="lnkDashboardAttendees" feature="/attendees" to="/attendees"><StatCard label="Attendees" value={intToText(data.totalAttendees)} icon={<Icon as={Users} />} /></DashboardLink>
        <DashboardLink id="lnkDashboardConfirmedBookings" feature="/orders" to="/orders"><StatCard label="Confirmed Bookings" value={intToText(data.confirmedBookings)} icon={<Icon as={Ticket} />} tone="info" /></DashboardLink>
        <DashboardLink id="lnkDashboardPendingBookings" feature="/orders" to="/orders"><StatCard label="Bookings Awaiting Payment" value={intToText(data.pendingBookings)} icon={<Icon as={Wallet} />} tone="warning" /></DashboardLink>
      </Grid>
      <Grid cols={4}>
        <DashboardLink id="lnkDashboardPendingTasks" feature="/checklist" to="/checklist"><StatCard label="Pending Checklist Tasks" value={intToText(data.pendingTasks)} icon={<Icon as={ClipboardList} />} /></DashboardLink>
        <DashboardLink id="lnkDashboardOverdueTasks" feature="/checklist" to="/checklist"><StatCard label="Overdue Checklist Tasks" value={intToText(data.overdueTasks)} icon={<Icon as={CircleAlert} />} tone="danger" /></DashboardLink>
        <DashboardLink id="lnkDashboardSpeakers" feature="/speakers" to="/speakers"><StatCard label="Speakers" value={intToText(data.totalSpeakers)} icon={<Icon as={Mic} />} /></DashboardLink>
        <DashboardLink id="lnkDashboardSponsors" feature="/sponsors" to="/sponsors"><StatCard label="Sponsors" value={intToText(data.totalSponsors)} icon={<Icon as={Handshake} />} /></DashboardLink>
      </Grid>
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
      <Grid cols={2}>
        <PrimaryCard id="sectionRevenue" title="Revenue">
          {data.revenue.length === 0
            ? <EmptyState icon={<Icon as={Wallet} size="lg" />} title="No Revenue Yet" description="Confirmed bookings appear here by currency." />
            : (
                <Stack gap={3}>
                  {data.revenue.map((row) => (
                    <SecondaryCard key={row.currencyCode}>
                      <Row justify="between">
                        <Text weight="semibold">{row.currencyCode}</Text>
                        <Text>{formatAmount(row.amount)}</Text>
                      </Row>
                    </SecondaryCard>
                  ))}
                </Stack>
              )}
        </PrimaryCard>
        <PrimaryCard id="sectionIncome" title="Donations And Sponsorships">
          {data.income.length === 0
            ? <EmptyState icon={<Icon as={Handshake} size="lg" />} title="No Income Yet" description="Donations and cash sponsorships appear here by currency." />
            : (
                <Stack gap={3}>
                  {data.income.map((row) => (
                    <SecondaryCard key={row.currencyCode}>
                      <Stack gap={1}>
                        <Text weight="semibold">{row.currencyCode}</Text>
                        <Row justify="between"><Text tone="muted">Donations</Text><Text>{formatAmount(row.donationAmount)}</Text></Row>
                        <Row justify="between"><Text tone="muted">Cash Sponsorships</Text><Text>{formatAmount(row.sponsorAmount)}</Text></Row>
                      </Stack>
                    </SecondaryCard>
                  ))}
                </Stack>
              )}
        </PrimaryCard>
      </Grid>
      <Grid cols={1}>
        <PrimaryCard id="sectionTasks" title="Tasks To Do">
          {data.tasks.length === 0
            ? <EmptyState icon={<Icon as={ClipboardCheck} size="lg" />} title="No Pending Tasks" description="The most urgent checklist tasks appear here, overdue first." />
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

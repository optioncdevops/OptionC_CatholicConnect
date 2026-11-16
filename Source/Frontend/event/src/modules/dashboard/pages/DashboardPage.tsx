import { CalendarCheck, CalendarClock, CalendarDays, CalendarX, CircleAlert, ClipboardList, Ticket, Users, Wallet } from 'lucide-react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, PageHeader, Row, Stack, StatCard, Text, WelcomeBanner } from '@app/components/layout'
import { Alert, EmptyState, Icon, PageSpinner, PrimaryCard, SecondaryCard } from '@app/components/ui'
import { formatDateTime } from '@app/utilities/dateFormat'
import { formatAmount } from '@app/utilities/format'
import { intToText, joinFilled } from '@app/utilities/valueConvert'
import { useDashboard } from '../hooks/useDashboard'

const PAGE_TITLE = 'Dashboard'

/**
 * The dashboard of the Event app (legacy `event-dashboard`): the events by phase, the attendees and bookings, the checklist tasks, the revenue of the Confirmed bookings
 * per currency and the next events of the signed-in user's parish. Every figure comes from one API call (`Dashboard/GetDashboard`); a parish without events shows zeros.
 */
export default function DashboardPage() {
  //#region Hooks
  const dashboard = useDashboard()
  //#endregion

  //#region Render
  if (dashboard.isLoading) return <PageSpinner />
  if (dashboard.error || !dashboard.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(dashboard.error)}</Alert>

  const data = dashboard.data

  return (
    <Stack gap={6}>
      <WelcomeBanner description="Here's what's happening with your events." />
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Grid cols={4}>
        <StatCard label="Total Events" value={intToText(data.totalEvents)} icon={<Icon as={CalendarDays} />} />
        <StatCard label="Ongoing Events" value={intToText(data.ongoingEvents)} icon={<Icon as={CalendarCheck} />} tone="info" />
        <StatCard label="Upcoming Events" value={intToText(data.upcomingEvents)} icon={<Icon as={CalendarClock} />} tone="warning" />
        <StatCard label="Past Events" value={intToText(data.pastEvents)} icon={<Icon as={CalendarX} />} />
      </Grid>
      <Grid cols={3}>
        <StatCard label="Attendees" value={intToText(data.totalAttendees)} icon={<Icon as={Users} />} />
        <StatCard label="Confirmed Bookings" value={intToText(data.confirmedBookings)} icon={<Icon as={Ticket} />} tone="info" />
        <StatCard label="Bookings Awaiting Payment" value={intToText(data.pendingBookings)} icon={<Icon as={Wallet} />} tone="warning" />
      </Grid>
      <Grid cols={2}>
        <StatCard label="Pending Checklist Tasks" value={intToText(data.pendingTasks)} icon={<Icon as={ClipboardList} />} />
        <StatCard label="Overdue Checklist Tasks" value={intToText(data.overdueTasks)} icon={<Icon as={CircleAlert} />} tone="danger" />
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
        <PrimaryCard id="sectionNextEvents" title="Next Events">
          {data.nextEvents.length === 0
            ? <EmptyState icon={<Icon as={CalendarClock} size="lg" />} title="No Upcoming Events" description="Events that have not ended appear here." />
            : (
                <Stack gap={3}>
                  {data.nextEvents.map((event) => (
                    <SecondaryCard key={event.id}>
                      <Stack gap={1}>
                        <Text weight="semibold">{event.name}</Text>
                        <Text tone="muted">{joinFilled([formatDateTime(event.startsAt), event.locationName], ' - ')}</Text>
                        <Text tone="muted">{joinFilled([intToText(event.attendeeCount), 'Attendees'], ' ')}</Text>
                      </Stack>
                    </SecondaryCard>
                  ))}
                </Stack>
              )}
        </PrimaryCard>
      </Grid>
    </Stack>
  )
  //#endregion
}

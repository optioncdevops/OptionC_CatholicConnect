import { CalendarDays, CircleAlert, Clock, Plus, Ticket, UsersRound, Wallet } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { Button, Icon } from '@app/components/ui'
import { CardCell, KpiCard } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { intToText } from '@app/utilities/valueConvert'
import type { DashboardData, DashboardFinanceRow } from '../../types/Dashboard.types'
import { financeKpi } from '../../utils/dashboardUtils'
import { DashboardCardLink } from './DashboardCardLink'

export interface DashboardKpiRowProps {
  data: DashboardData
  finance: readonly DashboardFinanceRow[]
}

/** The six headline figures as cards of one size (the Diocese count-card pattern): the figure and one icon, View All on the left and, for events, Add on the right. Cells for the card grid of the page. */
export function DashboardKpiRow({ data, finance }: DashboardKpiRowProps) {
  //#region Hooks
  const navigate = useNavigate()
  const events = useFeatureAccess('/events')
  const orders = useFeatureAccess('/orders')
  const attendees = useFeatureAccess('/attendees')
  const checklist = useFeatureAccess('/checklist')
  //#endregion

  //#region Render
  const money = financeKpi(finance)
  return (
    <>
      <CardCell span="4" stretch>
        <KpiCard
          id="crdDashboardTotalEvents"
          tone="primary"
          label="Total Events"
          value={intToText(data.totalEvents)}
          zero={data.totalEvents === 0}
          icon={<Icon as={CalendarDays} size="lg" />}
          actions={events.canRead || events.canWrite ? (
            <>
              <DashboardCardLink id="lnkDashboardTotalEvents" feature="/events" to="/events?tab=all" description="View all events" outline>View All</DashboardCardLink>
              {events.canWrite ? <Button id="btnDashboardAddEvent" variant="outline" size="xs" startIcon={<Icon as={Plus} size="sm" />} aria-label="Add event" onClick={() => { void navigate('/events/new') }}>Add</Button> : null}
            </>
          ) : undefined}
        />
      </CardCell>
      <CardCell span="4" stretch>
        <KpiCard tone="info" id="crdDashboardBookings" label="Confirmed Bookings" value={intToText(data.confirmedBookings)} zero={data.confirmedBookings === 0} icon={<Icon as={Ticket} size="lg" />} actions={orders.canRead ? <DashboardCardLink id="lnkDashboardConfirmedBookings" feature="/orders" to="/orders" description="View all orders" outline>View All</DashboardCardLink> : undefined} />
      </CardCell>
      <CardCell span="4" stretch>
        <KpiCard tone="secondary" id="crdDashboardAttendees" label="Total Attendees" value={intToText(data.totalAttendees)} zero={data.totalAttendees === 0} icon={<Icon as={UsersRound} size="lg" />} actions={attendees.canRead ? <DashboardCardLink id="lnkDashboardAttendees" feature="/attendees" to="/attendees" description="View all attendees" outline>View All</DashboardCardLink> : undefined} />
      </CardCell>
      <CardCell span="4" stretch>
        <KpiCard tone="success" id="crdDashboardFinance" label="Total Finance" value={money.value} zero={finance.length === 0} icon={<Icon as={Wallet} size="lg" />} />
      </CardCell>
      <CardCell span="4" stretch>
        <KpiCard tone="warning" id="crdDashboardAwaitingPayment" label="Awaiting Payment" value={intToText(data.pendingBookings)} zero={data.pendingBookings === 0} icon={<Icon as={Clock} size="lg" />} actions={orders.canRead ? <DashboardCardLink id="lnkDashboardPendingBookings" feature="/orders" to="/orders" description="View bookings awaiting payment" outline>View All</DashboardCardLink> : undefined} />
      </CardCell>
      <CardCell span="4" stretch>
        <KpiCard tone="danger" id="crdDashboardOverdueTasks" label="Overdue Tasks" value={intToText(data.overdueTasks)} zero={data.overdueTasks === 0} icon={<Icon as={CircleAlert} size="lg" />} actions={checklist.canRead ? <DashboardCardLink id="lnkDashboardOverdueTasks" feature="/checklist" to="/checklist" description="View the checklist" outline>View All</DashboardCardLink> : undefined} />
      </CardCell>
    </>
  )
  //#endregion
}

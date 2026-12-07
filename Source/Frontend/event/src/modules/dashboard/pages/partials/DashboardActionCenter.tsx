import { CircleCheck } from '@app/components/icons/fontAwesome'
import { Divider, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, EmptyState, Icon, Tooltip } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText, joinFilled } from '@app/utilities/valueConvert'
import type { DashboardData, DashboardTask } from '../../types/Dashboard.types'
import { DashboardCardLink } from './DashboardCardLink'
import { DashboardLink } from './DashboardLink'

export interface DashboardActionCenterProps {
  data: DashboardData
  /** Id of the task whose Complete call is running (its button shows the loader). */
  completingId?: number
  onComplete: (task: DashboardTask) => void
}

/** How many pending tasks the Action Center lists (the rest are behind the Checklist link). */
const TASKS_SHOWN = 4

/** The Action Center card: what needs the organiser now. The counts of overdue tasks, pending tasks and bookings awaiting payment link to their pages, and the pending tasks can be completed here. */
export function DashboardActionCenter({ data, completingId, onComplete }: DashboardActionCenterProps) {
  //#region Render
  const nothingToDo = (!data.access.tasks || (data.overdueTasks === 0 && data.pendingTasks === 0 && data.tasks.length === 0)) && (!data.access.orders || data.pendingBookings === 0)
  const counts = [
    { id: 'lnkActionOverdueTasks', feature: '/checklist', to: '/checklist', label: 'Overdue Tasks', hint: 'Open checklist tasks past their due date, for events that have not ended.', value: data.overdueTasks, danger: true, allowed: data.access.tasks },
    { id: 'lnkActionPendingTasks', feature: '/checklist', to: '/checklist', label: 'Pending Tasks', hint: 'Open checklist tasks of events that have not ended; the same events as Event Readiness.', value: data.pendingTasks, danger: false, allowed: data.access.tasks },
    { id: 'lnkActionAwaitingPayment', feature: '/orders', to: '/orders', label: 'Awaiting Payments', hint: 'Orders with status pending, waiting for payment.', value: data.pendingBookings, danger: false, allowed: data.access.orders },
  ].filter((item) => item.allowed)
  return (
    <Card
      id="crdDashboardActionCenter"
      title="Action Center"
      description="What needs attention now"
      footer={(
        <>
          <DashboardCardLink id="lnkDashboardActionChecklist" feature="/checklist" to="/checklist" description="View the checklist">Checklist</DashboardCardLink>
          <DashboardCardLink id="lnkDashboardActionOrders" feature="/orders" to="/orders" description="View the orders">Orders</DashboardCardLink>
        </>
      )}
    >
      {nothingToDo
        ? <EmptyState compact icon={<Icon as={CircleCheck} size="lg" />} title="You Are All Caught Up" description="No task or payment needs action." />
        : (
            <Stack gap={3}>
              {counts.map((item) => (
                <DashboardLink key={item.id} id={item.id} feature={item.feature} to={item.to}>
                  <Row justify="between">
                    <Tooltip text={item.hint}><Text>{item.label}</Text></Tooltip>
                    <Badge tone={item.danger && item.value > 0 ? 'danger' : 'neutral'}>{intToText(item.value)}</Badge>
                  </Row>
                </DashboardLink>
              ))}
              <Show when={data.tasks.length > 0}>
                <Divider />
                {data.tasks.slice(0, TASKS_SHOWN).map((task) => (
                  <Row key={task.id} justify="between" gap={3} wrap>
                    <Stack gap={0}>
                      <Text weight="semibold" size="sm">{task.title}</Text>
                      <Text tone="muted" size="sm">{joinFilled([task.eventName, task.dueDate === null ? '' : formatDate(task.dueDate)], ' - ')}</Text>
                      <Row gap={2}>
                        {task.isOverdue ? <Badge tone="danger">Overdue</Badge> : null}
                        {task.isImportant ? <Badge tone="warning">Important</Badge> : null}
                      </Row>
                    </Stack>
                    <Button id={`btnCompleteTask${String(task.id)}`} size="sm" variant="outline" loading={completingId === task.id} onClick={() => { onComplete(task) }}>Complete</Button>
                  </Row>
                ))}
              </Show>
            </Stack>
          )}
    </Card>
  )
  //#endregion
}

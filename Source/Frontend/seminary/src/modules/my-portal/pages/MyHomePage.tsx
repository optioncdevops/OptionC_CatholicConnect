import { useNavigate } from 'react-router-dom'
import { ArrowRight, Bell, CalendarDays, House, ListTodo } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, IdentityCard, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, EmptyState, Icon, PrimaryCard, Skeleton, TertiaryCard } from '@app/components/ui'
import { formatDate, formatDateTimeMedium } from '@app/utilities/dateFormat'
import { useMyHomeData } from '../hooks/useMyPortal'

const PAGE_TITLE = 'My Home'

/** The seminarian's home: who he is in formation, what he has to do next, his latest notifications and the dates ahead. */
export default function MyHomePage() {
  //#region Hooks
  const navigate = useNavigate()
  const { data, isLoading, error } = useMyHomeData()
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={isLoading}>
        <Skeleton height="lg" />
      </Show>
      {data ? (
        <>
          <IdentityCard
            id="cardMyHomeGreeting"
            title={`Welcome, ${data.name}`}
            subtitle={data.seminary}
            icon={<Icon as={House} size="lg" />}
            facts={[{ label: 'Stage', value: data.stage }, { label: 'Year Level', value: data.yearLevel }, { label: 'Formator', value: data.formator }, { label: 'Sponsor', value: data.sponsor }]}
          />
          <PrimaryCard id="cardMyTasks" title="My Tasks" actions={<Icon as={ListTodo} />}>
            <Show when={data.tasks.length > 0} fallback={<EmptyState compact title="Nothing To Do" description="You are up to date." />}>
              <Stack gap={2}>
                {data.tasks.map((task) => (
                  <TertiaryCard key={task.key} id={`cardTask${task.key}`}>
                    <Row justify="between" gap={3} wrap>
                      <Stack gap={0}>
                        <Text weight="semibold">{task.title}</Text>
                        <Text size="xs" tone="muted">{task.detail}</Text>
                        <Show when={task.dueDate}>
                          <Text size="xs" tone={task.overdue ? 'danger' : 'muted'} weight={task.overdue ? 'semibold' : 'normal'}>Due {formatDate(task.dueDate)}{task.overdue ? ' · Overdue' : ''}</Text>
                        </Show>
                      </Stack>
                      <Button
                        id={`btnOpenTask${task.key}`}
                        size="sm"
                        endIcon={<Icon as={ArrowRight} />}
                        onClick={() => { void navigate(task.to, { state: task.evaluationId ? { id: task.evaluationId } : undefined }) }}
                      >
                        Open
                      </Button>
                    </Row>
                  </TertiaryCard>
                ))}
              </Stack>
            </Show>
          </PrimaryCard>
          <Grid cols={2}>
            <PrimaryCard id="cardMyNotifications" title="Recent Notifications" actions={<Icon as={Bell} />}>
              <Show when={data.notifications.length > 0} fallback={<EmptyState compact title="No Notifications" />}>
                <Stack gap={3}>
                  {data.notifications.map((item) => (
                    <Stack key={item.id} gap={0}>
                      <Row gap={2}>
                        <Text weight={item.read ? 'normal' : 'semibold'}>{item.text}</Text>
                        <Show when={!item.read}><Badge tone="primary">New</Badge></Show>
                      </Row>
                      <Text size="xs" tone="muted">{formatDateTimeMedium(item.at)}</Text>
                    </Stack>
                  ))}
                </Stack>
              </Show>
            </PrimaryCard>
            <PrimaryCard id="cardMyDates" title="Upcoming Dates" actions={<Icon as={CalendarDays} />}>
              <Show when={data.dates.length > 0} fallback={<EmptyState compact title="No Dates Ahead" />}>
                <Stack gap={2}>
                  {data.dates.map((item) => (
                    <Row key={item.key} justify="between" gap={3}>
                      <Text>{item.title}</Text>
                      <Badge tone="info">{formatDate(item.date)}</Badge>
                    </Row>
                  ))}
                </Stack>
              </Show>
            </PrimaryCard>
          </Grid>
        </>
      ) : null}
    </Stack>
  )
  //#endregion
}

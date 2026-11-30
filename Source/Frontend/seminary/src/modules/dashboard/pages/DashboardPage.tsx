import { useMemo } from 'react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { BookMarked, Briefcase, ClipboardCheck, ExternalLink, GraduationCap, Layers, ListChecks } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { BarChartCard } from '@app/components/charts'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Grid, PageHeader, Row, Show, Stack, StatCard, Text } from '@app/components/layout'
import { Alert, Badge, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText, toPascalCase } from '@app/utilities/valueConvert'
import { useDashboard } from '../hooks/useDashboard'
import type { DashboardCard, DashboardTask } from '../types/Dashboard.types'
import { TASK_TONE } from '../utils/dashboardUtils'

const PAGE_TITLE = 'Dashboard'

/** The icon of each work card. */
const CARD_ICON: Record<string, typeof ListChecks> = {
  courses: GraduationCap, grades: GraduationCap, review: ClipboardCheck, due: ClipboardCheck, release: ClipboardCheck, internships: Briefcase, petitions: BookMarked,
}

/**
 * The Dashboard of the staff (Admin, Formator, Faculty): seminarians by stage, the work waiting, a chart by year level and My Tasks. Each role sees its own
 * scope: the Admin the whole seminary, a Formator his assigned seminarians, a Faculty member his courses and votes. An Admin without Formation Decisions
 * gets no formation-decision task.
 */
export default function DashboardPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { data, isLoading, error } = useDashboard()
  //#endregion

  //#region Functions
  const renderCard = (card: DashboardCard, icon: typeof ListChecks) => (
    <StatCard key={card.key} id={`lnkStat${toPascalCase(card.key)}`} label={card.label} value={intToText(card.value)} hint={card.hint} to={card.to} tone={card.tone} muted={card.value === 0} icon={<Icon as={icon} size="md" />} />
  )
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DashboardTask>[]>(() => [
    { id: 'task', header: 'Task', accessorKey: 'task' },
    { id: 'seminarian', header: 'Seminarian', accessorKey: 'seminarian' },
    { id: 'type', header: 'Type', accessorKey: 'type', cell: ({ row }) => <Badge tone={TASK_TONE[row.original.type]}>{row.original.type}</Badge> },
    {
      id: 'dueDate',
      header: 'Due Date',
      accessorKey: 'dueDate',
      cell: ({ row }) => (
        <Row gap={2}>
          <Text tone={row.original.overdue ? 'danger' : 'default'} weight={row.original.overdue ? 'semibold' : 'normal'}>{formatDate(row.original.dueDate)}</Text>
          <Show when={row.original.overdue}><Badge tone="danger" dot>Overdue</Badge></Show>
        </Row>
      ),
    },
    { id: 'status', header: 'Status', accessorKey: 'status', cell: ({ row }) => <Badge tone={row.original.status === 'Open' ? 'neutral' : 'info'} dot>{row.original.status}</Badge> },
    actionsColumn<DashboardTask>((task) => [
      { key: 'open', id: 'menuItemOpenTask', label: 'Open', icon: <Icon as={ExternalLink} />, onSelect: () => { void navigate(task.to) } },
    ], (task) => task.task),
  ], [navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={data ? <Badge tone="primary">{data.scope}</Badge> : undefined} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={data?.banner}>
        <Alert tone="warning" title="Evaluations Missing">{data?.banner}</Alert>
      </Show>
      <Show when={isLoading}>
        <Grid cols="kpi">
          <Skeleton height="lg" />
          <Skeleton height="lg" />
          <Skeleton height="lg" />
          <Skeleton height="lg" />
          <Skeleton height="lg" />
        </Grid>
      </Show>
      <Show when={(data?.stageCards.length ?? 0) > 0}>
        <Grid cols="kpi">{data?.stageCards.map((card) => renderCard(card, Layers))}</Grid>
      </Show>
      <Grid cols="kpi">{data?.workCards.map((card) => renderCard(card, CARD_ICON[card.key] ?? ListChecks))}</Grid>
      <BarChartCard title="Seminarians By Stage And Year Level" description="Seminarians in formation (active or on leave) by year level." data={data?.chart ?? []} emptyTitle="No Seminarians" />
      <PrimaryCard id="cardMyTasks" title="My Tasks" description="Overdue tasks come first and are marked red." flush>
        <DataTable
          id="tblMyTasks"
          columns={columns}
          data={data?.tasks ?? []}
          getRowId={(task) => String(task.id)}
          loading={isLoading}
          searchable={false}
          columnMenu={false}
          embedded
          onRowClick={(task) => { void navigate(task.to) }}
          emptyTitle="No Tasks"
          emptyDescription="Nothing is waiting for you."
        />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}

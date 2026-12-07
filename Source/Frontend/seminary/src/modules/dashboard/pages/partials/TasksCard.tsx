import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, EmptyState, PrimaryCard, TextLink } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText, toPascalCase } from '@app/utilities/valueConvert'
import type { DashboardTask, DashboardTaskCount } from '../../types/Dashboard.types'
import type { TaskKindInfo } from '../../utils/dashboardUtils'

/** My Tasks: per task kind the count and the first rows, each kind linking to its page. Only the kinds whose page is in the person's menu are passed in. */
export function TasksCard({ kinds, counts, tasks }: { kinds: readonly TaskKindInfo[]; counts: DashboardTaskCount[]; tasks: DashboardTask[] }) {
  //#region Functions
  const totalOf = (kind: number) => counts.find((c) => c.kind === kind)?.total ?? 0
  const open = kinds.filter((k) => totalOf(k.kind) > 0)
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="cardMyTasks" title="My Tasks">
      <Show when={open.length > 0} fallback={<EmptyState compact title="Nothing To Do" description="No task is waiting." />}>
        <Stack gap={4}>
          {open.map((k) => (
            <Stack key={k.kind} gap={1}>
              <Row gap={2} justify="between">
                <TextLink id={`lnkTask${toPascalCase(k.title)}`} to={k.to}>{k.title}</TextLink>
                <Badge tone="warning">{intToText(totalOf(k.kind))}</Badge>
              </Row>
              {tasks.filter((t) => t.kind === k.kind).map((t) => (
                <Row key={t.recordId} gap={2} justify="between">
                  <Text>{t.detail ? `${t.label} - ${t.detail}` : t.label}</Text>
                  <Text tone="muted">{formatDate(t.dueDate)}</Text>
                </Row>
              ))}
            </Stack>
          ))}
        </Stack>
      </Show>
    </PrimaryCard>
  )
  //#endregion
}

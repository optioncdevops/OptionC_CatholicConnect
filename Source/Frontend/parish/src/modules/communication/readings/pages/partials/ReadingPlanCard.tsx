import { useState } from 'react'
import { CalendarCheck } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { CommonCheckbox } from '@app/components/formControls'
import { Show, Stack, Text } from '@app/components/layout'
import { Alert, Icon, ProgressBar, Skeleton, TertiaryCard } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { intToText } from '@app/utilities/valueConvert'
import { useCheckPlanItem, useReadingPlan } from '../../hooks/useReadings'
import { READING_NO_PLAN_TEXT, planItemLabel } from '../../utils/readingUtils'

interface ReadingPlanCardProps {
  pageTitle: string
  canWrite: boolean
}

/** The Reading Plan card: "N of M read", the plan title and description and one checkbox per passage (toggled on the server, then the plan is loaded again). */
export function ReadingPlanCard({ pageTitle, canWrite }: ReadingPlanCardProps) {
  //#region Hooks
  const plan = useReadingPlan()
  const check = useCheckPlanItem()
  //#endregion

  //#region States
  const [toggling, setToggling] = useState<number>()
  //#endregion

  //#region Handlers
  const toggle = (planId: number, position: number) => {
    setToggling(position)
    check.mutate({ id: planId, position }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToggling(undefined) },
      onError: (e) => { notify.failure(pageTitle, e); setToggling(undefined) },
    })
  }
  //#endregion

  //#region Render
  const data = plan.data
  const hasPlan = !!data && data.id > 0
  return (
    <Card id="cardReadingPlan" title="Reading Plan" icon={<Icon as={CalendarCheck} />} header="band">
      <Stack gap={4}>
        <Show when={plan.error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(plan.error)}</Alert>
        </Show>
        <Show when={plan.isLoading}>
          <Skeleton height="lg" />
        </Show>
        <Show when={!plan.isLoading && !plan.error && !hasPlan}>
          <Text id="txtNoReadingPlan" tone="muted">{READING_NO_PLAN_TEXT}</Text>
        </Show>
        <Show when={hasPlan}>
          <Stack gap={3}>
            <Text id="txtReadingPlanProgress" size="xs" tone="muted">{`${intToText(data?.readCount)} of ${intToText(data?.totalCount)} read`}</Text>
            <ProgressBar value={data?.readCount ?? 0} max={Math.max(data?.totalCount ?? 0, 1)} />
            <Stack gap={1}>
              <Text id="txtReadingPlanTitle" weight="semibold">{data?.title}</Text>
              <Show when={data?.description !== ''}>
                <Text id="txtReadingPlanDescription" tone="muted">{data?.description}</Text>
              </Show>
            </Stack>
            <TertiaryCard id="cardReadingPlanItems">
              <Stack gap={2}>
                {(data?.items ?? []).map((item) => (
                  <CommonCheckbox
                    key={item.position}
                    name={`chkReadingPlanItem${intToText(item.position)}`}
                    label={planItemLabel(item.reference, item.title)}
                    checked={item.isRead}
                    disabled={!canWrite || toggling === item.position}
                    onCheckedChange={() => { toggle(data?.id ?? 0, item.position) }}
                  />
                ))}
              </Stack>
            </TertiaryCard>
          </Stack>
        </Show>
      </Stack>
    </Card>
  )
  //#endregion
}

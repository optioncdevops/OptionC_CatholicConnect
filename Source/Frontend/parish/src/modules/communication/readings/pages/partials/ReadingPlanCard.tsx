import { useEffect, useState } from 'react'
import { CalendarCheck } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { CommonCheckbox } from '@app/components/formControls'
import { HoverArea, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, ProgressBar, Skeleton, TertiaryCard } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { intToText } from '@app/utilities/valueConvert'
import { useCheckPlanItem, useReadingPlan } from '../../hooks/useReadings'
import { READING_NO_PLAN_TEXT, READING_PLAN_ROTATE_MS, planItemLabel } from '../../utils/readingUtils'

interface ReadingPlanCardProps {
  pageTitle: string
  canWrite: boolean
}

/**
 * The Reading Plan card: "N of M read", the plan title and description and one checkbox per passage (toggled on the server, then the plans are loaded again). When more than one plan runs
 * today the card shows them one after the other, each for a few seconds, with one numbered button per plan. The card stays on its plan while the pointer or the keyboard focus is inside it
 * (the member is reading or ticking), and turns on again a few seconds after both have left; a click on a button also starts the count again.
 */
export function ReadingPlanCard({ pageTitle, canWrite }: ReadingPlanCardProps) {
  //#region Hooks
  const plans = useReadingPlan()
  const check = useCheckPlanItem()
  //#endregion

  //#region States
  const [toggling, setToggling] = useState<number>()
  const [shown, setShown] = useState(0)
  const [touched, setTouched] = useState(0)
  const [held, setHeld] = useState(false)
  //#endregion

  //#region Effects
  const planCount = plans.data?.length ?? 0
  useEffect(() => {
    if (planCount < 2 || held) return undefined
    const timer = window.setTimeout(() => { setShown((index) => (index + 1) % planCount) }, READING_PLAN_ROTATE_MS)
    return () => { window.clearTimeout(timer) }
  }, [shown, touched, planCount, held])
  //#endregion

  //#region Handlers
  const toggle = (planId: number, position: number) => {
    setTouched((count) => count + 1)
    setToggling(position)
    check.mutate({ id: planId, position }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToggling(undefined) },
      onError: (e) => { notify.failure(pageTitle, e); setToggling(undefined) },
    })
  }
  const choose = (index: number) => {
    setTouched((count) => count + 1)
    setShown(index)
  }
  //#endregion

  //#region Render
  const list = plans.data ?? []
  const data = list[shown < list.length ? shown : 0]
  const hasPlan = !!data
  return (
    <HoverArea id="areaReadingPlan" onHoverChange={setHeld}>
    <Card
      id="cardReadingPlan"
      title="Reading Plan"
      icon={<Icon as={CalendarCheck} />}
      header="band"
      actions={hasPlan ? <Text id="txtReadingPlanProgress" size="xs" tone="muted">{`${intToText(data.readCount)} of ${intToText(data.totalCount)} read`}</Text> : undefined}
    >
      <Stack gap={4}>
        <Show when={plans.error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(plans.error)}</Alert>
        </Show>
        <Show when={plans.isLoading}>
          <Skeleton height="lg" />
        </Show>
        <Show when={!plans.isLoading && !plans.error && !hasPlan}>
          <Text id="txtNoReadingPlan" tone="muted">{READING_NO_PLAN_TEXT}</Text>
        </Show>
        <Show when={hasPlan}>
          <Stack gap={3}>
            <Show when={list.length > 1}>
              <Row gap={2} align="center" wrap>
                <Text id="txtReadingPlanCount" size="xs" tone="muted">{`Plan ${intToText(shown + 1)} Of ${intToText(list.length)}`}</Text>
                {list.map((plan, index) => (
                  <Button
                    key={plan.id}
                    id={`btnReadingPlan${intToText(plan.id)}`}
                    size="sm"
                    variant={index === shown ? 'primary' : 'outline'}
                    aria-label={`Show ${plan.title}`}
                    aria-pressed={index === shown}
                    onClick={() => { choose(index) }}
                  >
                    {intToText(index + 1)}
                  </Button>
                ))}
              </Row>
            </Show>
            <Text id="txtReadingPlanTitle" tone="muted">
              <Text as="span" weight="semibold">{data?.title}</Text>
              <Show when={data?.description !== ''}>{` — ${data?.description ?? ''}`}</Show>
            </Text>
            <ProgressBar value={data?.readCount ?? 0} max={Math.max(data?.totalCount ?? 0, 1)} />
            <TertiaryCard id="cardReadingPlanItems">
              <Stack gap={2}>
                {(data?.items ?? []).map((item) => (
                  <CommonCheckbox
                    key={`${intToText(data?.id)}-${intToText(item.position)}`}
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
    </HoverArea>
  )
  //#endregion
}

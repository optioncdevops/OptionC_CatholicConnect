import { useState } from 'react'
import { ArrowLeft, ChevronRight, Cross } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { CommonCheckbox } from '@app/components/formControls'
import { PillButton, PillGroup, SplitGrid } from '@app/components/prayer'
import { Alert, Badge, Button, EmptyState, Icon, RosaryBeads, Skeleton, TertiaryCard } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { intToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useRosary } from '../../hooks/useRosary'
import { ROSARY_SET_CHIPS, ROSARY_WEEKDAY_NOTE, buildRosarySteps, isRepeatedStep, mysteriesOfSet, todayRosarySet } from '../../utils/rosaryUtils'
import { RosaryGatheringsCard } from './RosaryGatheringsCard'

interface RosarySectionProps {
  pageTitle: string
}

/**
 * The Rosary section:
 * left column shows the interactive Rosary beads & guided prayer with the 4 mystery set choices in the header;
 * right column shows the 5 mysteries of the selected set and Pray With The Parish gatherings.
 */
export function RosarySection({ pageTitle }: RosarySectionProps) {
  //#region Hooks
  const rosary = useRosary()
  //#endregion

  //#region States
  const today = todayRosarySet()
  const [chosenSet, setChosenSet] = useState<number>()
  const [stepIndex, setStepIndex] = useState(0)
  const [abbreviate, setAbbreviate] = useState(false)
  //#endregion

  //#region Handlers
  const chooseSet = (setNo: number) => {
    setChosenSet(setNo)
    setStepIndex(0)
  }
  //#endregion

  //#region Render
  const setNo = chosenSet ?? today
  const activeChip = ROSARY_SET_CHIPS.find((chip) => chip.setNo === setNo)
  const steps = buildRosarySteps(rosary.data, setNo)
  const mysteries = mysteriesOfSet(rosary.data, setNo)
  const index = Math.min(stepIndex, Math.max(steps.length - 1, 0))
  const step = steps[index]
  const shortened = abbreviate && isRepeatedStep(steps, index)
  const hasGuide = !!step
  // The mystery of the decade being prayed is marked in the list (bead keys of a decade start with `decade` and its number); the opening and closing prayers mark none.
  const prayedDecade = toPositiveInt(/^decade(\d)/.exec(step?.key ?? '')?.[1]) ?? 0

  const jumpToKey = (key: string) => {
    const target = steps.findIndex((s) => s.key === key)
    if (target >= 0) setStepIndex(target)
  }

  const setSelector = (
    <PillGroup>
      {ROSARY_SET_CHIPS.map((chip) => (
        <PillButton key={chip.id} id={chip.id} pressed={chip.setNo === setNo} onClick={() => { chooseSet(chip.setNo) }}>
          {chip.setNo === today ? `${chip.label} · Today` : chip.label}
        </PillButton>
      ))}
    </PillGroup>
  )

  const prayerCard = (
      <Card
        id="cardRosary"
        title="Pray The Rosary"
        icon={<Icon as={Cross} />}
        header="band"
        actions={setSelector}
      >
        <Stack gap={4}>
          <Show when={rosary.error}>
            <Alert tone="danger" title={pageTitle}>{errorMessage(rosary.error)}</Alert>
          </Show>
          <Show when={rosary.isLoading}>
            <Skeleton height="lg" />
          </Show>
          <Show when={!rosary.isLoading && !rosary.error && !hasGuide}>
            <EmptyState title="No Rosary Yet" description="The Rosary prayers are not available." icon={<Icon as={Cross} />} />
          </Show>
          <Show when={hasGuide}>
            <Grid cols={2} gap={4}>
              <RosaryBeads activeKey={step?.key} onSelectKey={jumpToKey} />
              <Stack gap={3}>
                <Row justify="between" align="center" gap={2}>
                  <Text id="txtRosaryCaption" size="xs" weight="semibold" tone="muted">{step?.caption}</Text>
                  <Text id="txtRosaryProgress" size="xs" tone="muted">{`${intToText(index + 1)} of ${intToText(steps.length)}`}</Text>
                </Row>
                <Text id="txtRosaryStepTitle" size="lg" weight="semibold">{step?.title}</Text>
                <Row gap={2} wrap>
                  <Button id="btnRosaryBack" size="sm" variant="outline" startIcon={<Icon as={ArrowLeft} />} disabled={index === 0} onClick={() => { setStepIndex(Math.max(index - 1, 0)) }}>Back</Button>
                  <Button id="btnRosaryNext" size="sm" variant="primary" endIcon={<Icon as={ChevronRight} />} disabled={index >= steps.length - 1} onClick={() => { setStepIndex(Math.min(index + 1, steps.length - 1)) }}>Next Bead</Button>
                </Row>
                <Show when={!shortened}>
                  <Text id="txtRosaryStepText">{step?.text}</Text>
                </Show>
                {(step?.more ?? []).filter((extra) => !(abbreviate && extra.repeated)).map((extra) => (
                  <Stack key={extra.title} gap={1}>
                    <Text size="lg" weight="semibold">{extra.title}</Text>
                    <Text>{extra.text}</Text>
                  </Stack>
                ))}
                <CommonCheckbox name="chkRosaryAbbreviate" label="Abbreviate Repeated Prayers After The First" checked={abbreviate} onCheckedChange={setAbbreviate} />
              </Stack>
            </Grid>
          </Show>
        </Stack>
      </Card>
  )

  const sideCards = (
      <>
        <Card
          id="cardRosaryMysteries"
          title={`The ${activeChip?.label ?? ''} Mysteries`}
          icon={<Icon as={Cross} />}
          header="band"
        >
          <Show when={mysteries.length === 0 && !rosary.isLoading}>
            <Text size="sm" tone="muted">No mysteries available for this set.</Text>
          </Show>
          <Stack gap={2}>
            {mysteries.map((mystery) => (
              <TertiaryCard key={`${intToText(mystery.setNo)}-${intToText(mystery.position)}`} id={`cardRosaryMystery${intToText(mystery.position)}`} highlighted={mystery.position === prayedDecade}>
                <Row gap={3} align="start">
                  <Badge tone="primary">{intToText(mystery.position)}</Badge>
                  <Stack gap={0}>
                    <Text weight="semibold">{mystery.title}</Text>
                    <Text size="xs" tone="muted">{`Fruit: ${mystery.fruit}`}</Text>
                  </Stack>
                </Row>
              </TertiaryCard>
            ))}
          </Stack>
        </Card>
        <RosaryGatheringsCard pageTitle={pageTitle} />
      </>
  )

  return (
    <Stack gap={3}>
      <Text id="txtRosaryWeekdayNote" size="sm" tone="muted">{ROSARY_WEEKDAY_NOTE}</Text>
      <SplitGrid main={prayerCard} side={sideCards} />
    </Stack>
  )
  //#endregion
}

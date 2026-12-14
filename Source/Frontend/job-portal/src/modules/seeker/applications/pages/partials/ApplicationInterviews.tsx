import { useMemo } from 'react'
import { CalendarClock, Check } from '@app/components/icons/fontAwesome'
import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon, SecondaryCard, TertiaryCard } from '@app/components/ui'
import { idToText } from '@app/utilities/valueConvert'
import type { SeekerInterview, SeekerInterviewView } from '../../types/Application.types'
import { interviewStatusName, interviewStatusTone, toSeekerInterviewView } from '../../utils/applicationUtils'
import { HIRING_HINTS } from '../../validators/Application.validator'

export interface ApplicationInterviewsProps {
  interviews: SeekerInterview[]
  onAccept: (interview: SeekerInterviewView) => void
  onAskAnotherTime: (interview: SeekerInterviewView) => void
}

/**
 * The interviews the employer proposed (PHASE.md JP5 D5-9, F7): the start in the interview's zone and in the seeker's own, the length, mode, place or link
 * and the notes; Accept and Ask For Another Time while the API allows an answer (`canAnswer`: Proposed and not started).
 */
export function ApplicationInterviews({ interviews, onAccept, onAskAnotherTime }: ApplicationInterviewsProps) {
  //#region Functions
  const views = useMemo(() => interviews.map(toSeekerInterviewView), [interviews])
  //#endregion

  //#region Render
  return (
    <SecondaryCard id="cardApplicationInterviews" title="Interviews">
      <Stack gap={3}>
        <Show when={views.length === 0}>
          <Text tone="muted">{HIRING_HINTS.noInterviews}</Text>
        </Show>
        {views.map((view) => (
          <TertiaryCard
            key={view.id}
            id={`cardInterview${idToText(view.id)}`}
            title={view.title}
            actions={<Badge tone={interviewStatusTone(view.status)} dot>{interviewStatusName(view.status)}</Badge>}
            footer={
              <Show when={view.canAnswer}>
                <Row gap={2} wrap>
                  <Button id={`btnAcceptInterview${idToText(view.id)}`} variant="primary" startIcon={<Icon as={Check} />} onClick={() => { onAccept(view) }}>Accept</Button>
                  <Button id={`btnAskAnotherTime${idToText(view.id)}`} variant="outline" startIcon={<Icon as={CalendarClock} />} onClick={() => { onAskAnotherTime(view) }}>Ask For Another Time</Button>
                </Row>
              </Show>
            }
          >
            <Grid cols={3}>
              {view.facts.map((fact) => <Fact key={fact.key} id={`txtInterview${idToText(view.id)}${fact.key}`} label={fact.label} value={fact.value} multiline />)}
            </Grid>
          </TertiaryCard>
        ))}
      </Stack>
    </SecondaryCard>
  )
  //#endregion
}

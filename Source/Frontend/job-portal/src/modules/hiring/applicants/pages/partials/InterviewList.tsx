import { useMemo } from 'react'
import { Ban, CalendarPlus } from '@app/components/icons/fontAwesome'
import { Fact, Grid, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon, SecondaryCard, TertiaryCard } from '@app/components/ui'
import { idToText } from '@app/utilities/valueConvert'
import type { ApplicantInterview, InterviewView } from '../../types/Applicant.types'
import { interviewStatusName, interviewStatusTone, toInterviewView } from '../../utils/applicantUtils'
import { HIRING_HINTS } from '../../validators/Applicant.validator'

export interface InterviewListProps {
  interviews: ApplicantInterview[]
  /** Propose Interview is offered (Shortlisted and none waiting for an answer; the API decides). */
  canPropose: boolean
  onPropose: () => void
  onCancel: (interview: InterviewView) => void
}

/**
 * The interviews of an application (PHASE.md JP5 D5-9), newest first as the API sends them: the start in the interview's zone and in the viewer's, the
 * length, mode, place or link, the notes and the status; Cancel on a Proposed or Accepted one that has not started, and Propose Interview.
 */
export function InterviewList({ interviews, canPropose, onPropose, onCancel }: InterviewListProps) {
  //#region Functions
  const views = useMemo(() => interviews.map(toInterviewView), [interviews])
  //#endregion

  //#region Render
  return (
    <SecondaryCard
      id="cardApplicantInterviews"
      title="Interviews"
      actions={
        <Show when={canPropose}>
          <Button id="btnProposeInterview" variant="primary" startIcon={<Icon as={CalendarPlus} />} onClick={onPropose}>Propose Interview</Button>
        </Show>
      }
    >
      <Stack gap={3}>
        <Show when={views.length === 0}>
          <Text tone="muted">{HIRING_HINTS.proposeOnlyShortlisted}</Text>
        </Show>
        {views.map((view) => (
          <TertiaryCard
            key={view.id}
            id={`cardInterview${idToText(view.id)}`}
            title={view.title}
            actions={<Badge tone={interviewStatusTone(view.status)} dot>{interviewStatusName(view.status)}</Badge>}
            footer={
              <Show when={view.canCancel}>
                <Button id={`btnCancelInterview${idToText(view.id)}`} variant="outline" startIcon={<Icon as={Ban} />} onClick={() => { onCancel(view) }}>Cancel Interview</Button>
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

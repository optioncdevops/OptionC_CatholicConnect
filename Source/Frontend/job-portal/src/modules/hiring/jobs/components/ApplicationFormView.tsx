import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, PrimaryCard, SecondaryCard, TertiaryCard } from '@app/components/ui'
import { toPascalCase } from '@app/utilities/valueConvert'
import type { FormQuestion } from '../types/Job.types'
import { toQuestionViews } from '../utils/jobUtils'

export interface ApplicationFormViewProps {
  /** The prefix of the ids (`jobDetails`, `jobPreview`), so the view can sit on two pages without clashing ids. */
  idPrefix: string
  questions: readonly FormQuestion[]
  /** The form is locked (an application arrived): a badge says so. */
  locked?: boolean
  /** `primary` on a page (the default); `secondary` inside a card of the page (the Preview step). */
  level?: 'primary' | 'secondary'
}

/**
 * The application form of a job as the poster reads it: the questions in order with their kind, Required or Optional, help text and options, the answers
 * that screen out marked (a seeker never sees that mark). Used by Job Details and the Preview step of the job form.
 */
export function ApplicationFormView({ idPrefix, questions, locked = false, level = 'primary' }: ApplicationFormViewProps) {
  //#region Render
  const prefix = toPascalCase(idPrefix)
  const SectionCard = level === 'primary' ? PrimaryCard : SecondaryCard
  const QuestionCard = level === 'primary' ? SecondaryCard : TertiaryCard
  const views = toQuestionViews(questions)
  return (
    <SectionCard id={`card${prefix}ApplicationForm`} title="Application Form" actions={locked ? <Badge tone="warning">Locked</Badge> : undefined}>
      <Show when={views.length > 0} fallback={<Text id={`txt${prefix}NoQuestions`} tone="muted">No questions. Seekers send only the résumé and the cover letter.</Text>}>
        <Stack gap={3}>
          {views.map((view) => (
            <QuestionCard
              key={view.key}
              id={`card${prefix}Question${view.number}`}
              title={`${view.number}. ${view.text}`}
              actions={
                <Row gap={2}>
                  <Badge tone="primary">{view.kindName}</Badge>
                  <Badge tone={view.isRequired ? 'info' : 'neutral'}>{view.isRequired ? 'Required' : 'Optional'}</Badge>
                </Row>
              }
            >
              <Stack gap={2}>
                <Show when={view.helpText}>
                  <Text id={`txt${prefix}Question${view.number}HelpText`} tone="muted" breakWords>{view.helpText}</Text>
                </Show>
                <Show when={view.options.length > 0}>
                  <Row gap={2} wrap>
                    {view.options.map((option) => (
                      <Badge key={option.key} tone={option.isScreenOut ? 'danger' : 'neutral'} dot={option.isScreenOut}>
                        {option.isScreenOut ? `${option.text} (Screen Out)` : option.text}
                      </Badge>
                    ))}
                  </Row>
                </Show>
              </Stack>
            </QuestionCard>
          ))}
        </Stack>
      </Show>
    </SectionCard>
  )
  //#endregion
}

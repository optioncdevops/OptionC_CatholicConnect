import { useState } from 'react'
import { ChevronDown, ChevronUp } from 'lucide-react'
import { Show, Stack, Text } from '@app/components/layout'
import { Button, PrimaryCard, Icon, ProgressBar } from '@app/components/ui'
import { idToText } from '@app/utilities/valueConvert'
import type { SurveyReportQuestion } from '../../types/Survey.types'
import { isChoiceType, optionCountLabel, responseCountText } from '../../utils/surveyUtils'
import { TextAnswersTable } from './TextAnswersTable'

export interface QuestionResultCardProps {
  /** The title of the page: the title of the error alert of the answers table (rule F-11). */
  pageTitle: string
  surveyId: number
  question: SurveyReportQuestion
  /** The responses of the survey: the most one option can have. */
  responseCount: number
  /** The event filter of a default survey: the id as text, or `null` for every event. */
  eventFilter: string | null
}

/**
 * The results of one question: a bar per option with its count for a choice question (the share of the responses), and for a text question
 * a button that shows its answers, paged on the server.
 */
export function QuestionResultCard({ pageTitle, surveyId, question, responseCount, eventFilter }: QuestionResultCardProps) {
  //#region States
  const [showAnswers, setShowAnswers] = useState(false)
  //#endregion

  //#region Functions
  const isChoice = isChoiceType(idToText(question.questionType))
  //#endregion

  //#region Render
  return (
    <PrimaryCard title={question.text} description={`${String(question.answerCount)} Of ${responseCountText(responseCount)} Answered This Question`}>
      <Show when={isChoice}>
        <Stack gap={3}>
          {question.options.map((option) => (
            <ProgressBar key={option.id} label={optionCountLabel(option)} value={option.count} max={Math.max(responseCount, 1)} showValue />
          ))}
          <Show when={question.options.length === 0}>
            <Text tone="muted">This Question Has No Options.</Text>
          </Show>
        </Stack>
      </Show>
      <Show when={!isChoice}>
        <Stack gap={3}>
          <Button
            id={`btnToggleAnswers${String(question.id)}`}
            variant="outline"
            size="sm"
            startIcon={<Icon as={showAnswers ? ChevronUp : ChevronDown} />}
            onClick={() => { setShowAnswers((current) => !current) }}
          >
            {showAnswers ? 'Hide Answers' : 'Show Answers'}
          </Button>
          <Show when={showAnswers}>
            <TextAnswersTable pageTitle={pageTitle} surveyId={surveyId} questionId={question.id} eventFilter={eventFilter} />
          </Show>
        </Stack>
      </Show>
    </PrimaryCard>
  )
  //#endregion
}

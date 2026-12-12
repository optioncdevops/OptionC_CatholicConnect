import { Heading, Stack } from '@app/components/layout'
import { ArrowRight } from '@app/components/icons/fontAwesome'
import { Icon, RowButton } from '@app/components/ui'

export interface AIChatFollowUpsProps {
  /** The message the questions belong to (it makes the ids of the rows unique). */
  messageKey: string
  /** The suggested questions, at most three, in the chat language. */
  questions: readonly string[]
  /** The composer is off (a send is running, the limit is reached): the rows show but cannot be used. */
  disabled: boolean
  /** Sends the question as the person's next message (the ordinary send, with every check of one). */
  onAsk: (question: string) => void
}

/** The questions the assistant suggests after its last answer: a heading and one row for each, with an arrow; a click sends the question like a typed message. Nothing is drawn when there are none. */
export function AIChatFollowUps({ messageKey, questions, disabled, onAsk }: AIChatFollowUpsProps) {
  //#region Render
  if (questions.length === 0) return null
  return (
    <Stack gap={2} as="section" aria-label="Suggested Follow-Up Questions">
      <Heading level={4}>Suggested Follow-Up Questions</Heading>
      {questions.map((question, index) => (
        <RowButton key={question} id={`btnAIFollowUp${messageKey}${String(index + 1)}`} icon={<Icon as={ArrowRight} size="sm" />} label={question} wrap disabled={disabled} onClick={() => { onAsk(question) }} />
      ))}
    </Stack>
  )
  //#endregion
}

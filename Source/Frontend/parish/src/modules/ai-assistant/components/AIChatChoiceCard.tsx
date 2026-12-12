import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, RowButton, TertiaryCard } from '@app/components/ui'
import type { AIChoiceSet } from '../types/AIAssistant.types'
import { AI_CHOICE_RECOMMENDED } from '../utils/aiAssistantUtils'

export interface AIChatChoiceCardProps {
  /** The message the choice belongs to (it makes the ids of the options unique). */
  messageKey: string
  choices: AIChoiceSet
  /** False once a later message exists, a send is running or the composer is off: the options show but cannot be picked. */
  active: boolean
  /** Sends the label of the chosen option as the person's next message (the ordinary send, with every check of one). */
  onChoose: (label: string) => void
}

/**
 * The choice the assistant offers instead of a plain question: two to four options, each a button with a one-line description and, for the recommended one, a Recommended badge. Picking one only types the answer, so
 * it is an ordinary message; nothing is saved by it. An old choice (a later message exists) is read only. Plain text only.
 */
export function AIChatChoiceCard({ messageKey, choices, active, onChoose }: AIChatChoiceCardProps) {
  //#region Render
  return (
    <TertiaryCard id={`cardAIChoice${messageKey}`} title="Choose An Option">
      <Stack gap={3}>
        {choices.options.map((option, index) => (
          <Stack key={option.label} gap={1}>
            <RowButton id={`btnAIChoice${messageKey}${String(index + 1)}`} label={option.label} wrap disabled={!active} onClick={() => { onChoose(option.label) }} />
            <Row gap={2}>
              <Show when={option.recommended}><Badge tone="success" dot>{AI_CHOICE_RECOMMENDED}</Badge></Show>
              <Show when={option.description}><Text size="xs" tone="muted">{option.description}</Text></Show>
            </Row>
          </Stack>
        ))}
      </Stack>
    </TertiaryCard>
  )
  //#endregion
}

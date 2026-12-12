import { Heading, Row, Stack } from '@app/components/layout'
import { Icon, IconBadge, RowButton } from '@app/components/ui'
import { toPascalCase } from '@app/utilities/valueConvert'
import { AI_PROMPT_CATEGORIES } from '../utils/aiAssistantPrompts'

export interface AIChatPromptsProps {
  /** The composer is off (a send is running, the limit is reached or the assistant is not available): a prompt cannot send. */
  disabled: boolean
  /** Sends the chosen question at once. */
  onPick: (question: string) => void
}

/** The Prompts tab: every suggested question of the portal under the heading of its group; a click sends it. */
export function AIChatPrompts({ disabled, onPick }: AIChatPromptsProps) {
  //#region Render
  return (
    <Stack gap={6}>
      {AI_PROMPT_CATEGORIES.map((category) => (
        <Stack key={category.key} gap={2} as="section" aria-label={category.title}>
          <Row gap={2}>
            <IconBadge icon={<Icon as={category.icon} size="sm" />} tone={category.tone} size="sm" />
            <Heading level={3}>{category.title}</Heading>
          </Row>
          {category.prompts.map((prompt) => (
            <RowButton key={prompt} id={`btnAIPrompt${toPascalCase(category.key)}${toPascalCase(prompt)}`} label={prompt} wrap disabled={disabled} onClick={() => { onPick(prompt) }} />
          ))}
        </Stack>
      ))}
    </Stack>
  )
  //#endregion
}

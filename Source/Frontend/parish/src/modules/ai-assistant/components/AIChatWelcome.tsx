import { ArrowRight, Sparkles } from '@app/components/icons/fontAwesome'
import { Grid, Heading, Row, Show, Stack } from '@app/components/layout'
import { Button, CenterIntro, Icon, IconBadge, PromptCard } from '@app/components/ui'
import { toPascalCase } from '@app/utilities/valueConvert'
import type { AIChatConversationSummary } from '../types/AIAssistant.types'
import { AI_PROMPT_CATEGORIES } from '../utils/aiAssistantPrompts'
import { AI_CHAT_PAGING } from '../validators/AIAssistant.validator'
import { AIChatConversationRow } from './AIChatConversationRow'

const QUESTION = 'How can I help you today?'
const DEFAULT_LINE = 'Ask questions, find information and get help with Catholic Connect.'

export interface AIChatWelcomeProps {
  /** The first name of the signed-in person; nothing when it is not known (the greeting is then just "Hello!"). */
  firstName?: string
  /** The assistant's greeting set by the staff; shown instead of the standard line when it is not empty. */
  greeting: string
  /** The latest conversations, newest first; the view shows the first few. */
  conversations: readonly AIChatConversationSummary[]
  /** The composer is off (a send is running, the limit is reached or the assistant is not available): a card cannot send. */
  disabled: boolean
  /** Sends the question of a card at once. */
  onPick: (question: string) => void
  /** The open conversation (its row is highlighted); none on a new chat. */
  currentId?: number
  /** The conversation whose star is being saved, if any. */
  favoriteBusyId?: number
  onOpenConversation: (id: number) => void
  onToggleFavorite: (conversation: AIChatConversationSummary) => void
  onRename: (conversation: AIChatConversationSummary) => void
  onRemove: (conversation: AIChatConversationSummary) => void
  onViewPrompts: () => void
  onViewHistory: () => void
}

/** The view of an empty conversation: a greeting, a card for each group of suggested questions (a click sends the first one), and the latest conversations. */
export function AIChatWelcome({ firstName, greeting, conversations, disabled, onPick, currentId, favoriteBusyId, onOpenConversation, onToggleFavorite, onRename, onRemove, onViewPrompts, onViewHistory }: AIChatWelcomeProps) {
  //#region Render
  const recent = conversations.slice(0, AI_CHAT_PAGING.recentCount)
  return (
    <Stack gap={6}>
      <CenterIntro
        icon={<IconBadge icon={<Icon as={Sparkles} size="lg" />} size="xl" variant="gradient" shape="circle" />}
        title={firstName ? `Hello, ${firstName}!` : 'Hello!'}
        subtitle={QUESTION}
        description={greeting || DEFAULT_LINE}
      />

      <Stack gap={3}>
        <Row justify="between">
          <Heading level={3}>Try Asking...</Heading>
          <Button id="btnViewAllAIPrompts" size="xs" variant="ghost" endIcon={<Icon as={ArrowRight} size="xs" />} onClick={onViewPrompts}>View All Prompts</Button>
        </Row>
        <Grid cols={2} gap={3}>
          {AI_PROMPT_CATEGORIES.map((category) => (
            <PromptCard
              key={category.key}
              id={`btnAIPrompt${toPascalCase(category.key)}`}
              icon={<Icon as={category.icon} size="md" />}
              tone={category.tone}
              title={category.title}
              description={category.description}
              disabled={disabled}
              onClick={() => { onPick(category.prompts[0]) }}
            />
          ))}
        </Grid>
      </Stack>

      <Show when={recent.length > 0}>
        <Stack gap={3}>
          <Row justify="between">
            <Heading level={3}>Recent Conversations</Heading>
            <Button id="btnViewAIChatHistory" size="xs" variant="ghost" endIcon={<Icon as={ArrowRight} size="xs" />} onClick={onViewHistory}>View History</Button>
          </Row>
          {recent.map((conversation) => (
            <AIChatConversationRow
              key={conversation.id}
              conversation={conversation}
              current={conversation.id === currentId}
              favoriteBusy={favoriteBusyId === conversation.id}
              onOpen={onOpenConversation}
              onToggleFavorite={onToggleFavorite}
              onRename={onRename}
              onRemove={onRemove}
            />
          ))}
        </Stack>
      </Show>
    </Stack>
  )
  //#endregion
}

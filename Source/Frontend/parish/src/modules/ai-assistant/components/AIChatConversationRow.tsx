import { MessageSquareText, Pencil, Star, StarOutline, Trash2 } from '@app/components/icons/fontAwesome'
import { Row, Stack, Text } from '@app/components/layout'
import { Icon, IconBadge, IconButton, TertiaryCard } from '@app/components/ui'
import { formatUtcRelativeTime } from '@app/utilities/dateFormat'
import type { AIChatConversationSummary } from '../types/AIAssistant.types'
import { AI_CHAT_UNTITLED, aiChatConversationMeta } from '../utils/aiAssistantUtils'

export interface AIChatConversationRowProps {
  conversation: AIChatConversationSummary
  /** The conversation that is open (its row is highlighted). */
  current: boolean
  /** The star of this conversation is being saved: its button is off meanwhile. */
  favoriteBusy: boolean
  onOpen: (id: number) => void
  onToggleFavorite: (conversation: AIChatConversationSummary) => void
  onRename: (conversation: AIChatConversationSummary) => void
  onRemove: (conversation: AIChatConversationSummary) => void
}

/**
 * One conversation of the history: its title (with a small filled star when it is a favorite), how long ago it was used and how many messages it holds, and four icon buttons with tooltips and names: Open,
 * Favorite (a filled star when on; it toggles), Rename and Remove. The buttons wrap under the title on a narrow panel and every one can be reached with the keyboard.
 */
export function AIChatConversationRow({ conversation, current, favoriteBusy, onOpen, onToggleFavorite, onRename, onRemove }: AIChatConversationRowProps) {
  //#region Render
  const key = String(conversation.id)
  const title = conversation.title || AI_CHAT_UNTITLED
  return (
    <TertiaryCard id={`cardAIChat${key}`} highlighted={current}>
      <Row justify="between" gap={2} wrap>
        <Stack gap={1}>
          <Row gap={2}>
            {conversation.isFavorite ? <IconBadge icon={<Icon as={Star} size="xs" />} tone="warning" size="sm" shape="circle" /> : null}
            <Text as="p" weight="semibold" breakWords>{title}</Text>
          </Row>
          <Text size="xs" tone="muted">{aiChatConversationMeta(formatUtcRelativeTime(conversation.lastMessageAt), conversation.messageCount)}</Text>
        </Stack>
        <Row gap={1}>
          <IconButton id={`btnOpenAIChat${key}`} label="Open" size="sm" tone="primary" icon={<Icon as={MessageSquareText} size="sm" />} onClick={() => { onOpen(conversation.id) }} />
          <IconButton
            id={`btnFavoriteAIChat${key}`}
            label={conversation.isFavorite ? 'Remove From Favorites' : 'Add To Favorites'}
            size="sm"
            tone={conversation.isFavorite ? 'warning' : 'neutral'}
            aria-pressed={conversation.isFavorite}
            disabled={favoriteBusy}
            icon={<Icon as={conversation.isFavorite ? Star : StarOutline} size="sm" />}
            onClick={() => { onToggleFavorite(conversation) }}
          />
          <IconButton id={`btnRenameAIChat${key}`} label="Rename" size="sm" icon={<Icon as={Pencil} size="sm" />} onClick={() => { onRename(conversation) }} />
          <IconButton id={`btnRemoveAIChat${key}`} label="Remove" size="sm" tone="danger" icon={<Icon as={Trash2} size="sm" />} onClick={() => { onRemove(conversation) }} />
        </Row>
      </Row>
    </TertiaryCard>
  )
  //#endregion
}

import { Show, Stack } from '@app/components/layout'
import { Alert, Button, EmptyState, PageSpinner, TertiaryCard } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import type { AIChatConversationSummary } from '../types/AIAssistant.types'
import { AI_CHAT_UNTITLED } from '../utils/aiAssistantUtils'

const EMPTY_TITLE = 'No Conversations Yet'
const EMPTY_HINT = 'Your past chats will be listed here.'

export interface AIChatHistoryProps {
  conversations: readonly AIChatConversationSummary[]
  /** The id of the conversation that is open (its card is highlighted). */
  currentId?: number
  loading: boolean
  /** Why the history could not be read (the API's text). */
  error?: string
  pageTitle: string
  hasMore: boolean
  /** The next page is being read. */
  loadingMore: boolean
  onLoadMore: () => void
  onOpen: (id: number) => void
}

/** The history of the person's conversations, newest first, a small page at a time (Load More reads the next page from the server). */
export function AIChatHistory({ conversations, currentId, loading, error, pageTitle, hasMore, loadingMore, onLoadMore, onOpen }: AIChatHistoryProps) {
  //#region Render
  if (loading) return <PageSpinner />
  if (error) return <Alert tone="danger" title={pageTitle}>{error}</Alert>
  if (conversations.length === 0) return <EmptyState title={EMPTY_TITLE} description={EMPTY_HINT} />

  return (
    <Stack gap={3}>
      {conversations.map((conversation) => (
        <TertiaryCard
          key={conversation.id}
          id={`cardAIChat${String(conversation.id)}`}
          title={conversation.title || AI_CHAT_UNTITLED}
          description={formatUtcDateTime(conversation.lastMessageAt)}
          highlighted={conversation.id === currentId}
          actions={<Button id={`btnOpenAIChat${String(conversation.id)}`} size="xs" variant="outline" onClick={() => { onOpen(conversation.id) }}>Open</Button>}
        />
      ))}
      <Show when={hasMore}>
        <Button id="btnLoadMoreAIChats" variant="outline" loading={loadingMore} onClick={onLoadMore}>Load More</Button>
      </Show>
    </Stack>
  )
  //#endregion
}

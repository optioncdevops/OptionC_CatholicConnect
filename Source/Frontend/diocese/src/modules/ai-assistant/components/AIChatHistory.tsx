import { MessageSquareText, Search, Star } from '@app/components/icons/fontAwesome'
import { Show, Stack } from '@app/components/layout'
import { InputField } from '@app/components/formControls'
import { Alert, Button, EmptyState, Icon, PageSpinner, TabPanel, Tabs, type TabItem } from '@app/components/ui'
import type { AIChatConversationSummary, AIChatHistoryFilter } from '../types/AIAssistant.types'
import { AI_CHAT_FIELD_LIMITS } from '../validators/AIAssistant.validator'
import { AIChatConversationRow } from './AIChatConversationRow'

const EMPTY_TITLE = 'No Conversations Yet'
const EMPTY_HINT = 'Your past chats will be listed here.'
const NO_MATCH_TITLE = 'No Matching Conversations'
const NO_MATCH_HINT = 'Try another word from the title.'
const NO_FAVORITES_TITLE = 'No Favorite Conversations Yet'
const NO_FAVORITES_HINT = 'Tap the star on a conversation to keep it here.'

const FILTER_TABS_ID = 'tabsAIChatFilter'
const FILTER_ITEMS: TabItem<AIChatHistoryFilter>[] = [
  { key: 'all', id: 'tabAIChatFilterAll', label: 'All', icon: <Icon as={MessageSquareText} size="sm" /> },
  { key: 'favorites', id: 'tabAIChatFilterFavorites', label: 'Favorites', icon: <Icon as={Star} size="sm" /> },
]

export interface AIChatHistoryProps {
  conversations: readonly AIChatConversationSummary[]
  /** The id of the conversation that is open (its row is highlighted). */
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
  /** What is typed in the search box. */
  search: string
  /** Whether the list shown was searched (the typed text, after the pause, is what the server was asked for). */
  searched: boolean
  onSearchChange: (text: string) => void
  /** All conversations or only the favorites. */
  filter: AIChatHistoryFilter
  onFilterChange: (filter: AIChatHistoryFilter) => void
  /** The conversation whose star is being saved, if any. */
  favoriteBusyId?: number
  onToggleFavorite: (conversation: AIChatConversationSummary) => void
  /** Opens the rename dialog of a conversation. */
  onRename: (conversation: AIChatConversationSummary) => void
  /** Opens the confirmation to remove a conversation from the history. */
  onRemove: (conversation: AIChatConversationSummary) => void
}

/**
 * The history of the person's conversations, favorites first and then newest, a small page at a time (Load More reads the next page from the server). A filter (All or Favorites) and a search box (the server searches
 * the titles) narrow it; each row has Open, Favorite, Rename and Remove as icon buttons.
 */
export function AIChatHistory({ conversations, currentId, loading, error, pageTitle, hasMore, loadingMore, onLoadMore, onOpen, search, searched, onSearchChange, filter, onFilterChange, favoriteBusyId, onToggleFavorite, onRename, onRemove }: AIChatHistoryProps) {
  //#region Render
  if (loading) return <PageSpinner />
  if (error) return <Alert tone="danger" title={pageTitle}>{error}</Alert>

  const empty = searched ? { title: NO_MATCH_TITLE, hint: NO_MATCH_HINT } : filter === 'favorites' ? { title: NO_FAVORITES_TITLE, hint: NO_FAVORITES_HINT } : { title: EMPTY_TITLE, hint: EMPTY_HINT }
  return (
    <Stack gap={3}>
      <Tabs id={FILTER_TABS_ID} variant="pill" items={FILTER_ITEMS} value={filter} onChange={onFilterChange} />
      <InputField
        id="txtSearchAIChats"
        label="Search Conversations"
        placeholder="Search your conversations"
        startIcon={<Icon as={Search} size="sm" />}
        maxLength={AI_CHAT_FIELD_LIMITS.search}
        value={search}
        onChange={(event) => { onSearchChange(event.target.value) }}
        labelAction={search === '' ? undefined : <Button id="btnClearAIChatSearch" size="xs" variant="ghost" onClick={() => { onSearchChange('') }}>Clear</Button>}
      />
      <TabPanel tabsId={FILTER_TABS_ID} tabKey={filter} tabId={filter === 'all' ? 'tabAIChatFilterAll' : 'tabAIChatFilterFavorites'}>
        <Show when={conversations.length === 0} fallback={
          <Stack gap={3}>
            {conversations.map((conversation) => (
              <AIChatConversationRow
                key={conversation.id}
                conversation={conversation}
                current={conversation.id === currentId}
                favoriteBusy={favoriteBusyId === conversation.id}
                onOpen={onOpen}
                onToggleFavorite={onToggleFavorite}
                onRename={onRename}
                onRemove={onRemove}
              />
            ))}
            <Show when={hasMore}>
              <Button id="btnLoadMoreAIChats" variant="outline" loading={loadingMore} onClick={onLoadMore}>Load More</Button>
            </Show>
          </Stack>
        }>
          <EmptyState title={empty.title} description={empty.hint} />
        </Show>
      </TabPanel>
    </Stack>
  )
  //#endregion
}

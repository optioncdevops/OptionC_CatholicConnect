import { useMemo, useRef, useState } from 'react'
import { useLocation } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { ApiError } from '@app/config/httpClient'
import { History, ListChecks, MessageSquareText, Plus } from '@app/components/icons/fontAwesome'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, ConfirmDialog, Icon, IconButton, PinnedPanel, TabPanel, Tabs, type TabItem } from '@app/components/ui'
import { useDebounce } from '@app/hooks/useDebounce'
import { useSession } from '@app/stores/sessionStore'
import { firstNameOf } from '@app/utilities/valueConvert'
import { useAIChatConversation, useAIChatHistory, useAIChatModels, useArchiveAIChatConversation, useDecideAIChatAction, usePrepareAIChatAction, useSendAIChatMessage, useSetAIChatFavorite } from '../hooks/useAIAssistant'
import { AI_CHAT_ROLE, type AIActionCard, type AIActionDecision, type AIAssistantStatus, type AIChatConversationSummary, type AIChatFieldError, type AIChatHistoryFilter, type AIChatForm, type AIChatFormFieldValues, type AIChatFormValues, type AIChatSendResult } from '../types/AIAssistant.types'
import { AI_CHAT_AUTO_MODEL, AI_CHAT_UNTITLED, cardsAfter, resolveChatModelKey, toBubbles, toPrepareInput, toSendInput } from '../utils/aiAssistantUtils'
import { AI_CHAT_PAGING } from '../validators/AIAssistant.validator'
import { AIChatActionForm } from './AIChatActionForm'
import { AIChatComposer } from './AIChatComposer'
import { AIChatHistory } from './AIChatHistory'
import { AIChatModelMenu } from './AIChatModelMenu'
import { AIChatPrompts } from './AIChatPrompts'
import { AIChatRenameDialog } from './AIChatRenameDialog'
import { AIChatThread } from './AIChatThread'
import { AIChatWelcome } from './AIChatWelcome'

type PanelTab = 'chat' | 'history' | 'prompts'

const TABS_ID = 'tabsAIChat'
const TAB_ITEMS: TabItem<PanelTab>[] = [
  { key: 'chat', id: 'tabAIChatChat', label: 'Chat', icon: <Icon as={MessageSquareText} size="sm" /> },
  { key: 'history', id: 'tabAIChatHistory', label: 'History', icon: <Icon as={History} size="sm" /> },
  { key: 'prompts', id: 'tabAIChatPrompts', label: 'Prompts', icon: <Icon as={ListChecks} size="sm" /> },
]

const FORBIDDEN = 403
const NOT_FOUND = 404

/** The line under the composer: every change needs the person's approval, and an answer may be wrong (a hint, so sentence case). */
const APPROVAL_HINT = 'Changes always need your approval. Answers can be wrong, check the screen.'

export interface AIChatPanelProps {
  status: AIAssistantStatus
  /** The title of the panel; alerts carry it as their title (rule F-11). */
  pageTitle: string
}

/**
 * The chat of the AI Assistant: the open conversation with its composer, a history tab and a prompts tab. It opens on the latest conversation of the person (or an empty one when there is none);
 * New Chat starts an empty one, which the API creates with its first message. An empty conversation shows the welcome view with a card for each group of suggested questions; a card or a prompt sends its
 * question at once. The assistant's text is drawn as plain text with its bold labels; every message of the screen comes from the API. There is no form menu: the person says what to add and the assistant
 * opens the form under its answer (the API keeps it with the message, so a refresh shows it again while it is still waiting).
 */
export function AIChatPanel({ status, pageTitle }: AIChatPanelProps) {
  //#region Hooks
  const location = useLocation()
  const user = useSession((state) => state.user)
  const history = useAIChatHistory()
  const archive = useArchiveAIChatConversation()
  const favorite = useSetAIChatFavorite()
  const send = useSendAIChatMessage()
  const models = useAIChatModels()
  const prepare = usePrepareAIChatAction(status.language)
  //#endregion

  //#region States
  const [tab, setTab] = useState<PanelTab>('chat')
  /** The conversation the person chose: an id from the history, 'new' for an empty chat, nothing yet (the latest one opens). */
  const [chosen, setChosen] = useState<number | 'new'>()
  /** The answer of the last send of the open conversation (its warning and its refusal or limit flags). */
  const [outcome, setOutcome] = useState<AIChatSendResult>()
  /** The limit was reached or the assistant is not available: the composer stays off until the panel is opened again. */
  const [locked, setLocked] = useState(false)
  /** The choice of the model menu: Auto (no model is sent, the API uses the default one) or a model id as text. It applies to the next message. */
  const [chosenModel, setChosenModel] = useState(AI_CHAT_AUTO_MODEL)
  /** How many messages the conversation had when the person closed the form under the last answer: the form stays hidden until the conversation grows. */
  const [formClosedAt, setFormClosedAt] = useState<number>()
  /** The controller of the send that is running: Stop cancels the call through it. */
  const sending = useRef<AbortController | undefined>(undefined)
  /** What is typed in the history search box; the server is asked for it after a short pause. */
  const [historyText, setHistoryText] = useState('')
  /** All conversations or only the favorites, on the History tab. */
  const [historyFilter, setHistoryFilter] = useState<AIChatHistoryFilter>('all')
  /** The conversation whose rename dialog is open, and the one whose removal waits for the answer of the confirmation. */
  const [renaming, setRenaming] = useState<AIChatConversationSummary | null>(null)
  const [removing, setRemoving] = useState<AIChatConversationSummary | null>(null)
  //#endregion

  //#region Functions
  const historySearch = useDebounce(historyText.trim(), AI_CHAT_PAGING.searchDebounceMs)
  // The History tab reads its own (searched) list; with no search it is the same list as the welcome view and the latest conversation use, so nothing is read twice
  const historyView = useAIChatHistory(historySearch, historyFilter === 'favorites')
  const conversationId = chosen === 'new' ? undefined : (chosen ?? history.data?.[0]?.id)
  const conversation = useAIChatConversation(conversationId)
  const decide = useDecideAIChatAction(conversationId)
  const waitingForLatest = chosen === undefined && history.isLoading
  // The model menu appears only when there is a real choice (more than one model); with one model, or when the list could not be read, no model is sent and the API uses the default.
  const modelList = models.data ?? []
  const canChooseModel = modelList.length > 1
  const selectedModel = resolveChatModelKey(modelList, chosenModel)
  const bubbles = useMemo(() => toBubbles(conversation.data?.messages ?? [], outcome), [conversation.data, outcome])
  const firstName = firstNameOf(user?.name)
  const composerOff = locked || send.isPending
  const cards = conversation.data?.actions ?? []
  const deciding = decide.isPending ? decide.variables : undefined
  // The form of the last answer (kept with the stored message, so a refresh shows it again) stays under it while it is the last message and the person has not closed it
  const messageList = conversation.data?.messages ?? []
  const messageCount = messageList.length
  const lastMessage = messageList.at(-1)
  const threadForm = lastMessage?.role === AI_CHAT_ROLE.assistant && formClosedAt !== messageCount ? lastMessage.form ?? undefined : undefined
  // Try Again repeats the question of the last answer, but only when a second try makes sense: the answer is an ordinary one (no refusal, no choice, no approval card) and the person's question stands right before it
  const lastBubble = bubbles.at(-1)
  const lastQuestion = bubbles.at(-2)
  const retryText = lastBubble?.role === AI_CHAT_ROLE.assistant && !lastBubble.isNotice && !lastBubble.choices && cardsAfter(cards, lastBubble.messageId).length === 0 && lastQuestion?.role === AI_CHAT_ROLE.user ? lastQuestion.text : undefined

  const choose = (next: number | 'new') => {
    setChosen(next)
    setOutcome(undefined)
    send.reset()
    setFormClosedAt(undefined)
    setTab('chat')
  }
  //#endregion

  //#region Handlers
  const onSend = async (values: AIChatFormValues): Promise<boolean> => {
    const request = new AbortController()
    sending.current = request
    try {
      const result = await send.mutateAsync({ input: toSendInput(conversationId, values, location.pathname, canChooseModel && selectedModel !== AI_CHAT_AUTO_MODEL ? selectedModel : undefined), signal: request.signal })
      setChosen(result.data.conversationId)
      setOutcome(result.data)
      if (result.data.isBlocked) setLocked(true)
      return true
    } catch (e) {
      // The person pressed Stop: nothing is shown as an error, and the typed text stays in the box to be edited
      if (request.signal.aborted) {
        send.reset()
        return false
      }
      if (e instanceof ApiError && e.status === FORBIDDEN) setLocked(true)
      // The conversation is gone: the next message starts a new one, and the typed text stays.
      if (e instanceof ApiError && e.status === NOT_FOUND) setChosen('new')
      return false
    } finally {
      if (sending.current === request) sending.current = undefined
    }
  }

  /** The Stop button of the waiting bubble: cancels the call in the browser (the server may still finish the answer). */
  const onStop = () => {
    sending.current?.abort()
  }

  /** The Approve and Reject buttons of an approval card. The answer carries the portal's own status and message (the toast shows them unchanged, titled with the panel); a refused or failed call shows the API's text. */
  const onDecide = async (card: AIActionCard, decision: AIActionDecision) => {
    try {
      notify.result(pageTitle, await decide.mutateAsync({ id: card.id, decision }))
    } catch (e) {
      notify.failure(pageTitle, e)
    }
  }

  /** A card or a prompt sends its question at once, in the open conversation (a new one when it is empty); the thread is shown while the answer is awaited. */
  const onPick = (question: string) => {
    if (composerOff) return
    setTab('chat')
    void onSend({ message: question })
  }

  /** The star of a conversation: it is turned on or off at once and goes back when the API refuses; the API's message shows in a toast (rule F-11). */
  const onToggleFavorite = async (conversation: AIChatConversationSummary) => {
    try {
      notify.result(pageTitle, await favorite.mutateAsync({ id: conversation.id, isFavorite: !conversation.isFavorite }))
    } catch (e) {
      notify.failure(pageTitle, e)
    }
  }

  /** The Yes button of the removal confirmation: the conversation leaves the history; when it is the open one the panel goes back to a new chat. The API's message shows in a toast (rule F-11). */
  const onConfirmRemove = async () => {
    if (!removing) return
    try {
      notify.result(pageTitle, await archive.mutateAsync({ id: removing.id }))
      if (removing.id === conversationId) choose('new')
      setRemoving(null)
    } catch (e) {
      notify.failure(pageTitle, e)
    }
  }

  /** The Try Again button under the last answer: the last question is sent again, like a typed one. */
  const onRetry = () => {
    if (retryText) onPick(retryText)
  }

  /**
   * The Prepare Change button of the form under an answer. A stored card shows the conversation with the card (the form goes with the new messages); the values the API refused come back to the form, which shows them
   * under their fields. A role with no right (403) or a failed call shows the API's text in a toast and keeps the form.
   */
  const onPrepare = async (form: AIChatForm, values: AIChatFormFieldValues): Promise<AIChatFieldError[]> => {
    try {
      const result = await prepare.mutateAsync(toPrepareInput(conversationId, form, values))
      if (result.data.errors.length > 0) return result.data.errors
      setChosen(result.data.conversationId)
      setOutcome(undefined)
      return []
    } catch (e) {
      notify.failure(pageTitle, e)
      return []
    }
  }
  //#endregion

  //#region Render
  const header = (
    <Row justify="between" gap={2}>
      <Tabs id={TABS_ID} variant="pill" items={TAB_ITEMS} value={tab} onChange={setTab} />
      <IconButton id="ibtnNewAIChat" label="New Chat" tone="primary" icon={<Icon as={Plus} size="sm" />} onClick={() => { choose('new') }} />
    </Row>
  )

  const footer = (
    <Stack gap={3}>
      <Show when={outcome?.warningText}>
        <Alert tone="warning" title={pageTitle}>{outcome?.warningText}</Alert>
      </Show>
      <Show when={send.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(send.error)}</Alert>
      </Show>
      <AIChatComposer
        pageTitle={pageTitle}
        disabled={composerOff}
        focusKey={conversationId ?? 0}
        actions={
          <Row gap={2}>
            <Show when={canChooseModel}>
              <AIChatModelMenu models={modelList} selectedKey={selectedModel} disabled={send.isPending} onChoose={setChosenModel} />
            </Show>
          </Row>
        }
        onSend={onSend}
      />
      <Text size="xs" tone="muted">{APPROVAL_HINT}</Text>
    </Stack>
  )

  return (
    <PinnedPanel id="panelAIChat" header={header} footer={tab === 'chat' ? footer : undefined}>
      <Show when={tab === 'chat'}>
        <TabPanel tabsId={TABS_ID} tabKey="chat" tabId="tabAIChatChat" fill>
          <AIChatThread
            bubbles={bubbles}
            cards={cards}
            deciding={deciding}
            onDecide={(card, decision) => { void onDecide(card, decision) }}
            onChoose={onPick}
            choicesDisabled={composerOff}
            pendingText={send.isPending ? send.variables.input.message : undefined}
            onStop={onStop}
            onRetry={retryText && !composerOff ? onRetry : undefined}
            conversationId={conversationId}
            assistantName={status.assistantName}
            empty={
              <AIChatWelcome
                firstName={firstName}
                greeting={status.greeting}
                conversations={history.data ?? []}
                disabled={composerOff}
                onPick={onPick}
                currentId={conversationId}
                favoriteBusyId={favorite.isPending ? favorite.variables.id : undefined}
                onOpenConversation={choose}
                onToggleFavorite={(conversation) => { void onToggleFavorite(conversation) }}
                onRename={setRenaming}
                onRemove={setRemoving}
                onViewPrompts={() => { setTab('prompts') }}
                onViewHistory={() => { setTab('history') }}
              />
            }
            loading={waitingForLatest || (conversationId !== undefined && conversation.isLoading)}
            error={conversation.error ? errorMessage(conversation.error) : undefined}
            pageTitle={pageTitle}
            formSlot={threadForm ? <AIChatActionForm key={`form-${String(messageCount)}`} form={threadForm} pageTitle={pageTitle} inline onPrepare={onPrepare} onCancel={() => { setFormClosedAt(messageCount) }} /> : undefined}
          />
        </TabPanel>
      </Show>

      <Show when={tab === 'history'}>
        <TabPanel tabsId={TABS_ID} tabKey="history" tabId="tabAIChatHistory" fill>
          <AIChatHistory
            conversations={historyView.data ?? []}
            currentId={conversationId}
            loading={historyView.isLoading}
            error={historyView.error ? errorMessage(historyView.error) : undefined}
            pageTitle={pageTitle}
            hasMore={historyView.hasNextPage}
            loadingMore={historyView.isFetchingNextPage}
            onLoadMore={() => { void historyView.fetchNextPage() }}
            onOpen={choose}
            search={historyText}
            searched={historySearch !== ''}
            onSearchChange={setHistoryText}
            filter={historyFilter}
            onFilterChange={setHistoryFilter}
            favoriteBusyId={favorite.isPending ? favorite.variables.id : undefined}
            onToggleFavorite={(conversation) => { void onToggleFavorite(conversation) }}
            onRename={setRenaming}
            onRemove={setRemoving}
          />
        </TabPanel>
      </Show>

      <Show when={tab === 'prompts'}>
        <TabPanel tabsId={TABS_ID} tabKey="prompts" tabId="tabAIChatPrompts" fill>
          <AIChatPrompts disabled={composerOff} onPick={onPick} />
        </TabPanel>
      </Show>
      <AIChatRenameDialog conversation={renaming} pageTitle={pageTitle} onClose={() => { setRenaming(null) }} />
      <ConfirmDialog
        id="dlgRemoveAIChat"
        open={removing !== null}
        title="Remove This Conversation?"
        message="It will no longer be listed in your history."
        recordName={removing ? removing.title || AI_CHAT_UNTITLED : undefined}
        confirmLabel="Remove"
        tone="danger"
        loading={archive.isPending}
        onConfirm={() => { void onConfirmRemove() }}
        onCancel={() => { setRemoving(null) }}
      />
    </PinnedPanel>
  )
  //#endregion
}

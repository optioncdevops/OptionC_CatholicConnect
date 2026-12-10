import { useMemo, useState } from 'react'
import { useLocation } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { ApiError } from '@app/config/httpClient'
import { History, ListChecks, MessageSquareText, Plus } from '@app/components/icons/fontAwesome'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Icon, IconButton, PinnedPanel, TabPanel, Tabs, type TabItem } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { firstNameOf } from '@app/utilities/valueConvert'
import { useAIChatConversation, useAIChatHistory, useAIChatModels, useDecideAIChatAction, useSendAIChatMessage } from '../hooks/useAIAssistant'
import type { AIActionCard, AIActionDecision, AIAssistantStatus, AIChatFormValues, AIChatSendResult } from '../types/AIAssistant.types'
import { AI_CHAT_AUTO_MODEL, resolveChatModelKey, toBubbles, toSendInput } from '../utils/aiAssistantUtils'
import { AIChatComposer } from './AIChatComposer'
import { AIChatHistory } from './AIChatHistory'
import { AIChatModelMenu } from './AIChatModelMenu'
import { AIChatPrompts } from './AIChatPrompts'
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
 * question at once. The assistant's text is drawn as plain text; every message of the screen comes from the API.
 */
export function AIChatPanel({ status, pageTitle }: AIChatPanelProps) {
  //#region Hooks
  const location = useLocation()
  const user = useSession((state) => state.user)
  const history = useAIChatHistory()
  const send = useSendAIChatMessage()
  const models = useAIChatModels()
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
  //#endregion

  //#region Functions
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

  const choose = (next: number | 'new') => {
    setChosen(next)
    setOutcome(undefined)
    send.reset()
    setTab('chat')
  }
  //#endregion

  //#region Handlers
  const onSend = async (values: AIChatFormValues): Promise<boolean> => {
    try {
      const result = await send.mutateAsync(toSendInput(conversationId, values, location.pathname, canChooseModel && selectedModel !== AI_CHAT_AUTO_MODEL ? selectedModel : undefined))
      setChosen(result.data.conversationId)
      setOutcome(result.data)
      if (result.data.isBlocked) setLocked(true)
      return true
    } catch (e) {
      if (e instanceof ApiError && e.status === FORBIDDEN) setLocked(true)
      // The conversation is gone: the next message starts a new one, and the typed text stays.
      if (e instanceof ApiError && e.status === NOT_FOUND) setChosen('new')
      return false
    }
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
        actions={canChooseModel ? <AIChatModelMenu models={modelList} selectedKey={selectedModel} disabled={send.isPending} onChoose={setChosenModel} /> : undefined}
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
            pendingText={send.isPending ? send.variables.message : undefined}
            assistantName={status.assistantName}
            empty={
              <AIChatWelcome
                firstName={firstName}
                greeting={status.greeting}
                conversations={history.data ?? []}
                disabled={composerOff}
                onPick={onPick}
                onOpenConversation={choose}
                onViewPrompts={() => { setTab('prompts') }}
                onViewHistory={() => { setTab('history') }}
              />
            }
            loading={waitingForLatest || (conversationId !== undefined && conversation.isLoading)}
            error={conversation.error ? errorMessage(conversation.error) : undefined}
            pageTitle={pageTitle}
          />
        </TabPanel>
      </Show>

      <Show when={tab === 'history'}>
        <TabPanel tabsId={TABS_ID} tabKey="history" tabId="tabAIChatHistory" fill>
          <AIChatHistory
            conversations={history.data ?? []}
            currentId={conversationId}
            loading={history.isLoading}
            error={history.error ? errorMessage(history.error) : undefined}
            pageTitle={pageTitle}
            hasMore={history.hasNextPage}
            loadingMore={history.isFetchingNextPage}
            onLoadMore={() => { void history.fetchNextPage() }}
            onOpen={choose}
          />
        </TabPanel>
      </Show>

      <Show when={tab === 'prompts'}>
        <TabPanel tabsId={TABS_ID} tabKey="prompts" tabId="tabAIChatPrompts" fill>
          <AIChatPrompts disabled={composerOff} onPick={onPick} />
        </TabPanel>
      </Show>
    </PinnedPanel>
  )
  //#endregion
}

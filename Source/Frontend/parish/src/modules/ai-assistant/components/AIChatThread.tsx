import { Fragment, type ReactNode } from 'react'
import { Show } from '@app/components/layout'
import { Alert, MessageBubble, MessageList, PageSpinner } from '@app/components/ui'
import { joinFilled } from '@app/utilities/valueConvert'
import { AI_CHAT_ROLE, type AIActionCard, type AIActionDecision, type AIChatBubble } from '../types/AIAssistant.types'
import { useAIChatReveal } from '../hooks/useAIChatReveal'
import { aiChatCopyText, cardsAfter, isChoiceActive, unanchoredCards } from '../utils/aiAssistantUtils'
import { AIChatActionCard } from './AIChatActionCard'
import { AIChatChoiceCard } from './AIChatChoiceCard'
import { AIChatFollowUps } from './AIChatFollowUps'
import { AIChatFeedbackActions } from './AIChatFeedbackActions'
import { AIChatMessageActions } from './AIChatMessageActions'
import { AIChatMessageText } from './AIChatMessageText'
import { AIChatNavigationCard } from './AIChatNavigationCard'
import { AIChatVisualCard } from './AIChatVisualCard'
import { AIChatWaiting } from './AIChatWaiting'

const YOU = 'You'

export interface AIChatThreadProps {
  bubbles: readonly AIChatBubble[]
  /** The approval cards of the conversation (pending and decided): each is drawn after the assistant message it follows. */
  cards: readonly AIActionCard[]
  /** The card and the decision that is being sent; its button shows the loader and every button of the thread is off meanwhile. */
  deciding?: { id: number; decision: AIActionDecision }
  /** Sends the decision on a card (Approve or Reject). */
  onDecide: (card: AIActionCard, decision: AIActionDecision) => void
  /** Sends the label of a chosen option as the person's next message (the ordinary send). */
  onChoose: (label: string) => void
  /** The composer is off (a send is running, the limit is reached): the options of a choice cannot be picked. */
  choicesDisabled: boolean
  /** The message that was just sent and has no answer yet: drawn faded, followed by a waiting bubble. */
  pendingText?: string
  /** Stops the wait for the answer (the Stop button of the waiting bubble). */
  onStop: () => void
  /** Sends the last question again (Try Again under the last answer); not given when a second try makes no sense (the composer is off, the answer is a notice, a choice or an approval card). */
  onRetry?: () => void
  /** The open conversation (it tells a new answer from one read from the server, so only a new one is revealed). */
  conversationId?: number
  /** The assistant's name, shown above its bubbles. */
  assistantName: string
  /** What is shown while the conversation is empty (the welcome view). */
  empty: ReactNode
  /** The conversation is being read. */
  loading: boolean
  /** Why the conversation could not be read (the API's text). */
  error?: string
  pageTitle: string
  /** The in-chat form of the last answer (a box for each field), drawn after the last message; nothing when no form is open. */
  formSlot?: ReactNode
}

/** The messages of the open conversation: the loader while it is read, the API's message when it cannot be, the welcome view when it is empty, else the bubbles (each followed by its approval cards) with the pending message of a send in progress. */
export function AIChatThread({ bubbles, cards, deciding, onDecide, onChoose, choicesDisabled, pendingText, onStop, onRetry, conversationId, assistantName, empty, loading, error, pageTitle, formSlot }: AIChatThreadProps) {
  //#region Hooks
  // Only the answer that just arrived on this screen (marked isNew) is revealed; one read from the server is drawn at once.
  const newest = bubbles.at(-1)
  const reveal = useAIChatReveal(`${String(conversationId ?? 0)}:${newest?.key ?? ''}`, newest?.text ?? '', newest !== undefined && newest.role !== AI_CHAT_ROLE.user && newest.isNew === true && pendingText === undefined)
  //#endregion

  //#region Render
  if (loading) return <PageSpinner />
  if (error) return <Alert tone="danger" title={pageTitle}>{error}</Alert>
  if (bubbles.length === 0 && pendingText === undefined) return <>{empty}</>

  const card = (item: AIActionCard) => (
    <AIChatActionCard key={`c${String(item.id)}`} card={item} deciding={deciding?.id === item.id ? deciding.decision : undefined} disabled={deciding !== undefined} onDecide={onDecide} />
  )
  return (
    <MessageList id="logAIChat" label="Conversation" scrollKey={`${String(bubbles.length)}-${String(cards.length)}-${String(pendingText !== undefined)}-${String(formSlot !== undefined)}-${String(Math.floor(reveal.shownWords / 12))}`}>
      {bubbles.map((bubble, index) => {
        const isUser = bubble.role === AI_CHAT_ROLE.user
        const isLast = index === bubbles.length - 1
        // While the newest answer is being revealed only its text shows: the actions, the cards and the suggested questions appear when it is complete
        const revealing = isLast && reveal.revealing
        return (
          <Fragment key={bubble.key}>
            <MessageBubble side={isUser ? 'end' : 'start'} tone={bubble.isNotice ? 'notice' : 'default'} author={isUser ? YOU : joinFilled([assistantName, bubble.modelCaption], ' - ')} timestamp={bubble.time}>
              {isUser ? bubble.text : <AIChatMessageText text={revealing ? reveal.text : bubble.text} />}
            </MessageBubble>
            {isUser || revealing ? null : bubble.messageId !== undefined && bubble.messageId > 0
              ? <AIChatFeedbackActions messageKey={bubble.key} messageId={bubble.messageId} rating={bubble.rating} conversationId={conversationId} copyText={aiChatCopyText(bubble.text)} pageTitle={pageTitle} onRetry={isLast && pendingText === undefined ? onRetry : undefined} />
              : <AIChatMessageActions messageKey={bubble.key} copyText={aiChatCopyText(bubble.text)} pageTitle={pageTitle} onRetry={isLast && pendingText === undefined ? onRetry : undefined} />}
            {revealing ? null : bubble.visuals?.map((visual, visualIndex) => <AIChatVisualCard key={visual.title} messageKey={`${bubble.key}V${String(visualIndex + 1)}`} card={visual} />)}
            {revealing || !bubble.navigation ? null : <AIChatNavigationCard messageKey={bubble.key} card={bubble.navigation} />}
            {revealing || !bubble.choices ? null : <AIChatChoiceCard messageKey={bubble.key} choices={bubble.choices} active={isChoiceActive(bubbles, index, choicesDisabled || pendingText !== undefined)} onChoose={onChoose} />}
            {revealing ? null : cardsAfter(cards, bubble.messageId).map(card)}
            {!isUser && !revealing && isLast && pendingText === undefined && bubble.followUps ? <AIChatFollowUps messageKey={bubble.key} questions={bubble.followUps} disabled={choicesDisabled} onAsk={onChoose} /> : null}
          </Fragment>
        )
      })}
      {reveal.revealing ? null : unanchoredCards(cards, bubbles).map(card)}
      {reveal.revealing ? null : formSlot}
      <Show when={pendingText !== undefined}>
        <MessageBubble side="end" author={YOU} pending>{pendingText}</MessageBubble>
        <MessageBubble side="start" author={assistantName}><AIChatWaiting onStop={onStop} /></MessageBubble>
      </Show>
    </MessageList>
  )
  //#endregion
}

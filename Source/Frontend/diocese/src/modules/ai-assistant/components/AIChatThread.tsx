import { Fragment, type ReactNode } from 'react'
import { Show } from '@app/components/layout'
import { Alert, MessageBubble, MessageList, PageSpinner, Spinner } from '@app/components/ui'
import { joinFilled } from '@app/utilities/valueConvert'
import { AI_CHAT_ROLE, type AIActionCard, type AIActionDecision, type AIChatBubble } from '../types/AIAssistant.types'
import { aiChatCopyText, cardsAfter, isChoiceActive, unanchoredCards } from '../utils/aiAssistantUtils'
import { AIChatActionCard } from './AIChatActionCard'
import { AIChatChoiceCard } from './AIChatChoiceCard'
import { AIChatCopyButton } from './AIChatCopyButton'
import { AIChatFollowUps } from './AIChatFollowUps'
import { AIChatMessageText } from './AIChatMessageText'
import { AIChatNavigationCard } from './AIChatNavigationCard'
import { AIChatVisualCard } from './AIChatVisualCard'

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
export function AIChatThread({ bubbles, cards, deciding, onDecide, onChoose, choicesDisabled, pendingText, assistantName, empty, loading, error, pageTitle, formSlot }: AIChatThreadProps) {
  //#region Render
  if (loading) return <PageSpinner />
  if (error) return <Alert tone="danger" title={pageTitle}>{error}</Alert>
  if (bubbles.length === 0 && pendingText === undefined) return <>{empty}</>

  const card = (item: AIActionCard) => (
    <AIChatActionCard key={`c${String(item.id)}`} card={item} deciding={deciding?.id === item.id ? deciding.decision : undefined} disabled={deciding !== undefined} onDecide={onDecide} />
  )
  return (
    <MessageList id="logAIChat" label="Conversation" scrollKey={`${String(bubbles.length)}-${String(cards.length)}-${String(pendingText !== undefined)}-${String(formSlot !== undefined)}`}>
      {bubbles.map((bubble, index) => {
        const isUser = bubble.role === AI_CHAT_ROLE.user
        return (
          <Fragment key={bubble.key}>
            <MessageBubble side={isUser ? 'end' : 'start'} tone={bubble.isNotice ? 'notice' : 'default'} author={isUser ? YOU : joinFilled([assistantName, bubble.modelCaption], ' - ')} timestamp={bubble.time}>
              {isUser ? bubble.text : <AIChatMessageText text={bubble.text} />}
            </MessageBubble>
            {isUser ? null : <AIChatCopyButton id={`ibtnAIChatCopy${bubble.key}`} text={aiChatCopyText(bubble.text)} pageTitle={pageTitle} />}
            {bubble.visuals?.map((visual, visualIndex) => <AIChatVisualCard key={visual.title} messageKey={`${bubble.key}V${String(visualIndex + 1)}`} card={visual} />)}
            {bubble.navigation ? <AIChatNavigationCard messageKey={bubble.key} card={bubble.navigation} /> : null}
            {bubble.choices ? <AIChatChoiceCard messageKey={bubble.key} choices={bubble.choices} active={isChoiceActive(bubbles, index, choicesDisabled || pendingText !== undefined)} onChoose={onChoose} /> : null}
            {cardsAfter(cards, bubble.messageId).map(card)}
            {!isUser && index === bubbles.length - 1 && pendingText === undefined && bubble.followUps ? <AIChatFollowUps messageKey={bubble.key} questions={bubble.followUps} disabled={choicesDisabled} onAsk={onChoose} /> : null}
          </Fragment>
        )
      })}
      {unanchoredCards(cards, bubbles).map(card)}
      {formSlot}
      <Show when={pendingText !== undefined}>
        <MessageBubble side="end" author={YOU} pending>{pendingText}</MessageBubble>
        <MessageBubble side="start" author={assistantName}><Spinner label="Waiting For Reply" /></MessageBubble>
      </Show>
    </MessageList>
  )
  //#endregion
}

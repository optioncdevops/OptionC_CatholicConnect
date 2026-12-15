import { useState } from 'react'
import { notify } from '@app/components/feedback'
import { ThumbsDown, ThumbsUp } from '@app/components/icons/fontAwesome'
import { Row, Stack, Text } from '@app/components/layout'
import { Button, Icon, IconButton } from '@app/components/ui'
import { toPascalCase } from '@app/utilities/valueConvert'
import { useSaveAIChatFeedback } from '../hooks/useAIAssistant'
import { AI_CHAT_RATING, type AIChatFeedbackInput, type AIChatRating } from '../types/AIAssistant.types'
import { AI_CHAT_FEEDBACK_REASONS } from '../validators/AIAssistant.validator'
import { AIChatMessageActions, type AIChatMessageActionsProps } from './AIChatMessageActions'

export interface AIChatFeedbackActionsProps extends Omit<AIChatMessageActionsProps, 'extra' | 'below'> {
  /** The id the API stored the answer under. */
  messageId: number
  /** The person's rating of the answer now; nothing when it is not rated. */
  rating?: AIChatRating | null
  /** The open conversation (the rating shows on the answer in its cached copy at once). */
  conversationId?: number
}

/**
 * The actions under an answer the API stored: Copy, Try Again (last answer only) and the two rating buttons. A helpful click rates at once; a not helpful click opens a small step that asks an optional reason (quick choices
 * and Send) and rates with it. Clicking the rating that is already given takes it away. The buttons are off while a rating is being saved; the API's message shows in a toast (rule F-11).
 */
export function AIChatFeedbackActions({ messageId, rating, conversationId, ...actions }: AIChatFeedbackActionsProps) {
  //#region Hooks
  const save = useSaveAIChatFeedback(conversationId)
  //#endregion

  //#region States
  const [reasonOpen, setReasonOpen] = useState(false)
  const [reason, setReason] = useState<string>()
  //#endregion

  //#region Handlers
  /** Saves a rating and shows the API's answer; true when it was saved (a refusal is shown and the step stays as it is). */
  const rate = async (input: AIChatFeedbackInput): Promise<boolean> => {
    try {
      notify.result(actions.pageTitle, await save.mutateAsync(input))
      return true
    } catch (e) {
      notify.failure(actions.pageTitle, e)
      return false
    }
  }

  const onHelpful = () => {
    setReasonOpen(false)
    void rate({ messageId, rating: rating === AI_CHAT_RATING.helpful ? AI_CHAT_RATING.none : AI_CHAT_RATING.helpful })
  }

  const onNotHelpful = () => {
    if (rating === AI_CHAT_RATING.notHelpful) {
      setReasonOpen(false)
      void rate({ messageId, rating: AI_CHAT_RATING.none })
      return
    }
    setReasonOpen((open) => !open)
  }

  const onSendReason = async () => {
    if (await rate({ messageId, rating: AI_CHAT_RATING.notHelpful, comment: reason })) {
      setReasonOpen(false)
      setReason(undefined)
    }
  }

  const onCancelReason = () => {
    setReasonOpen(false)
    setReason(undefined)
  }
  //#endregion

  //#region Render
  const helpful = rating === AI_CHAT_RATING.helpful
  const notHelpful = rating === AI_CHAT_RATING.notHelpful
  const thumbs = (
    <>
      <IconButton id={`ibtnAIChatHelpful${actions.messageKey}`} label="Helpful" size="xs" tone={helpful ? 'success' : 'neutral'} aria-pressed={helpful} disabled={save.isPending} icon={<Icon as={ThumbsUp} size="xs" />} onClick={onHelpful} />
      <IconButton id={`ibtnAIChatNotHelpful${actions.messageKey}`} label="Not Helpful" size="xs" tone={notHelpful ? 'danger' : 'neutral'} aria-pressed={notHelpful} disabled={save.isPending} icon={<Icon as={ThumbsDown} size="xs" />} onClick={onNotHelpful} />
    </>
  )
  const step = reasonOpen ? (
    <Stack gap={2} as="section" aria-label="Reason For Not Helpful">
      <Text size="xs" tone="muted">What went wrong? You can skip this.</Text>
      <Row gap={2} wrap>
        {AI_CHAT_FEEDBACK_REASONS.map((label) => (
          <Button key={label} id={`btnAIChatReason${toPascalCase(label)}${actions.messageKey}`} size="xs" variant={reason === label ? 'primary' : 'outline'} aria-pressed={reason === label} disabled={save.isPending} onClick={() => { setReason(reason === label ? undefined : label) }}>{label}</Button>
        ))}
      </Row>
      <Row gap={2}>
        <Button id={`btnSendAIChatFeedback${actions.messageKey}`} size="xs" variant="primary" loading={save.isPending} onClick={() => { void onSendReason() }}>Send</Button>
        <Button id={`btnCancelAIChatFeedback${actions.messageKey}`} size="xs" variant="outline" disabled={save.isPending} onClick={onCancelReason}>Cancel</Button>
      </Row>
    </Stack>
  ) : null
  return <AIChatMessageActions {...actions} extra={thumbs} below={step} />
  //#endregion
}

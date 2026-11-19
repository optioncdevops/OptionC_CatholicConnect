import type { ReactNode } from 'react'
import { Fact, Show, Stack, Text } from '@app/components/layout'
import { TertiaryCard } from '@app/components/ui'
import { idToText } from '@app/utilities/valueConvert'
import type { FeedbackBase } from '../types/Feedback.types'
import { isReplied, repliedByLabel } from '../utils/feedbackUtils'

export interface FeedbackEntryProps {
  row: FeedbackBase
  /** The title line ("Appreciation On ..." or "Appreciation Added By ... On ..."). */
  title: string
  /** Right side of the title (the Reply action of the Admin). */
  actions?: ReactNode
  /** Below the feedback (the reply form of the Admin). */
  children?: ReactNode
}

/**
 * One feedback as both feedback pages show it (legacy feedback list): the title, the event when there is one, the text, then the reply with who
 * replied and when, or "Reply Yet To Come.". Every text is rendered as text by React, never as HTML.
 */
export function FeedbackEntry({ row, title, actions, children }: FeedbackEntryProps) {
  //#region States
  const key = idToText(row.feedbackId)
  //#endregion

  //#region Render
  return (
    <TertiaryCard id={`cardFeedback${key}`} title={title} actions={actions}>
      <Stack gap={3}>
        <Show when={row.eventName}>
          <Fact id={`txtFeedbackEvent${key}`} label="Event" value={row.eventName} />
        </Show>
        <Fact id={`txtFeedbackText${key}`} label="Feedback" value={row.feedback} multiline />
        <Show when={isReplied(row)} fallback={<Text id={`txtReplyPending${key}`} tone="muted">Reply Yet To Come.</Text>}>
          <Fact id={`txtFeedbackReply${key}`} label={repliedByLabel(row)} value={row.response} multiline />
        </Show>
        {children}
      </Stack>
    </TertiaryCard>
  )
  //#endregion
}

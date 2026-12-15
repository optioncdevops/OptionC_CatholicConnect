import type { ReactNode } from 'react'
import { RotateCcw } from '@app/components/icons/fontAwesome'
import { Row, Stack } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { AIChatCopyButton } from './AIChatCopyButton'

export interface AIChatMessageActionsProps {
  /** The key of the message (it makes the ids unique). */
  messageKey: string
  /** The text the Copy button copies. */
  copyText: string
  /** The title of a toast when the browser refuses the copy (rule F-11). */
  pageTitle: string
  /** Sends the last question again; given only under the last answer when a second try makes sense (nothing is drawn otherwise). */
  onRetry?: () => void
  /** More buttons of the row (the rating buttons), drawn after Copy and Try Again. */
  extra?: ReactNode
  /** A step under the row (the reason of a not helpful rating). */
  below?: ReactNode
}

/** The row of small actions under an assistant answer: Copy, Try Again (only under the last answer) and the extra slot, with an optional step under it. */
export function AIChatMessageActions({ messageKey, copyText, pageTitle, onRetry, extra, below }: AIChatMessageActionsProps) {
  //#region Render
  return (
    <Stack gap={2}>
      <Row gap={2}>
        <AIChatCopyButton id={`ibtnAIChatCopy${messageKey}`} text={copyText} pageTitle={pageTitle} />
        {onRetry ? <Button id="btnAIChatRetry" size="xs" variant="ghost" startIcon={<Icon as={RotateCcw} size="xs" />} onClick={onRetry}>Try Again</Button> : null}
        {extra}
      </Row>
      {below}
    </Stack>
  )
  //#endregion
}

import { notify } from '@app/components/feedback'
import { Check, Copy } from '@app/components/icons/fontAwesome'
import { Icon, IconButton } from '@app/components/ui'
import { useAIChatCopy } from '../hooks/useAIChatCopy'

export interface AIChatCopyButtonProps {
  /** Id of the button (`ibtnAIChatCopym12`). */
  id: string
  /** The text the button copies. */
  text: string
  /** The title of a toast when the browser refuses the copy (rule F-11). */
  pageTitle: string
}

/** The Copy icon button under an assistant message: it copies the message text and shows a check mark for two seconds. Nothing is written on screen; a refused copy shows the browser's own error text in a toast. */
export function AIChatCopyButton({ id, text, pageTitle }: AIChatCopyButtonProps) {
  //#region Hooks
  const { copied, copy } = useAIChatCopy((error) => { notify.failure(pageTitle, error) })
  //#endregion

  //#region Render
  return (
    <IconButton
      id={id}
      label="Copy"
      size="xs"
      tone={copied ? 'success' : 'neutral'}
      icon={<Icon as={copied ? Check : Copy} size="xs" />}
      onClick={() => { void copy(text) }}
    />
  )
  //#endregion
}

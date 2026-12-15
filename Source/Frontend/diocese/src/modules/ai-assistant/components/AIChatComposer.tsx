import { useEffect, type KeyboardEvent, type ReactNode } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormComposeBox } from '@app/components/formControls'
import { Stack } from '@app/components/layout'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import type { AIChatFormValues } from '../types/AIAssistant.types'
import { emptyAIChatForm } from '../utils/aiAssistantUtils'
import { AI_CHAT_FIELD_LIMITS, aiChatMessageSchema } from '../validators/AIAssistant.validator'

const MESSAGE_ID = 'txtaAIChatMessage'
const SEND_HINT = 'Press Enter to send, Shift+Enter for a new line.'

export interface AIChatComposerProps {
  pageTitle: string
  /** The composer is off: a send is running, the limit is reached or the assistant is not available. */
  disabled: boolean
  /** Changes when another conversation is opened: the focus returns to the message box. */
  focusKey: number
  /** The controls at the bottom right of the box, before the Send button (the model menu). */
  actions?: ReactNode
  /** Sends the message; answers true when it was accepted (the box is then cleared) and false when it was refused (the typed message stays). */
  onSend: (values: AIChatFormValues) => Promise<boolean>
}

/** The rounded message box with its character counter, the model menu and the round Send button; Enter sends (Ctrl+Enter or Cmd+Enter too) and Shift+Enter starts a new line. A refused send keeps the text. */
export function AIChatComposer({ pageTitle, disabled, focusKey, actions, onSend }: AIChatComposerProps) {
  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<AIChatFormValues>({
    resolver: zodResolver(aiChatMessageSchema),
    defaultValues: emptyAIChatForm(),
  })
  //#endregion

  //#region Effects
  // The dialog moves the focus to its first control when it opens, after this effect, so the focus is set on the next turn; a disabled box cannot hold it, so it is set again when the box is enabled.
  useEffect(() => {
    if (disabled) return undefined
    const timer = globalThis.setTimeout(() => { document.getElementById(MESSAGE_ID)?.focus() }, 0)
    return () => { globalThis.clearTimeout(timer) }
  }, [disabled, focusKey])
  //#endregion

  //#region Handlers
  const onValid = async (values: AIChatFormValues) => {
    if (await onSend(values)) reset(emptyAIChatForm())
  }

  const onInvalid = (errors: FieldErrors<AIChatFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)

  /**
   * Enter in the message box sends and Shift+Enter keeps its new line; Ctrl+Enter or Cmd+Enter sends from anywhere in the box. A key that confirms a word of an input method (IME) is left alone, Enter on a button
   * (the model menu) keeps its own job, and a blank box sends nothing and shows no error.
   */
  const onKeyDown = (event: KeyboardEvent<HTMLElement>) => {
    if (event.key !== 'Enter' || event.nativeEvent.isComposing || disabled) return
    const target = event.target
    const inMessageBox = target instanceof HTMLTextAreaElement
    const withModifier = event.ctrlKey || event.metaKey
    if (!withModifier && (!inMessageBox || event.shiftKey)) return
    event.preventDefault()
    if (inMessageBox && target.value.trim() === '') return
    void submit()
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={0} onKeyDown={onKeyDown}>
      <Form id="formAIChat" onSubmit={(e) => { void submit(e) }}>
        <FormComposeBox
          id={MESSAGE_ID}
          control={control}
          name="message"
          label="Message"
          placeholder="Ask a question about Catholic Connect..."
          rows={3}
          maxLength={AI_CHAT_FIELD_LIMITS.message}
          showCount
          hint={SEND_HINT}
          disabled={disabled}
          actions={actions}
          submitId="btnSendAIChat"
          submitLabel="Send"
          submitLoading={isSubmitting}
        />
      </Form>
    </Stack>
  )
  //#endregion
}

import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Button, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useRenameAIChatConversation } from '../hooks/useAIAssistant'
import type { AIChatConversationSummary, AIChatRenameFormValues } from '../types/AIAssistant.types'
import { AI_CHAT_FIELD_LIMITS, aiChatTitleSchema } from '../validators/AIAssistant.validator'

interface AIChatRenameFormProps {
  conversation: AIChatConversationSummary
  pageTitle: string
  onClose: () => void
}

/** The title box of the dialog; a refusal of the API stays in the form. */
function AIChatRenameForm({ conversation, pageTitle, onClose }: AIChatRenameFormProps) {
  //#region Hooks
  const rename = useRenameAIChatConversation()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<AIChatRenameFormValues>({ resolver: zodResolver(aiChatTitleSchema), defaultValues: { title: conversation.title } })
  //#endregion

  //#region Handlers
  const onValid = async (values: AIChatRenameFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await rename.mutateAsync({ id: conversation.id, title: values.title.trim() }))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<AIChatRenameFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formRenameAIChat" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextField control={control} id="txtAIChatTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={AI_CHAT_FIELD_LIMITS.title} />
      <FormRequiredNote id="txtAIChatTitleRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button id="btnSaveAIChatTitle" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button id="btnCancelAIChatTitle" variant="outline" disabled={isSubmitting} onClick={onClose}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface AIChatRenameDialogProps {
  /** The conversation to rename; null keeps the dialog closed. */
  conversation: AIChatConversationSummary | null
  pageTitle: string
  onClose: () => void
}

/** "Rename Conversation": a small dialog with the title box (1 to 200 characters); the API checks the conversation is the person's. */
export function AIChatRenameDialog({ conversation, pageTitle, onClose }: AIChatRenameDialogProps) {
  //#region Render
  return (
    <Modal id="dlgRenameAIChat" open={conversation !== null} onClose={onClose} title="Rename Conversation" size="sm">
      {conversation !== null && <AIChatRenameForm key={conversation.id} conversation={conversation} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
  //#endregion
}

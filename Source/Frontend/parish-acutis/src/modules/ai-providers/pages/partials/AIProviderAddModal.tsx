import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useAddAIProvider } from '../../hooks/useAIProviders'
import type { AIProviderAddFormValues } from '../../types/AIProvider.types'
import { emptyAIProviderAdd, toProviderAddInput } from '../../utils/aiProviderUtils'
import { AI_PROVIDER_FIELD_LIMITS, aiProviderAddSchema } from '../../validators/AIProvider.validator'

interface ProviderAddFormProps {
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog: the name, the code and the https base URL of an OpenAI-compatible provider. A refused save (code in use, address not allowed) stays in the form. */
function ProviderAddForm({ pageTitle, onClose }: ProviderAddFormProps) {
  //#region Hooks
  const add = useAddAIProvider()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<AIProviderAddFormValues>({ resolver: zodResolver(aiProviderAddSchema), defaultValues: emptyAIProviderAdd() })
  //#endregion

  //#region Handlers
  const handleValid = async (values: AIProviderAddFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await add.mutateAsync(toProviderAddInput(values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<AIProviderAddFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formAIProviderAdd" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextField id="txtNewProviderName" control={control} name="name" label="Name" required autoFocus placeholder="Enter name" maxLength={AI_PROVIDER_FIELD_LIMITS.providerName} autoComplete="off" />
      <FormTextField
        id="txtNewProviderCode"
        control={control}
        name="code"
        label="Code"
        required
        placeholder="Enter code"
        maxLength={AI_PROVIDER_FIELD_LIMITS.providerCode}
        autoComplete="off"
        hint="Lowercase letters, digits and hyphens, for example xai. It cannot be changed after saving."
      />
      <FormTextField
        id="txtNewProviderBaseUrl"
        control={control}
        name="baseUrl"
        label="Base URL"
        required
        placeholder="Enter base URL"
        maxLength={AI_PROVIDER_FIELD_LIMITS.baseUrl}
        autoComplete="off"
        hint="The https address of an OpenAI-compatible API, including its version path, for example https://api.x.ai/v1."
      />
      <FormRequiredNote id="txtNewProviderRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveNewAIProvider" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelNewAIProvider" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface AIProviderAddModalProps {
  open: boolean
  pageTitle: string
  onClose: () => void
}

/** "Add AI Provider": an OpenAI-compatible provider (xAI Grok, Groq and the like) with its https base URL; the form starts empty every time the dialog opens. */
export function AIProviderAddModal({ open, pageTitle, onClose }: AIProviderAddModalProps) {
  //#region Render
  return (
    <Modal id="dlgAIProviderAdd" open={open} onClose={onClose} title="Add AI Provider">
      {open ? <ProviderAddForm pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}

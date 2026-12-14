import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Fact } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useUpdateAIKey } from '../../hooks/useAIKeys'
import type { AIKeyRow, AIPlatformKeyFormValues } from '../../types/AIKey.types'
import { toKeyEditFormValues, toKeyUpdateInput } from '../../utils/aiKeyUtils'
import { AI_KEY_FIELD_LIMITS, aiKeyEditSchema } from '../../validators/AIKey.validator'
import { AIKeyLimitFields } from './AIKeyLimitFields'

interface KeyEditFormProps {
  /** The key being edited: its provider is shown read-only and its label, limit and models fill the fields. */
  row: AIKeyRow
  pageTitle: string
  onClose: () => void
}

/**
 * The fields of the dialog: the provider (read-only), the label, the API key (optional and write-only) and the limit and models of the key, filled from the row. A save replaces the limit and the models (an empty
 * limit removes the limit, no models and no new model codes means every model of the provider) and changes the label; a typed API key replaces the stored key, a blank one keeps it. The typed key is cleared after
 * every attempt, so it never stays in the form, and is never shown back. A refused save (label in use, model refused) stays in the form with the API's message.
 */
function KeyEditForm({ row, pageTitle, onClose }: KeyEditFormProps) {
  //#region Hooks
  const update = useUpdateAIKey()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<AIPlatformKeyFormValues>({ resolver: zodResolver(aiKeyEditSchema), defaultValues: toKeyEditFormValues(row) })
  //#endregion

  //#region Functions
  const keptModelIds = useMemo(() => row.models.map((model) => model.modelId), [row.models])
  //#endregion

  //#region Handlers
  const handleValid = async (values: AIPlatformKeyFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await update.mutateAsync(toKeyUpdateInput(row.id, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    } finally {
      setValue('apiKey', '')
    }
  }

  const handleInvalid = (errors: FieldErrors<AIPlatformKeyFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formAIKeyEdit" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Fact id="txtKeyEditProvider" label="Provider" value={row.providerName} />
      <FormTextField id="txtKeyEditLabel" control={control} name="label" label="Label" required autoFocus placeholder="Enter label" maxLength={AI_KEY_FIELD_LIMITS.label} autoComplete="off" hint="A name staff recognize the key by. It must be new for the provider." />
      <FormTextField
        id="txtKeyEditValue"
        control={control}
        name="apiKey"
        label="API Key"
        type="password"
        placeholder="Leave blank to keep the current key"
        autoComplete="new-password"
        maxLength={AI_KEY_FIELD_LIMITS.apiKey}
        hint={row.last4 ? `Current key ends with ${row.last4}. Write-only: a new key is encrypted by the server and never shown again.` : 'Write-only: a new key is encrypted by the server and never shown again.'}
      />
      <AIKeyLimitFields control={control} setValue={setValue} providerId={idToText(row.providerId)} keptModelIds={keptModelIds} pageTitle={pageTitle} />
      <FormRequiredNote id="txtKeyEditRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveAIKeyEdit" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelAIKeyEdit" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface AIKeyEditModalProps {
  /** The key to edit, or null while the dialog is closed. */
  row: AIKeyRow | null
  pageTitle: string
  onClose: () => void
}

/**
 * "Edit Key": changes the whole key except its provider: the label, the API key (optional), the token limit and the models. The provider cannot be changed because the models and the linked customers depend
 * on it. The limit belongs to the key, so a platform key's limit is shared by every customer linked to it. The form is built only while the dialog is open, so it always starts from the current row and a typed key
 * never outlives it.
 */
export function AIKeyEditModal({ row, pageTitle, onClose }: AIKeyEditModalProps) {
  //#region Render
  return (
    <Modal
      id="dlgAIKeyEdit"
      open={row !== null}
      onClose={onClose}
      title="Edit Key"
      description="The provider cannot be changed. Saving replaces the token limit and the models of this key. A platform key's limit is shared by every customer linked to it."
    >
      {row ? <KeyEditForm row={row} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}

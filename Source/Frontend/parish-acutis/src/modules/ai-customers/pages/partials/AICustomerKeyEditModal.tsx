import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormTextField } from '@app/components/formControls'
import { Fact } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useUpdateAICustomerKey } from '../../hooks/useAICustomers'
import type { AICustomerKeyFormValues, AICustomerKeyRow } from '../../types/AICustomer.types'
import { toKeyEditFormValues, toKeyUpdateInput } from '../../utils/aiCustomerUtils'
import { AI_CUSTOMER_FIELD_LIMITS, aiCustomerKeyEditSchema } from '../../validators/AICustomer.validator'
import { AICustomerKeyLimitFields } from './AICustomerKeyLimitFields'

interface KeyEditFormProps {
  /** The saved own key being edited: its provider is shown read-only and its label, limit and models fill the fields. */
  row: AICustomerKeyRow
  /** The id of the key (a saved key always has one). */
  keyId: number
  pageTitle: string
  onClose: () => void
}

/**
 * The fields of the dialog: the provider (read-only), the label, the API key (optional and write-only) and the limit and models of the key, filled from the row. A save replaces the limit and the models (an empty
 * limit removes the limit, no models and no new model codes means every model of the provider) and changes the label (empty = the default label); a typed API key replaces the stored key, a blank one keeps it.
 * The typed key is cleared after every attempt, so it never stays in the form, and is never shown back. A refused save stays in the form with the API's message.
 */
function KeyEditForm({ row, keyId, pageTitle, onClose }: KeyEditFormProps) {
  //#region Hooks
  const update = useUpdateAICustomerKey()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<AICustomerKeyFormValues>({ resolver: zodResolver(aiCustomerKeyEditSchema), defaultValues: toKeyEditFormValues(row) })
  //#endregion

  //#region Handlers
  const handleValid = async (values: AICustomerKeyFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await update.mutateAsync(toKeyUpdateInput(keyId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    } finally {
      setValue('apiKey', '')
    }
  }

  const handleInvalid = (errors: FieldErrors<AICustomerKeyFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formAICustomerKeyEdit" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Fact id="txtAICustomerKeyEditProvider" label="Provider" value={row.providerName} />
      <FormTextField id="txtAICustomerKeyEditLabel" control={control} name="label" label="Label" autoFocus placeholder="Enter label" maxLength={AI_CUSTOMER_FIELD_LIMITS.keyLabel} autoComplete="off" hint="Leave empty to use the default label." />
      <FormTextField
        id="txtAICustomerKeyEditValue"
        control={control}
        name="apiKey"
        label="API Key"
        type="password"
        placeholder="Leave blank to keep the current key"
        autoComplete="new-password"
        maxLength={AI_CUSTOMER_FIELD_LIMITS.apiKey}
        hint={row.last4 ? `Current key ends with ${row.last4}. Write-only: a new key is encrypted by the server and never shown again.` : 'Write-only: a new key is encrypted by the server and never shown again.'}
      />
      <AICustomerKeyLimitFields control={control} setValue={setValue} providerId={idToText(row.providerId)} keptModelIds={row.modelIds} pageTitle={pageTitle} />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveAICustomerKeyEdit" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelAICustomerKeyEdit" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface AICustomerKeyEditModalProps {
  /** The saved own key to edit, or null while the dialog is closed. */
  row: AICustomerKeyRow | null
  pageTitle: string
  onClose: () => void
}

/**
 * "Edit Key": changes the whole saved own key of the customer except its provider: the label, the API key (optional), the token limit and the models. The provider cannot be changed because the models depend on it.
 * The form is built only while the dialog is open, so it always starts from the current row and a typed key never outlives it.
 */
export function AICustomerKeyEditModal({ row, pageTitle, onClose }: AICustomerKeyEditModalProps) {
  //#region Render
  return (
    <Modal id="dlgAICustomerKeyEdit" open={row !== null} onClose={onClose} title="Edit Key" description="The provider cannot be changed. Saving replaces the token limit and the models of this key.">
      {row?.keyId ? <KeyEditForm row={row} keyId={row.keyId} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}

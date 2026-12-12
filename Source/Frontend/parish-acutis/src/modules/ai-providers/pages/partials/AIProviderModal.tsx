import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSwitch, FormTextField } from '@app/components/formControls'
import { Fact } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUpdateAIProvider } from '../../hooks/useAIProviders'
import type { AIProviderFormValues, AIProviderRow } from '../../types/AIProvider.types'
import { aiProviderKindLabel, toProviderFormValues, toProviderInput } from '../../utils/aiProviderUtils'
import { AI_PROVIDER_FIELD_LIMITS, aiProviderSchema } from '../../validators/AIProvider.validator'

interface ProviderFormProps {
  row: AIProviderRow
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog: the name, the base URL and the active flag. The code and the kind are fixed. A refused save stays in the form. */
function ProviderForm({ row, pageTitle, onClose }: ProviderFormProps) {
  //#region Hooks
  const update = useUpdateAIProvider()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<AIProviderFormValues>({ resolver: zodResolver(aiProviderSchema), defaultValues: toProviderFormValues(row) })
  //#endregion

  //#region Handlers
  const handleValid = async (values: AIProviderFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await update.mutateAsync(toProviderInput(row.id, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<AIProviderFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formAIProvider" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Fact id="txtProviderCode" label="Code" value={row.code} />
      <Fact id="txtProviderKind" label="Kind" value={aiProviderKindLabel(row.kind)} />
      <FormTextField id="txtProviderName" control={control} name="name" label="Name" required autoFocus placeholder="Enter name" maxLength={AI_PROVIDER_FIELD_LIMITS.providerName} autoComplete="off" />
      <FormTextField id="txtProviderBaseUrl" control={control} name="baseUrl" label="Base URL" placeholder="Enter base URL" maxLength={AI_PROVIDER_FIELD_LIMITS.baseUrl} autoComplete="off" hint="The address the provider is called at. Leave empty to use the built-in address of the provider." />
      <FormSwitch id="chkProviderActive" control={control} name="isActive" label="Active" description="A provider that is not active cannot be chosen for a key." />
      <FormRequiredNote id="txtProviderRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveAIProvider" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelAIProvider" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface AIProviderModalProps {
  /** The provider to edit; the dialog is closed when there is none. */
  row: AIProviderRow | null
  pageTitle: string
  onClose: () => void
}

/** "Edit AI Provider": the name, the base URL and the active flag of a provider. */
export function AIProviderModal({ row, pageTitle, onClose }: AIProviderModalProps) {
  //#region Render
  return (
    <Modal id="dlgAIProvider" open={row !== null} onClose={onClose} title="Edit AI Provider">
      {row ? <ProviderForm key={row.id} row={row} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}

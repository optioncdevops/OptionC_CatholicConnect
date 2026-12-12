import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSelect, FormSwitch, FormTextField } from '@app/components/formControls'
import { Fact, Show } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useAIProviderCatalog, useCreateAIModel, useUpdateAIModel } from '../../hooks/useAIProviders'
import type { AIModelFormValues, AIModelRow } from '../../types/AIProvider.types'
import { AI_MODEL_SIZE_OPTIONS, emptyAIModel, providerOptions, toModelCreateInput, toModelFormValues, toModelUpdateInput } from '../../utils/aiProviderUtils'
import { AI_PROVIDER_FIELD_LIMITS, aiModelSchema } from '../../validators/AIProvider.validator'

interface ModelFormProps {
  /** The model to edit; undefined for an add. */
  row?: AIModelRow
  /** The provider an add starts with (the provider filter of the list). */
  providerId?: number
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog. The provider and the code are chosen on an add and shown read-only on an edit (the code cannot change). A refused save stays in the form. */
function ModelForm({ row, providerId, pageTitle, onClose }: ModelFormProps) {
  //#region Hooks
  const isEdit = row !== undefined
  const providers = useAIProviderCatalog()
  const create = useCreateAIModel()
  const update = useUpdateAIModel()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<AIModelFormValues>({
    resolver: zodResolver(aiModelSchema({ isEdit })),
    defaultValues: row ? toModelFormValues(row) : emptyAIModel(providerId),
  })
  //#endregion

  //#region Handlers
  const handleValid = async (values: AIModelFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, row ? await update.mutateAsync(toModelUpdateInput(row.id, values)) : await create.mutateAsync(toModelCreateInput(values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<AIModelFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formAIModel" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormGrid cols={2}>
        <Show
          when={isEdit}
          fallback={
            <>
              <FormSelect
                id="ddlModelProvider"
                control={control}
                name="providerId"
                label="Provider"
                required
                placeholder="Select provider"
                loading={providers.isLoading}
                loadError={providers.error ? errorMessage(providers.error) : undefined}
                options={providerOptions(providers.data ?? [])}
              />
              <FormTextField id="txtModelCode" control={control} name="modelCode" label="Model Code" required autoFocus placeholder="Enter model code" maxLength={AI_PROVIDER_FIELD_LIMITS.modelCode} autoComplete="off" hint="The code the provider uses for the model. It cannot be changed after saving." />
            </>
          }
        >
          <Fact id="txtModelProvider" label="Provider" value={row?.providerName} />
          <Fact id="txtModelCodeFixed" label="Model Code" value={row?.modelCode} />
        </Show>
        <FormTextField id="txtModelDisplayName" control={control} name="displayName" label="Display Name" required autoFocus={isEdit} placeholder="Enter display name" maxLength={AI_PROVIDER_FIELD_LIMITS.modelName} autoComplete="off" />
        <FormTextField id="txtModelContextWindow" control={control} name="contextWindow" label="Context Window" placeholder="Enter context window" inputFormat="digits" hint="The most tokens the model reads at once." />
        <FormTextField id="txtModelMaxOutput" control={control} name="maxOutputTokens" label="Max Output Tokens" placeholder="Enter max output tokens" inputFormat="digits" hint="The most tokens the model writes in one answer." />
        <FormSelect id="ddlModelSize" control={control} name="sizeTier" label="Size" clearable={false} searchable={false} placeholder="Select size" options={[...AI_MODEL_SIZE_OPTIONS]} hint="Small, medium or large. Customers and chat users see it next to the model name." />
        <FormSwitch id="chkModelSupportsTools" control={control} name="supportsTools" label="Supports Tools" />
        <FormSwitch id="chkModelSupportsStreaming" control={control} name="supportsStreaming" label="Supports Streaming" />
        <FormSwitch id="chkModelSupportsCaching" control={control} name="supportsCaching" label="Supports Caching" />
        <FormSwitch id="chkModelSupportsThinking" control={control} name="supportsThinking" label="Supports Thinking" />
        <FormSwitch id="chkModelActive" control={control} name="isActive" label="Active" description="A model that is not active cannot be chosen." />
      </FormGrid>
      <FormRequiredNote id="txtModelRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveAIModel" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelAIModel" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface AIModelModalProps {
  open: boolean
  /** The model to edit; undefined for an add. */
  row?: AIModelRow
  /** The provider an add starts with. */
  providerId?: number
  pageTitle: string
  onClose: () => void
}

/** "Add AI Model" / "Edit AI Model": the display name, the capabilities, the token limits and the active flag of a model. */
export function AIModelModal({ open, row, providerId, pageTitle, onClose }: AIModelModalProps) {
  //#region Render
  return (
    <Modal id="dlgAIModel" open={open} onClose={onClose} title={row ? 'Edit AI Model' : 'Add AI Model'} size="lg">
      <ModelForm key={row ? String(row.id) : 'new'} row={row} providerId={providerId} pageTitle={pageTitle} onClose={onClose} />
    </Modal>
  )
  //#endregion
}

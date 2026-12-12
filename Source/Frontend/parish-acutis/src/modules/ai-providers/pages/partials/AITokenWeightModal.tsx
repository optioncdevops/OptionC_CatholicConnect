import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSelect, FormTextField, type Option } from '@app/components/formControls'
import { Fact, Show } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useSaveAITokenWeight } from '../../hooks/useAIProviders'
import type { AITokenWeightFormValues, AITokenWeightRow } from '../../types/AIProvider.types'
import { aiWeightScopeText, emptyAITokenWeight, toWeightFormValues, toWeightInput } from '../../utils/aiProviderUtils'
import { AI_PROVIDER_FIELD_LIMITS, aiTokenWeightSchema } from '../../validators/AIProvider.validator'

interface WeightFormProps {
  /** The weight row to edit (the default row or a model row); undefined for a new model weight. */
  row?: AITokenWeightRow
  /** The models that have no weight row of their own yet (the model select of an add). */
  modelChoices: readonly Option[]
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog: the model (chosen on an add, read-only on an edit) and the four weights (0 to 10, up to four decimals). A refused save stays in the form. */
function WeightForm({ row, modelChoices, pageTitle, onClose }: WeightFormProps) {
  //#region Hooks
  const isAdd = row === undefined
  const save = useSaveAITokenWeight()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<AITokenWeightFormValues>({
    resolver: zodResolver(aiTokenWeightSchema(isAdd)),
    defaultValues: row ? toWeightFormValues(row) : emptyAITokenWeight(),
  })
  //#endregion

  //#region Handlers
  const handleValid = async (values: AITokenWeightFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toWeightInput(row ? row.modelId : toPositiveInt(values.modelId) ?? null, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<AITokenWeightFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formAITokenWeight" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Show
        when={isAdd}
        fallback={<Fact id="txtWeightScope" label="Model" value={row ? aiWeightScopeText(row) : undefined} />}
      >
        <FormSelect id="ddlWeightModel" control={control} name="modelId" label="Model" required placeholder="Select model" options={[...modelChoices]} />
      </Show>
      <FormGrid cols={2}>
        <FormTextField id="txtWeightInput" control={control} name="inputWeight" label="Input Weight" required autoFocus={!isAdd} placeholder="Enter input weight" validationRule="decimalOnly" decimalPlaces={AI_PROVIDER_FIELD_LIMITS.weightScale} inputMode="decimal" autoComplete="off" hint="How much one input token counts toward a token limit." />
        <FormTextField id="txtWeightOutput" control={control} name="outputWeight" label="Output Weight" required placeholder="Enter output weight" validationRule="decimalOnly" decimalPlaces={AI_PROVIDER_FIELD_LIMITS.weightScale} inputMode="decimal" autoComplete="off" hint="How much one output token counts toward a token limit." />
        <FormTextField id="txtWeightCacheWrite" control={control} name="cacheWriteWeight" label="Cache Write Weight" required placeholder="Enter cache write weight" validationRule="decimalOnly" decimalPlaces={AI_PROVIDER_FIELD_LIMITS.weightScale} inputMode="decimal" autoComplete="off" hint="How much one token written to the cache counts toward a token limit." />
        <FormTextField id="txtWeightCacheRead" control={control} name="cacheReadWeight" label="Cache Read Weight" required placeholder="Enter cache read weight" validationRule="decimalOnly" decimalPlaces={AI_PROVIDER_FIELD_LIMITS.weightScale} inputMode="decimal" autoComplete="off" hint="How much one cached token read counts toward a token limit." />
      </FormGrid>
      <FormRequiredNote id="txtWeightRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveAITokenWeight" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelAITokenWeight" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface AITokenWeightModalProps {
  open: boolean
  /** The weight row to edit; undefined for a new model weight. */
  row?: AITokenWeightRow
  modelChoices: readonly Option[]
  pageTitle: string
  onClose: () => void
}

/** "Edit AI Token Weight" / "Add AI Token Weight": how much each kind of token counts toward a token limit, for one model or as the default of every model. */
export function AITokenWeightModal({ open, row, modelChoices, pageTitle, onClose }: AITokenWeightModalProps) {
  //#region Render
  return (
    <Modal id="dlgAITokenWeight" open={open} onClose={onClose} title={row ? 'Edit AI Token Weight' : 'Add AI Token Weight'} size="lg">
      <WeightForm key={row ? String(row.id) : 'new'} row={row} modelChoices={modelChoices} pageTitle={pageTitle} onClose={onClose} />
    </Modal>
  )
  //#endregion
}

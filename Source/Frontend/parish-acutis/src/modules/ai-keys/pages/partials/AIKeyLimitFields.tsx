import { useEffect, useMemo } from 'react'
import { useWatch, type Control, type UseFormSetValue } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { FormMultiSelect, FormSelect, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useAIKeyProviderModels } from '../../hooks/useAIKeys'
import type { AIPlatformKeyFormValues } from '../../types/AIKey.types'
import { AI_KEY_LIMIT_PERIOD_OPTIONS, hasKeyLimit, keyModelOptions, modelLabelHasCode } from '../../utils/aiKeyUtils'
import { AI_KEY_FIELD_LIMITS, aiKeyModelCodeError } from '../../validators/AIKey.validator'

/** No model is kept: the default of `keptModelIds` (one array, so the memo of the options does not change on every render). */
const NO_KEPT_MODELS: readonly number[] = []

export interface AIKeyLimitFieldsProps {
  control: Control<AIPlatformKeyFormValues>
  setValue: UseFormSetValue<AIPlatformKeyFormValues>
  /** The provider of the key as text (the select's value, or the saved key's provider): the models listed are the ones of this provider. */
  providerId: string
  /** The ids of the models the key already has (Edit Key): they stay listed even when a model is no longer active. */
  keptModelIds?: readonly number[]
  pageTitle: string
  /** Puts the cursor in the Token Limit field, the first text field of these (the dialog that has no text field before them). */
  autoFocusFirst?: boolean
}

/**
 * The limit and models fields of a platform key dialog: Models (one creatable multi-select: the active models of the provider are the options, a code typed for a model that is not in the list is added
 * as a new model that the API creates for the provider; empty = every model of the provider), Token Limit (empty or 0 = no limit; it belongs to the key and is shared by every customer linked to it) and
 * Limit Period (Total or Monthly, used only when a limit is typed). When the provider changes, a chosen model that does not belong to it is dropped.
 */
export function AIKeyLimitFields({ control, setValue, providerId, keptModelIds = NO_KEPT_MODELS, pageTitle, autoFocusFirst }: AIKeyLimitFieldsProps) {
  //#region Hooks
  const providerNumber = toPositiveInt(providerId) ?? 0
  const models = useAIKeyProviderModels(providerNumber)
  const [modelIds, tokenLimit] = useWatch({ control, name: ['modelIds', 'tokenLimit'] })
  //#endregion

  //#region Functions
  const options = useMemo(() => keyModelOptions(models.data ?? [], keptModelIds), [models.data, keptModelIds])
  const settled = providerNumber > 0 && models.isSuccess && !models.isFetching
  //#endregion

  //#region Effects
  // A chosen model must belong to the chosen provider: once its models are known, a model of another provider is dropped.
  useEffect(() => {
    if (!settled) return
    const kept = modelIds.filter((modelId) => options.some((option) => option.value === modelId))
    if (kept.length !== modelIds.length) setValue('modelIds', kept, { shouldDirty: true })
  }, [settled, options, modelIds, setValue])
  //#endregion

  //#region Render
  return (
    <>
      <FormMultiSelect
        id="ddlAIKeyModels"
        control={control}
        name="modelIds"
        label="Models"
        placeholder="All Models"
        disabled={providerNumber === 0}
        loading={providerNumber > 0 && models.isFetching}
        options={options}
        createdName="newModelCodes"
        createLabel="model"
        createValidate={aiKeyModelCodeError}
        createMaxLength={AI_KEY_FIELD_LIMITS.modelCode}
        createMatches={modelLabelHasCode}
        hint={providerNumber === 0 ? 'Select a provider first.' : 'Pick the models this key was bought for, or type a new model code and add it. Leave empty to allow every model of the provider.'}
      />
      <Show when={models.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(models.error)}</Alert>
      </Show>
      <FormTextField
        id="txtAIKeyTokenLimit"
        control={control}
        name="tokenLimit"
        label="Token Limit"
        autoFocus={autoFocusFirst}
        placeholder="Enter token limit"
        inputFormat="digits"
        maxLength={AI_KEY_FIELD_LIMITS.tokenLimitDigits}
        autoComplete="off"
        hint="The most tokens this key may use, shared by every customer linked to it. Leave empty or enter 0 for no limit."
      />
      <FormSelect
        id="ddlAIKeyLimitPeriod"
        control={control}
        name="limitPeriod"
        label="Limit Period"
        clearable={false}
        searchable={false}
        placeholder="Select limit period"
        disabled={!hasKeyLimit(tokenLimit)}
        options={[...AI_KEY_LIMIT_PERIOD_OPTIONS]}
        hint="Total counts once and never refills; Monthly refills each month. Used only when a limit is entered."
      />
    </>
  )
  //#endregion
}

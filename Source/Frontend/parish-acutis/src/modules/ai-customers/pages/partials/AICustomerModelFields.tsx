import { useEffect, useMemo } from 'react'
import { useWatch, type Control, type UseFormSetValue } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { FormMultiSelect, FormSelect, FormSpan } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import { idToText } from '@app/utilities/valueConvert'
import { useAIAccountModelOptions } from '../../hooks/useAICustomers'
import type { AICustomerFormValues, AICustomerKeyRow } from '../../types/AICustomer.types'
import { defaultModelChoiceOptions, modelChoiceOptions, modelOptionQueryOf, providerNamesOf } from '../../utils/aiCustomerUtils'

export interface AICustomerModelFieldsProps {
  control: Control<AICustomerFormValues>
  setValue: UseFormSetValue<AICustomerFormValues>
  /** The rows of the keys table (saved and pending): their providers decide which models are listed. */
  rows: AICustomerKeyRow[]
  /** The customer on an edit; undefined on an add. */
  accountId?: number
  /** True once the keys of the customer are known (always true on an add): the chosen models are checked against the keys only then. */
  keysReady: boolean
  pageTitle: string
}

/**
 * The Models and Default Model fields of the Key section, drawn inside its grid. The models are the active ones of the providers of ALL the keys of the table (saved usable keys, and on the Add page
 * the pending ones); nothing chosen means every model of those providers. The Default Model select lists the chosen models and stays off while none is chosen (the API takes a default only from a chosen
 * list). When the key set changes, a chosen model whose provider no longer has a key is dropped, and removing the default model from the choice clears the default. With no key in the table both fields are off.
 */
export function AICustomerModelFields({ control, setValue, rows, accountId, keysReady, pageTitle }: AICustomerModelFieldsProps) {
  //#region Hooks
  const hasKey = rows.length > 0
  const options = useAIAccountModelOptions(modelOptionQueryOf(accountId, rows), hasKey)
  const [modelIds, defaultModelId] = useWatch({ control, name: ['modelIds', 'defaultModelId'] })
  //#endregion

  //#region Functions
  const providerNames = useMemo(() => providerNamesOf(rows), [rows])
  const optionModels = useMemo(() => options.data ?? [], [options.data])
  // The options answer for the current key set only once the keys are known and the options are fetched (or there is no key at all).
  const settled = keysReady && (!hasKey || (options.isSuccess && !options.isFetching))
  //#endregion

  //#region Effects
  // A chosen model must belong to a provider that still has a key: after a key is removed, disabled or unlinked its models are dropped.
  useEffect(() => {
    if (!settled) return
    const allowedIds = hasKey ? optionModels.map((model) => idToText(model.id)) : []
    const kept = modelIds.filter((modelId) => allowedIds.includes(modelId))
    if (kept.length !== modelIds.length) setValue('modelIds', kept, { shouldDirty: true })
  }, [settled, hasKey, optionModels, modelIds, setValue])

  // The default model must be one of the chosen models.
  useEffect(() => {
    if (defaultModelId !== '' && !modelIds.includes(defaultModelId)) setValue('defaultModelId', '', { shouldDirty: true })
  }, [modelIds, defaultModelId, setValue])
  //#endregion

  //#region Render
  return (
    <>
      <FormSpan span={2}>
        <FormMultiSelect
          id="ddlAIModels"
          control={control}
          name="modelIds"
          label="Models"
          placeholder="All Models"
          disabled={!hasKey}
          loading={hasKey && options.isFetching}
          options={modelChoiceOptions(optionModels, providerNames)}
          hint={hasKey ? 'Leave empty to allow every model of the providers of the keys.' : 'Add a key first.'}
        />
      </FormSpan>
      <FormSelect
        id="ddlAIDefaultModel"
        control={control}
        name="defaultModelId"
        label="Default Model"
        placeholder="Provider default"
        searchable={false}
        disabled={!hasKey || modelIds.length === 0}
        options={defaultModelChoiceOptions(optionModels, modelIds, providerNames)}
        hint="The model chat users start with. Choose models first; leave empty to let the platform decide."
      />
      <Show when={options.error}>
        <FormSpan>
          <Alert tone="danger" title={pageTitle}>{errorMessage(options.error)}</Alert>
        </FormSpan>
      </Show>
    </>
  )
  //#endregion
}

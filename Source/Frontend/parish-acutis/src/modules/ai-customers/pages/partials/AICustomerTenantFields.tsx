import { useMemo, useState } from 'react'
import { Show } from '@app/components/layout'
import { useController, useWatch, type Control } from 'react-hook-form'
import { FormRadioGroup, Select, type Option } from '@app/components/formControls'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useAIDioceses, useAIParishes } from '../../hooks/useAICustomers'
import type { AICustomerFormValues } from '../../types/AICustomer.types'
import { AI_CUSTOMER_TENANT_TYPE_OPTIONS, dioceseOptions, parishOptions } from '../../utils/aiCustomerUtils'
import { AI_CUSTOMER_PARISH_TENANT_TYPE } from '../../validators/AICustomer.validator'

/** How many parishes the parish select asks for at a time; the person narrows the list by typing (the API searches on the server). */
const PARISH_CHOICE_PAGE_SIZE = 20

/** The sort key the Parish API whitelists for the parish name. */
const PARISH_SORT_KEY = 'name'

/**
 * The kind of customer and its diocese or parish (an add only; the edit form shows them read-only). A parish customer picks the diocese first, then the parish: the parish list is the
 * diocese's parishes, searched on the server as the person types (debounced). The chosen parish stays in the list when the typed text changes, so its name does not disappear.
 */
export function AICustomerTenantFields({ control }: { control: Control<AICustomerFormValues> }) {
  //#region Hooks
  const tenantType = useWatch({ control, name: 'tenantType' })
  const dioceseField = useController({ control, name: 'dioceseId' })
  const parishField = useController({ control, name: 'parishId' })
  const dioceses = useAIDioceses()
  //#endregion

  //#region States
  const [parishSearch, setParishSearch] = useState('')
  const [chosenParish, setChosenParish] = useState<Option | null>(null)
  //#endregion

  //#region Functions
  const isParish = tenantType === AI_CUSTOMER_PARISH_TENANT_TYPE
  const dioceseId = toPositiveInt(dioceseField.field.value)
  const debouncedSearch = useDebounce(parishSearch, appConfig.searchDebounceMs)
  const parishes = useAIParishes({ pageNumber: 1, pageSize: PARISH_CHOICE_PAGE_SIZE, search: debouncedSearch || undefined, sortBy: PARISH_SORT_KEY, dioceseId }, isParish && dioceseId !== undefined)
  const parishChoices = useMemo(() => {
    const found = parishOptions(parishes.data ?? [])
    return chosenParish && !found.some((option) => option.value === chosenParish.value) ? [chosenParish, ...found] : found
  }, [parishes.data, chosenParish])
  //#endregion

  //#region Handlers
  /** A new diocese empties the parish (the parish belongs to the old one). */
  const handleDioceseChange = (value: string | null) => {
    dioceseField.field.onChange(value ?? '')
    parishField.field.onChange('')
    setChosenParish(null)
    setParishSearch('')
  }

  const handleParishChange = (value: string | null) => {
    parishField.field.onChange(value ?? '')
    setChosenParish(parishChoices.find((option) => option.value === value) ?? null)
  }
  //#endregion

  //#region Render
  return (
    <>
      <FormRadioGroup id="rdoTenantType" control={control} name="tenantType" legend="Customer Type" required inline fieldAligned options={[...AI_CUSTOMER_TENANT_TYPE_OPTIONS]} />
      <Select
        id="ddlDiocese"
        label="Diocese"
        required
        placeholder="Select diocese"
        value={dioceseField.field.value}
        loading={dioceses.isLoading}
        options={dioceseOptions(dioceses.data ?? [])}
        error={dioceseField.fieldState.error?.message}
        onChange={handleDioceseChange}
      />
      <Show when={isParish}>
        <Select
          id="ddlParish"
          label="Parish"
          required
          placeholder="Select parish"
          value={parishField.field.value}
          loading={parishes.isFetching}
          disabled={dioceseId === undefined}
          options={parishChoices}
          error={parishField.fieldState.error?.message}
          onSearch={setParishSearch}
          onChange={handleParishChange}
        />
      </Show>
    </>
  )
  //#endregion
}

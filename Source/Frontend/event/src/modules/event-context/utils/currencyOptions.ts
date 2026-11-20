import type { Option } from '@app/components/form'

/** A currency of a select (`Event/GetEventOptions` and `OrganizationProfile/GetOrganizationProfileOptions`): the ISO 4217 code and its English name. */
export interface CurrencyRow {
  code: string
  name: string
}

/** The currencies as the options of a select: the value is the code, the label is `USD - US Dollar`. */
export const toCurrencyOptions = (currencies: readonly CurrencyRow[] | undefined): Option[] =>
  (currencies ?? []).map((currency) => ({ value: currency.code, label: `${currency.code} - ${currency.name}` }))

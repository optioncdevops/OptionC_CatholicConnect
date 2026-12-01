/** The organisation's MattMoney settings (`PaymentSettings/Get`): the Organization Key itself is never returned, only whether one is stored. */
export interface PaymentSettings {
  organizationId: number
  providerOrganizationId: number | null
  hasOrgKey: boolean
  hasAppKey: boolean
  isCardEnabled: boolean
  isAchEnabled: boolean
  settingsUpdatedOn: string | null
}

/** The body of `PaymentSettings/Save`: `orgKey` and `appKey` are write-only, `null` keeps the stored key. */
export interface PaymentSettingsInput {
  providerOrganizationId: number
  orgKey: string | null
  appKey: string | null
  isCardEnabled: boolean
  isAchEnabled: boolean
}

/** The answer of `PaymentSettings/Save`: whether the organisation can now take payments. */
export interface PaymentSettingsSaved {
  outcome: number
  organizationId: number
  canPay: boolean
}

/** The values of the form (the keys typed now; empty keeps the stored one). */
export interface PaymentSettingsFormValues {
  providerOrganizationId: number | undefined
  orgKey: string
  appKey: string
  isCardEnabled: boolean
  isAchEnabled: boolean
}

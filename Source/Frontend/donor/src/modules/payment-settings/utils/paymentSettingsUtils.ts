import type { PaymentSettings, PaymentSettingsFormValues, PaymentSettingsInput } from '../types/PaymentSettings.types'

/** The paths of Payment Settings (Admin menu 225) and of the dashboard Cancel goes back to. */
export const PAYMENT_SETTINGS_PATHS = Object.freeze({ settings: '/payment-settings', dashboard: '/dashboard' } as const)

/** The form of the stored settings: the key field always starts empty (the key is never read back). */
export const toPaymentSettingsForm = (settings: PaymentSettings | undefined): PaymentSettingsFormValues => ({
  providerOrganizationId: settings?.providerOrganizationId ?? undefined,
  orgKey: '',
  appKey: '',
  isCardEnabled: settings?.isCardEnabled ?? false,
  isAchEnabled: settings?.isAchEnabled ?? false,
})

/** The body of Save: an empty key is `null` (the stored key is kept). */
export const toPaymentSettingsInput = (values: PaymentSettingsFormValues): PaymentSettingsInput => {
  const orgKey = values.orgKey.trim()
  const appKey = values.appKey.trim()
  return { providerOrganizationId: values.providerOrganizationId ?? 0, orgKey: orgKey === '' ? null : orgKey, appKey: appKey === '' ? null : appKey, isCardEnabled: values.isCardEnabled, isAchEnabled: values.isAchEnabled }
}

/** "Enabled" / "Disabled" beside a switch. */
export const switchStateText = (enabled: boolean): string => (enabled ? 'Enabled' : 'Disabled')

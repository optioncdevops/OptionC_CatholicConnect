import { z } from 'zod'

/** The limits of Payment Settings: the API's `PaymentSettingsDTOValidator` (`PaymentLimits.OrgKeyMaxLength` 200, `AppKeyMaxLength` 64, the MattMoney id above 0). The API validator is authoritative. */
export const PAYMENT_SETTINGS_LIMITS = Object.freeze({ orgKey: 200, appKey: 64, providerOrganizationIdMin: 1 } as const)

/** The texts of Payment Settings: the API's own texts. */
export const PAYMENT_SETTINGS_MESSAGES = Object.freeze({
  providerOrganizationRequired: 'MattMoney Organization Id Is Required.',
  orgKeyTooLong: `Organization Key Must Be At Most ${String(PAYMENT_SETTINGS_LIMITS.orgKey)} Characters.`,
  /** The hint under Organization Key when one is stored (the key itself is never shown). */
  orgKeySaved: 'A key is saved. Leave empty to keep it.',
  orgKeyMissing: 'No key is saved yet.',
  appKeyTooLong: `Application Key Must Be At Most ${String(PAYMENT_SETTINGS_LIMITS.appKey)} Characters.`,
} as const)

/** The schema of Payment Settings: a MattMoney Organization Id above 0; the Organization Key optional (empty keeps the stored one), at most 200. */
export const paymentSettingsSchema = z.object({
  providerOrganizationId: z
    .number()
    .or(z.undefined())
    .refine((value) => value !== undefined && Number.isInteger(value) && value >= PAYMENT_SETTINGS_LIMITS.providerOrganizationIdMin, PAYMENT_SETTINGS_MESSAGES.providerOrganizationRequired),
  orgKey: z.string().max(PAYMENT_SETTINGS_LIMITS.orgKey, PAYMENT_SETTINGS_MESSAGES.orgKeyTooLong),
  appKey: z.string().max(PAYMENT_SETTINGS_LIMITS.appKey, PAYMENT_SETTINGS_MESSAGES.appKeyTooLong),
  isCardEnabled: z.boolean(),
  isAchEnabled: z.boolean(),
})

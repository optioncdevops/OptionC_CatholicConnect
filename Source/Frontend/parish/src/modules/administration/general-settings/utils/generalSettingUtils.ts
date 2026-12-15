import type { CodeFormat, ParishSetting, ParishSettingFormValues, ParishSettingInput } from '../types/GeneralSetting.types'

/** The two code formats of the Prefix Settings radio (the legacy "Automated Format" / "Enter Manually"). */
export const CODE_FORMAT_OPTIONS: readonly { value: CodeFormat; label: string }[] = [
  { value: 'automatic', label: 'Automated Format' },
  { value: 'manual', label: 'Enter Manually' },
]

/** The nine prefix fields in the order of the form; the first three are the profile ids (15 characters), the rest the registers (5). */
export const PREFIX_FIELDS = ['familyCodePrefix', 'memberCodePrefix', 'staffCodePrefix', 'baptismCodePrefix', 'eucharistCodePrefix', 'confirmationCodePrefix', 'matrimonyCodePrefix', 'anointingCodePrefix', 'bereavementCodePrefix'] as const

/** The profile id prefixes (Family, Member, Staff). */
export const PROFILE_PREFIX_FIELDS = PREFIX_FIELDS.slice(0, 3)

/** The sacramental register prefixes. */
export const REGISTER_PREFIX_FIELDS = PREFIX_FIELDS.slice(3)

/** A new form: automatic ids, nothing typed, the Member Portal updates off. */
export const emptyParishSetting = (): ParishSettingFormValues => ({
  codeFormat: 'automatic',
  familyCodePrefix: '',
  memberCodePrefix: '',
  staffCodePrefix: '',
  baptismCodePrefix: '',
  eucharistCodePrefix: '',
  confirmationCodePrefix: '',
  matrimonyCodePrefix: '',
  anointingCodePrefix: '',
  bereavementCodePrefix: '',
  allowFamilyHeadUpdate: false,
  allowMemberContactUpdate: false,
})

/** Fills the form from the API settings (a missing prefix is an empty field). */
export const toFormValues = (setting: ParishSetting): ParishSettingFormValues => ({
  codeFormat: setting.isAutomaticCode ? 'automatic' : 'manual',
  familyCodePrefix: setting.familyCodePrefix ?? '',
  memberCodePrefix: setting.memberCodePrefix ?? '',
  staffCodePrefix: setting.staffCodePrefix ?? '',
  baptismCodePrefix: setting.baptismCodePrefix ?? '',
  eucharistCodePrefix: setting.eucharistCodePrefix ?? '',
  confirmationCodePrefix: setting.confirmationCodePrefix ?? '',
  matrimonyCodePrefix: setting.matrimonyCodePrefix ?? '',
  anointingCodePrefix: setting.anointingCodePrefix ?? '',
  bereavementCodePrefix: setting.bereavementCodePrefix ?? '',
  allowFamilyHeadUpdate: setting.allowFamilyHeadUpdate,
  allowMemberContactUpdate: setting.allowMemberContactUpdate,
})

/** The body of a save: the switch, the trimmed prefixes for automatic ids only (a manual parish sends none; an empty one means ids without a prefix) and the Member Portal switches. */
export const toInput = (values: ParishSettingFormValues): ParishSettingInput => {
  const automatic = values.codeFormat === 'automatic'
  const input: ParishSettingInput = {
    isAutomaticCode: automatic,
    allowFamilyHeadUpdate: values.allowFamilyHeadUpdate,
    allowMemberContactUpdate: values.allowMemberContactUpdate,
  }
  if (automatic) for (const field of PREFIX_FIELDS) input[field] = values[field].trim()
  return input
}

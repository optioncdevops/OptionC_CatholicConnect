import { describe, expect, it } from 'vitest'
import type { ParishSetting } from '../types/GeneralSetting.types'
import { GENERAL_SETTING_MESSAGES, parishSettingSchema, validateBanner } from '../validators/GeneralSetting.validator'
import { emptyParishSetting, toFormValues, toInput } from './generalSettingUtils'

const setting: ParishSetting = {
  parishId: 1,
  parishCode: 'SM',
  parishName: 'St. Mary',
  isAutomaticCode: true,
  familyCodePrefix: 'SM/FC/',
  memberCodePrefix: 'SM/MC/',
  staffCodePrefix: null,
  baptismCodePrefix: 'BAP',
  eucharistCodePrefix: 'EUC',
  confirmationCodePrefix: 'CF',
  matrimonyCodePrefix: 'MA',
  anointingCodePrefix: 'AOS',
  bereavementCodePrefix: 'BER',
  isMemberRegistrationEnabled: true,
}

describe('toFormValues and toInput', () => {
  it('fills the form from the API settings with an empty field for a missing prefix', () => {
    expect(toFormValues(setting)).toMatchObject({ codeFormat: 'automatic', familyCodePrefix: 'SM/FC/', staffCodePrefix: '', isMemberRegistrationEnabled: true })
    expect(toFormValues({ ...setting, isAutomaticCode: false }).codeFormat).toBe('manual')
  })

  it('sends the trimmed prefixes for automatic ids only', () => {
    const values = { ...toFormValues(setting), staffCodePrefix: ' SM/SC/ ' }
    expect(toInput(values)).toMatchObject({ isAutomaticCode: true, staffCodePrefix: 'SM/SC/', bereavementCodePrefix: 'BER', isMemberRegistrationEnabled: true })
    expect(toInput({ ...values, codeFormat: 'manual' })).toEqual({ isAutomaticCode: false, isMemberRegistrationEnabled: true })
  })

  it('starts a new form with automatic ids and nothing typed', () => {
    expect(emptyParishSetting()).toMatchObject({ codeFormat: 'automatic', familyCodePrefix: '', isMemberRegistrationEnabled: false })
  })
})

describe('parishSettingSchema', () => {
  it('requires every prefix for automatic ids and none for manual ids', () => {
    const automatic = parishSettingSchema.safeParse(emptyParishSetting())
    expect(automatic.success).toBe(false)
    expect(automatic.error?.issues.map((issue) => issue.message)).toContain(GENERAL_SETTING_MESSAGES.profilePrefixRequired)
    expect(automatic.error?.issues).toHaveLength(9)
    expect(parishSettingSchema.safeParse({ ...emptyParishSetting(), codeFormat: 'manual' }).success).toBe(true)
  })

  it('bounds the prefixes to the column sizes', () => {
    const values = { ...toFormValues(setting), staffCodePrefix: 'x'.repeat(16), baptismCodePrefix: 'y'.repeat(6) }
    const messages = parishSettingSchema.safeParse(values).error?.issues.map((issue) => issue.message)
    expect(messages).toEqual([GENERAL_SETTING_MESSAGES.profilePrefixTooLong, GENERAL_SETTING_MESSAGES.registerPrefixTooLong])
  })
})

describe('validateBanner', () => {
  it('accepts a PNG or JPEG within 2 MB and refuses the rest', () => {
    expect(validateBanner(new File(['x'], 'banner.png'))).toBeUndefined()
    expect(validateBanner(new File(['x'], 'banner.JPEG'))).toBeUndefined()
    expect(validateBanner(new File(['x'], 'banner.gif'))).toBe(GENERAL_SETTING_MESSAGES.bannerType)
    expect(validateBanner(new File([new Uint8Array(2 * 1_048_576 + 1)], 'banner.png'))).toBe(GENERAL_SETTING_MESSAGES.bannerSize)
  })
})

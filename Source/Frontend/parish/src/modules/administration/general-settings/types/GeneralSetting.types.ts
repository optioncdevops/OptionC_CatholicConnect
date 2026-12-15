/**
 * The settings of the signed-in user's parish (`ParishSetting/GetSetting`, `setting`): the code format switch, the nine prefixes (null when none is
 * stored) and the two Member Portal switches. A parish without saved settings has automatic ids and no prefix (the API also answers the registration switch,
 * which New Registrations shows and saves since 2026-12-11).
 */
export interface ParishSetting {
  parishId: number
  parishCode: string
  parishName: string
  isAutomaticCode: boolean
  familyCodePrefix: string | null
  memberCodePrefix: string | null
  staffCodePrefix: string | null
  baptismCodePrefix: string | null
  eucharistCodePrefix: string | null
  confirmationCodePrefix: string | null
  matrimonyCodePrefix: string | null
  anointingCodePrefix: string | null
  bereavementCodePrefix: string | null
  /** The Head of Family may update the family's home phone, e-mail and address from Family Profile (off when the parish has no saved settings). */
  allowFamilyHeadUpdate: boolean
  /** A member may update their own mobile number, e-mail and photo from My Profile (off when the parish has no saved settings). */
  allowMemberContactUpdate: boolean
}

/** One banner image of the parish (`ParishSetting/GetSetting`, `banners`): the id the image is fetched and deleted by, the uploaded name and the position. */
export interface BannerImage {
  id: number
  originalFileName: string
  sortOrder: number
}

/** The answer of `ParishSetting/GetSetting`: the settings and the banners in one call. */
export interface ParishSettingDetail {
  setting: ParishSetting
  banners: BannerImage[]
}

/** The body of `ParishSetting/SaveSetting`: the switch, the prefixes (all optional, sent only for automatic ids) and the Member Portal switches. The API knows the parish. */
export interface ParishSettingInput {
  isAutomaticCode: boolean
  familyCodePrefix?: string
  memberCodePrefix?: string
  staffCodePrefix?: string
  baptismCodePrefix?: string
  eucharistCodePrefix?: string
  confirmationCodePrefix?: string
  matrimonyCodePrefix?: string
  anointingCodePrefix?: string
  bereavementCodePrefix?: string
  allowFamilyHeadUpdate: boolean
  allowMemberContactUpdate: boolean
}

/** The code format of the form: the radio value. */
export type CodeFormat = 'automatic' | 'manual'

/** The values of the settings form: the radio as text, every prefix as text (empty when none) and the two Member Portal switches. */
export interface ParishSettingFormValues {
  codeFormat: CodeFormat
  familyCodePrefix: string
  memberCodePrefix: string
  staffCodePrefix: string
  baptismCodePrefix: string
  eucharistCodePrefix: string
  confirmationCodePrefix: string
  matrimonyCodePrefix: string
  anointingCodePrefix: string
  bereavementCodePrefix: string
  allowFamilyHeadUpdate: boolean
  allowMemberContactUpdate: boolean
}

import { z } from 'zod'

/** The texts of the Add Member form rule (the same as `PrayerChainMemberDTOValidator`). */
export const PRAYER_CHAIN_MESSAGES = Object.freeze({ memberRequired: 'Member Is Required.' } as const)

/** The schema of the Add Member form: a preview of the API validator, which also refuses a member already in the chain and a member of another parish. */
export const prayerChainMemberSchema = z.object({
  memberId: z.string().min(1, PRAYER_CHAIN_MESSAGES.memberRequired),
})

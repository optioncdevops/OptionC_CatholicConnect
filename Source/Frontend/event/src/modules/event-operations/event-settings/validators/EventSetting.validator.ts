import { z } from 'zod'

/** The nine module switches of `Event.EventSetting`; the API validator is authoritative (it also refuses a change of Discounts for a Completed event). */
export const eventSettingSchema = z.object({
  checklistEnabled: z.boolean(),
  budgetEnabled: z.boolean(),
  donationEnabled: z.boolean(),
  inKindGiftsEnabled: z.boolean(),
  registrationFormEnabled: z.boolean(),
  discountsEnabled: z.boolean(),
  sponsorsEnabled: z.boolean(),
  speakersEnabled: z.boolean(),
  photoGalleryEnabled: z.boolean(),
})

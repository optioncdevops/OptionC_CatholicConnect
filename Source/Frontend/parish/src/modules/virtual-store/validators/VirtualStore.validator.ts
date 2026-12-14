import { z } from 'zod'
import { toNumberOrUndefined } from '@app/utilities/valueConvert'

/** The column sizes of the Parish Store tables (script 485) and the limits of `StoreLimits`; the API validators are authoritative. */
export const STORE_FIELD_LIMITS = Object.freeze({
  categoryName: 100,
  categoryDescription: 500,
  unitName: 30,
  displayOrderMax: 999,
  displayOrderDigits: 3,
  itemName: 150,
  itemCode: 30,
  shortDescription: 250,
  fullDescription: 2000,
  quantityMax: 99999,
  quantityDigits: 5,
  lowStockLevelMax: 99998,
  priceMax: 999999.99,
  priceNote: 50,
  notesForOffice: 1000,
  reason: 100,
  storeName: 100,
  about: 1000,
  location: 250,
  mapLink: 250,
  contactPhone: 30,
  contactEmail: 150,
  hoursNote: 250,
  noticeText: 250,
  currencyLength: 3,
  staleAfterDaysMin: 1,
  staleAfterDaysMax: 365,
  staleAfterDaysDigits: 3,
  bulkMax: 200,
  stockReason: 250,
  stockReference: 100,
  stockNotes: 500,
  defaultLowStockMax: 99998,
} as const)

/** The photo rules of the API: JPEG or PNG of at most 2 MB, at most five photos for an item. */
export const STORE_FILE_LIMITS = Object.freeze({ maxSizeMb: 2, extensions: ['jpg', 'jpeg', 'png'], maxImages: 5 } as const)

/** The publish statuses of an item (`StoreLimits.PublishStatus*`). */
export const STORE_PUBLISH_STATUS = Object.freeze({ draft: 1, published: 2, unpublished: 3, archived: 4 } as const)

/** The availabilities (`StoreLimits.Availability*`): worked out on the server from the quantity. */
export const STORE_AVAILABILITY = Object.freeze({ available: 1, lowStock: 2, outOfStock: 3 } as const)

/** The bulk operations of `UpdateStoreItemStatus` (`StoreLimits.Operation*`). */
export const STORE_OPERATION = Object.freeze({ publish: 1, unpublish: 2, archive: 3, restore: 4, feature: 5, unfeature: 6 } as const)

/** The movement types of the stock ledger (`StoreLimits.Movement*`). */
export const STORE_MOVEMENT_TYPE = Object.freeze({ opening: 1, stockIn: 2, stockOut: 3, adjustment: 4, reversal: 5, sale: 6, return: 7 } as const)

/** The sources of a Stock In (`StoreLimits.Source*`). */
export const STORE_SOURCE = Object.freeze({ purchase: 1, donation: 2 } as const)

/** The reasons of a Stock Out (`StoreLimits.Reason*`). */
export const STORE_STOCK_OUT_REASON = Object.freeze({ damage: 1, loss: 2, internalUse: 3, freeDistribution: 4 } as const)

/** The two ways to change a quantity: set a new number, or add (or subtract) an amount. */
export const STORE_QUANTITY_MODE = Object.freeze({ set: 'set', adjust: 'adjust' } as const)

/** The sort keys of the lists (the keys the API whitelists). */
export const STORE_SORT = Object.freeze({
  items: { name: 'name', code: 'code', category: 'category', quantity: 'quantity', status: 'status', updated: 'updated' },
  catalog: { featured: 'featured', name: 'name', recent: 'recent', newest: 'newest', price: 'price' },
  categories: { name: 'name', order: 'order' },
  units: { name: 'name', items: 'items', status: 'status' },
  balance: { name: 'name', code: 'code', category: 'category', quantity: 'quantity' },
  movements: { date: 'date', item: 'item', type: 'type', quantity: 'quantity' },
  report: { name: 'name', code: 'code', closing: 'closing' },
} as const)

/** The texts of the form rules (the same as the API validators). */
export const STORE_MESSAGES = Object.freeze({
  categoryNameRequired: 'Category Name Is Required.',
  categoryNameTooLong: 'Category Name Must Be 100 Characters Or Fewer.',
  categoryDescriptionTooLong: 'Description Must Be 500 Characters Or Fewer.',
  unitNameRequired: 'Unit Name Is Required.',
  unitNameTooLong: 'Unit Name Must Be 30 Characters Or Fewer.',
  displayOrderInvalid: 'Display Order Must Be A Whole Number From 1 To 999.',
  categoryRequired: 'Category Is Required.',
  itemNameRequired: 'Item Name Is Required.',
  itemNameTooLong: 'Item Name Must Be 150 Characters Or Fewer.',
  itemCodeTooLong: 'Item Code Must Be 30 Characters Or Fewer.',
  shortDescriptionTooLong: 'Short Description Must Be 250 Characters Or Fewer.',
  fullDescriptionTooLong: 'Description Must Be 2000 Characters Or Fewer.',
  quantityRequired: 'Quantity Available Is Required.',
  quantityInvalid: 'Quantity Available Must Be A Whole Number From 0 To 99999.',
  openingStockRequired: 'Opening Stock Is Required.',
  openingStockInvalid: 'Opening Stock Must Be A Whole Number From 1 To 99999.',
  lowStockLevelInvalid: 'Low Stock Level Must Be A Whole Number From 0 To 99998.',
  priceRequired: 'Price Is Required.',
  priceInvalid: 'Price Must Be An Amount From 0.01 To 999999.99 With Two Decimals At Most.',
  priceNoteTooLong: 'Price Note Must Be 50 Characters Or Fewer.',
  notesTooLong: 'Notes For Office Must Be 1000 Characters Or Fewer.',
  photosTooMany: 'An Item Can Have At Most 5 Photos.',
  adjustmentRequired: 'Amount Is Required.',
  adjustmentInvalid: 'Amount Must Be A Whole Number.',
  reasonTooLong: 'Reason Must Be 100 Characters Or Fewer.',
  storeNameRequired: 'Store Name Is Required.',
  storeNameTooLong: 'Store Name Must Be 100 Characters Or Fewer.',
  aboutTooLong: 'About The Store Must Be 1000 Characters Or Fewer.',
  locationTooLong: 'Location Must Be 250 Characters Or Fewer.',
  mapLinkInvalid: 'Map Link Must Be A Valid Https Address.',
  mapLinkTooLong: 'Map Link Must Be 250 Characters Or Fewer.',
  contactPhoneTooLong: 'Contact Phone Must Be 30 Characters Or Fewer.',
  contactPhoneInvalid: 'Enter A Contact Phone As (999) 999-9999.',
  contactEmailInvalid: 'Enter A Valid Email Address.',
  contactEmailTooLong: 'Contact Email Must Be 150 Characters Or Fewer.',
  hoursNoteTooLong: 'Hours Note Must Be 250 Characters Or Fewer.',
  noticeTextTooLong: 'Temporary Notice Must Be 250 Characters Or Fewer.',
  noticeToBeforeFrom: 'Notice End Date Must Be On Or After The Start Date.',
  currencyRequired: 'Currency Is Required When Prices Are Shown.',
  currencyInvalid: 'Currency Must Be A Three Letter Code.',
  staleAfterDaysInvalid: 'Stale After Must Be A Whole Number From 1 To 365.',
  hourTimeRequired: 'Opening And Closing Times Are Required For An Open Day.',
  hourCloseBeforeOpen: 'Closing Time Must Be After Opening Time.',
  reasonRequired: 'Reason Is Required.',
  stockInNothingEntered: 'Enter A Received Quantity For At Least One Item.',
  adjustmentNothingChanged: 'Enter An Adjusted Stock That Differs From The Current Stock For At Least One Item.',
  stockReasonTooLong: 'Reason Must Be 250 Characters Or Fewer.',
  itemRequired: 'Item Is Required.',
  stockQuantityRequired: 'Quantity Is Required.',
  stockQuantityInvalid: 'Quantity Must Be A Whole Number From 1 To 99999.',
  countedRequired: 'Counted Quantity Is Required.',
  countedInvalid: 'Counted Quantity Must Be A Whole Number From 0 To 99999.',
  sourceRequired: 'Source Is Required.',
  stockOutReasonRequired: 'Reason Is Required.',
  referenceTooLong: 'Reference Must Be 100 Characters Or Fewer.',
  stockNotesTooLong: 'Notes Must Be 500 Characters Or Fewer.',
  defaultLowStockInvalid: 'Default Low Stock Level Must Be A Whole Number From 0 To 99998.',
} as const)

/** A whole number written with digits only. */
const WHOLE_NUMBER = /^\d+$/
/** An amount with at most two decimals. */
const AMOUNT = /^\d+(\.\d{1,2})?$/
/** An https address. */
const HTTPS_ADDRESS = /^https:\/\/[^\s/$.?#].[^\s]*$/i
/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE = /^\(\d{3}\) \d{3}-\d{4}$/
/** A three letter currency code. */
const CURRENCY_CODE = /^[A-Za-z]{3}$/

/** The number a text holds, or NaN when it holds none (every comparison with it is false). */
const numberOf = (text: string): number => toNumberOrUndefined(text) ?? Number.NaN

/** True when `text` is a whole number from 0 to `max`. */
const isWholeNumberUpTo = (text: string, max: number): boolean => WHOLE_NUMBER.test(text) && numberOf(text) <= max

/** The schema of the unit dialog. */
export const storeUnitSchema = z.object({
  name: z.string().trim().min(1, STORE_MESSAGES.unitNameRequired).max(STORE_FIELD_LIMITS.unitName, STORE_MESSAGES.unitNameTooLong),
  isActive: z.boolean(),
})

/** The schema of the category dialog. */
export const storeCategorySchema = z.object({
  name: z.string().trim().min(1, STORE_MESSAGES.categoryNameRequired).max(STORE_FIELD_LIMITS.categoryName, STORE_MESSAGES.categoryNameTooLong),
  description: z.string().trim().max(STORE_FIELD_LIMITS.categoryDescription, STORE_MESSAGES.categoryDescriptionTooLong),
  displayOrder: z.string().trim().refine((text) => text === '' || (isWholeNumberUpTo(text, STORE_FIELD_LIMITS.displayOrderMax) && numberOf(text) >= 1), STORE_MESSAGES.displayOrderInvalid),
  isInUse: z.boolean(),
})

/**
 * The schema of the item form: the required name, category, quantity and price (an item without a price cannot be ordered), the optional numbers and the lengths. `showPrices` decides whether the price fields
 * are checked (they are not on the form otherwise); `photosAllowed` is the room left for photos on an edit. The server checks the same rules and the rest.
 */
export const storeItemSchema = (photosAllowed: number, isEdit = false) =>
  z.object({
    categoryId: z.string().min(1, STORE_MESSAGES.categoryRequired),
    name: z.string().trim().min(1, STORE_MESSAGES.itemNameRequired).max(STORE_FIELD_LIMITS.itemName, STORE_MESSAGES.itemNameTooLong),
    code: z.string().trim().max(STORE_FIELD_LIMITS.itemCode, STORE_MESSAGES.itemCodeTooLong),
    shortDescription: z.string().trim().max(STORE_FIELD_LIMITS.shortDescription, STORE_MESSAGES.shortDescriptionTooLong),
    fullDescription: z.string().trim().max(STORE_FIELD_LIMITS.fullDescription, STORE_MESSAGES.fullDescriptionTooLong),
    quantity: isEdit
      ? z.string().trim().min(1, STORE_MESSAGES.quantityRequired).refine((text) => isWholeNumberUpTo(text, STORE_FIELD_LIMITS.quantityMax), STORE_MESSAGES.quantityInvalid)
      : z.string().trim().min(1, STORE_MESSAGES.openingStockRequired).refine((text) => isWholeNumberUpTo(text, STORE_FIELD_LIMITS.quantityMax) && numberOf(text) >= 1, STORE_MESSAGES.openingStockInvalid),
    unitId: z.string(),
    lowStockLevel: z.string().trim().refine((text) => text === '' || isWholeNumberUpTo(text, STORE_FIELD_LIMITS.lowStockLevelMax), STORE_MESSAGES.lowStockLevelInvalid),
    price: z.string().trim().min(1, STORE_MESSAGES.priceRequired).refine((text) => text === '' || (AMOUNT.test(text) && numberOf(text) > 0 && numberOf(text) <= STORE_FIELD_LIMITS.priceMax), STORE_MESSAGES.priceInvalid),
    priceNote: z.string().trim().max(STORE_FIELD_LIMITS.priceNote, STORE_MESSAGES.priceNoteTooLong),
    isFeatured: z.boolean(),
    newUntil: z.string(),
    notesForOffice: z.string().trim().max(STORE_FIELD_LIMITS.notesForOffice, STORE_MESSAGES.notesTooLong),
    photos: z.array(z.instanceof(File)).max(Math.max(photosAllowed, 0), STORE_MESSAGES.photosTooMany),
  })

/** The schema of the quantity dialog: the new number, or the amount to add (a minus sign subtracts), and the reason. */
export const storeQuantitySchema = z
  .object({
    mode: z.string(),
    quantity: z.string().trim(),
    reason: z.string().trim().min(1, STORE_MESSAGES.reasonRequired).max(STORE_FIELD_LIMITS.reason, STORE_MESSAGES.reasonTooLong),
  })
  .superRefine((v, ctx) => {
    if (v.mode === STORE_QUANTITY_MODE.adjust) {
      if (v.quantity === '') ctx.addIssue({ code: 'custom', path: ['quantity'], message: STORE_MESSAGES.adjustmentRequired })
      else if (!/^-?\d+$/.test(v.quantity)) ctx.addIssue({ code: 'custom', path: ['quantity'], message: STORE_MESSAGES.adjustmentInvalid })
      return
    }
    if (v.quantity === '') ctx.addIssue({ code: 'custom', path: ['quantity'], message: STORE_MESSAGES.quantityRequired })
    else if (!isWholeNumberUpTo(v.quantity, STORE_FIELD_LIMITS.quantityMax)) ctx.addIssue({ code: 'custom', path: ['quantity'], message: STORE_MESSAGES.quantityInvalid })
  })

/** The schema of the quantity grid dialog: one valid number per row and the reason. */
export const storeQuantityGridSchema = z.object({
  rows: z.array(
    z.object({
      itemId: z.number(),
      name: z.string(),
      quantity: z.string().trim().min(1, STORE_MESSAGES.quantityRequired).refine((text) => isWholeNumberUpTo(text, STORE_FIELD_LIMITS.quantityMax), STORE_MESSAGES.quantityInvalid),
    }),
  ),
  reason: z.string().trim().min(1, STORE_MESSAGES.reasonRequired).max(STORE_FIELD_LIMITS.reason, STORE_MESSAGES.reasonTooLong),
})

/** The schema of the Store Settings form: the lengths, the https map link, the notice days, the currency when prices are shown, and the open days' times. */
export const storeSettingSchema = z
  .object({
    isEnabled: z.boolean(),
    storeName: z.string().trim().min(1, STORE_MESSAGES.storeNameRequired).max(STORE_FIELD_LIMITS.storeName, STORE_MESSAGES.storeNameTooLong),
    about: z.string().trim().max(STORE_FIELD_LIMITS.about, STORE_MESSAGES.aboutTooLong),
    location: z.string().trim().max(STORE_FIELD_LIMITS.location, STORE_MESSAGES.locationTooLong),
    mapLink: z.string().trim().max(STORE_FIELD_LIMITS.mapLink, STORE_MESSAGES.mapLinkTooLong).refine((text) => text === '' || HTTPS_ADDRESS.test(text), STORE_MESSAGES.mapLinkInvalid),
    contactPhone: z.string().trim().max(STORE_FIELD_LIMITS.contactPhone, STORE_MESSAGES.contactPhoneTooLong).refine((text) => text === '' || PHONE.test(text), STORE_MESSAGES.contactPhoneInvalid),
    contactEmail: z.string().trim().max(STORE_FIELD_LIMITS.contactEmail, STORE_MESSAGES.contactEmailTooLong).refine((text) => text === '' || z.email().safeParse(text).success, STORE_MESSAGES.contactEmailInvalid),
    hoursNote: z.string().trim().max(STORE_FIELD_LIMITS.hoursNote, STORE_MESSAGES.hoursNoteTooLong),
    noticeText: z.string().trim().max(STORE_FIELD_LIMITS.noticeText, STORE_MESSAGES.noticeTextTooLong),
    noticeFrom: z.string(),
    noticeTo: z.string(),
    showPrices: z.boolean(),
    currency: z.string().trim().refine((text) => text === '' || CURRENCY_CODE.test(text), STORE_MESSAGES.currencyInvalid),
    showQuantity: z.boolean(),
    staleAfterDays: z.string().trim().refine((text) => isWholeNumberUpTo(text, STORE_FIELD_LIMITS.staleAfterDaysMax) && numberOf(text) >= STORE_FIELD_LIMITS.staleAfterDaysMin, STORE_MESSAGES.staleAfterDaysInvalid),
    defaultLowStock: z.string().trim().refine((text) => text === '' || isWholeNumberUpTo(text, STORE_FIELD_LIMITS.defaultLowStockMax), STORE_MESSAGES.defaultLowStockInvalid),
    hours: z.array(z.object({ dayOfWeek: z.number(), isOpen: z.boolean(), openTime: z.string(), closeTime: z.string() })),
  })
  .superRefine((v, ctx) => {
    if (v.noticeFrom !== '' && v.noticeTo !== '' && v.noticeTo < v.noticeFrom) ctx.addIssue({ code: 'custom', path: ['noticeTo'], message: STORE_MESSAGES.noticeToBeforeFrom })
    if (v.showPrices && v.currency === '') ctx.addIssue({ code: 'custom', path: ['currency'], message: STORE_MESSAGES.currencyRequired })
    v.hours.forEach((hour, index) => {
      if (!hour.isOpen) return
      if (hour.openTime === '' || hour.closeTime === '') ctx.addIssue({ code: 'custom', path: ['hours', index, 'closeTime'], message: STORE_MESSAGES.hourTimeRequired })
      else if (hour.closeTime <= hour.openTime) ctx.addIssue({ code: 'custom', path: ['hours', index, 'closeTime'], message: STORE_MESSAGES.hourCloseBeforeOpen })
    })
  })

//#region Inventory (the stock ledger)

/** The reference and the notes every posting form has. */
const stockExtras = {
  movementDate: z.string(),
  reference: z.string().trim().max(STORE_FIELD_LIMITS.stockReference, STORE_MESSAGES.referenceTooLong),
  notes: z.string().trim().max(STORE_FIELD_LIMITS.stockNotes, STORE_MESSAGES.stockNotesTooLong),
}

/** The schema of the Stock In grid: a quantity from 1 to 99,999 for each item that was filled in, the source of the delivery, and the reference and notes within their columns. */
export const storeBulkStockInSchema = z.object({
  received: z.record(z.string(), z.string().trim().refine((text) => text === '' || (isWholeNumberUpTo(text, STORE_FIELD_LIMITS.quantityMax) && numberOf(text) >= 1), STORE_MESSAGES.stockQuantityInvalid)),
  sourceType: z.string().min(1, STORE_MESSAGES.sourceRequired),
  ...stockExtras,
})

/** The schema of the bulk adjustment grid: a valid adjusted stock for each row that was filled in and, for each row that changes the stock, its own reason. */
export const storeBulkAdjustmentSchema = z.object({
  rows: z.array(
    z.object({
      itemId: z.number(),
      name: z.string(),
      current: z.number(),
      counted: z.string().trim().refine((text) => text === '' || isWholeNumberUpTo(text, STORE_FIELD_LIMITS.quantityMax), STORE_MESSAGES.countedInvalid),
      reason: z.string().trim().max(STORE_FIELD_LIMITS.stockReason, STORE_MESSAGES.stockReasonTooLong),
    }).superRefine((row, context) => {
      const changes = row.counted !== '' && numberOf(row.counted) !== row.current
      if (changes && row.reason === '') context.addIssue({ code: 'custom', path: ['reason'], message: STORE_MESSAGES.reasonRequired })
    }),
  ),
})

/** The schema of the Reverse dialog: the required reason. */
export const storeReversalSchema = z.object({
  reason: z.string().trim().min(1, STORE_MESSAGES.reasonRequired).max(STORE_FIELD_LIMITS.stockReason, STORE_MESSAGES.stockReasonTooLong),
})

//#endregion

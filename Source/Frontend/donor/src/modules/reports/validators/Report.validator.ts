/**
 * The rules of the report filters (a preview: the API validators of `DonorReport`, `DonationReport`, `FailedDonationReport` and `GroupReport`
 * are authoritative and answer the same texts).
 */

/** The steps of the Funds Donated ranges (legacy): 100 up to 1,000, 1,000 up to 10,000, then 10,000. The Donated Events Count blocks are 5. */
export const REPORT_RANGE_STEPS = Object.freeze({ events: 5, smallAmount: 100, smallAmountLimit: 1000, mediumAmount: 1000, mediumAmountLimit: 10000, largeAmount: 10000 } as const)

/** The texts of the report filters (the API's texts). */
export const REPORT_MESSAGES = Object.freeze({
  endDateBeforeStart: 'End Date Cannot Be Less Than Start Date.',
  selectFamilyGroup: 'Select A Family Group.',
  selectDonor: 'Select A Donor.',
} as const)

/** True when both dates are set and the end is not before the start, or one of them is empty (no bound). */
export const isValidDateRange = (from: string, to: string): boolean => from === '' || to === '' || to >= from

/** The sort keys the Orders API whitelists (`Event.usp_Booking_Manage`, script 093); an unknown key falls back to the default. */
export const ORDER_SORT_KEYS = Object.freeze({ createdAt: 'createdAt', buyer: 'buyer', amount: 'amount' } as const)

/** The values of `BookingStatus` (`Event.Booking.Status`); the values are stored and never renumbered. */
export const ORDER_STATUS = Object.freeze({ pendingPayment: 1, confirmed: 2, cancelled: 3 } as const)

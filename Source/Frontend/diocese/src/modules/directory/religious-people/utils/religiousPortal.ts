/**
 * The portal this copy of the module runs in. The `religious-people` module is the same in the `parish` and `diocese` apps (both call the shared DPCommon
 * service through their own API); this file is the only one that differs. Diocese portal: the `diocese` API, and the parish is chosen on the form among the
 * main parishes of the signed-in user's diocese.
 */
export const RELIGIOUS_API_SERVICE = 'diocese' as const

/** True when the form offers the parish (Diocese portal); the Parish portal saves every person in the signed-in user's parish. */
export const RELIGIOUS_CHOOSES_PARISH = true

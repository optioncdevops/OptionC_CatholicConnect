/** The limits of the notices (PHASE.md JP5 D5-16): the page size within the API's maximum of 50 and the refresh of the unread count (every 60 seconds while the tab is visible). */
export const NOTICE_LIMITS = Object.freeze({ pageSizeMax: 50, unreadRefreshMs: 60000 } as const)

/** The kinds of a notice (D5-11; 9 JP6 D6-7; 10 an invitation to apply, JP7 D7-10). */
export const NOTICE_KIND = Object.freeze({
  newApplications: 1, withdrawn: 2, statusChanged: 3, newMessage: 4, interviewProposed: 5, interviewAccepted: 6, anotherTimeAsked: 7, interviewCanceled: 8, newAlertJobs: 9, invitation: 10,
} as const)

/** The Show filter of the list. */
export const NOTICE_FILTER_OPTIONS = Object.freeze([{ value: 'true', label: 'Unread Only' }] as const)

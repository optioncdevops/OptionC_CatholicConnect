import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/MeetingFormPage')).default })

/**
 * The Minutes Of Meeting screens of the councils, associations and communities: the meetings of one ministry (`/ministry-meetings`, the ministry in
 * `location.state`, the ministry page's right), the form (`/add-meeting`, `/edit-meeting`) and the print page (`/print-meeting`).
 */
export const meetingRoutes: RouteObject[] = [
  { path: 'ministry-meetings', lazy: async () => ({ Component: (await import('../pages/MinistryMeetingsPage')).default }) },
  { path: 'add-meeting', lazy: formPage },
  { path: 'edit-meeting', lazy: formPage },
  { path: 'print-meeting', lazy: async () => ({ Component: (await import('../pages/MeetingPrintPage')).default }) },
]

import type { RouteObject } from 'react-router-dom'
import { ACTIVITY_PATHS } from '../utils/activityUtils'
import { MEETING_PATHS } from '../utils/meetingUtils'
import { MINISTRY_KINDS, MINISTRY_OVERVIEW_PATH } from '../utils/ministryUtils'
import { PROGRAM_PATHS } from '../utils/programUtils'

const list = async () => ({ Component: (await import('../pages/MinistryListPage')).default })
const overview = async () => ({ Component: (await import('../pages/MinistryOverviewPage')).default })
const form = async () => ({ Component: (await import('../pages/MinistryFormPage')).default })
const programList = async () => ({ Component: (await import('../pages/ProgramListPage')).default })
const programForm = async () => ({ Component: (await import('../pages/ProgramFormPage')).default })
const activityForm = async () => ({ Component: (await import('../pages/ActivityFormPage')).default })
const meetingForm = async () => ({ Component: (await import('../pages/MeetingFormPage')).default })
const meetingDetail = async () => ({ Component: (await import('../pages/MeetingDetailPage')).default })

/**
 * The ministry screens (menu "Council" 19, "Commissions" 20, "Associations" 21, "Communities" 22, "Programs" 41): per body the list, and the add and edit form (the id in
 * `location.state`). The four bodies share one list page and one form page; the route says which body it is (`ministryKindFromPath`). The paths come from the kind table, so the menu
 * route, the screens and the feature right use the same text.
 *
 * Programs and the activities and minutes of meeting of the bodies live in this module too: an activity belongs to a body or to a program, and the Activities tab is the same for
 * the five owners (a module never imports another module, rule F-1). The activity and meeting screens are reached from those tabs with the owner and the id in `location.state`.
 */
export const ministryRoutes: RouteObject[] = [
  ...MINISTRY_KINDS.flatMap((kind) => [
    { path: kind.paths.list.slice(1), lazy: list },
    { path: kind.paths.add.slice(1), lazy: form },
    { path: kind.paths.edit.slice(1), lazy: form },
  ]),
  { path: MINISTRY_OVERVIEW_PATH.slice(1), lazy: overview },
  { path: PROGRAM_PATHS.list.slice(1), lazy: programList },
  { path: PROGRAM_PATHS.add.slice(1), lazy: programForm },
  { path: PROGRAM_PATHS.edit.slice(1), lazy: programForm },
  { path: ACTIVITY_PATHS.add.slice(1), lazy: activityForm },
  { path: ACTIVITY_PATHS.edit.slice(1), lazy: activityForm },
  { path: MEETING_PATHS.add.slice(1), lazy: meetingForm },
  { path: MEETING_PATHS.edit.slice(1), lazy: meetingForm },
  { path: MEETING_PATHS.view.slice(1), lazy: meetingDetail },
]

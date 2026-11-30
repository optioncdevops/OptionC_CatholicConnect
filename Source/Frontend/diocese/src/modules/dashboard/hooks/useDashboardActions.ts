import { Church, Landmark, Map, Megaphone, UserPlus, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { ANNOUNCEMENT_PATHS } from '@modules/communication/announcements/utils/announcementUtils'

/** One create shortcut of the dashboard: its key, label, icon and the existing add route. */
export interface DashboardAction {
  key: string
  label: string
  icon: AppIconComponent
  to: string
}

/** What the signed-in role may create from the dashboard, from the menu the API sent (full access with no menu); the one list behind the Add New menu, the Quick Actions bar and the zero-count shortcuts. */
export interface DashboardActions {
  /** The allowed create actions in display order. */
  all: DashboardAction[]
  canAddVicariate: boolean
  canAddInstitute: boolean
  canWriteAnnouncement: boolean
  canWriteBishopMessage: boolean
}

/** The create shortcuts the role may use. The API still checks every right; this only hides what the role cannot use. */
export const useDashboardActions = (): DashboardActions => {
  const parish = useFeatureAccess('/parishes')
  const pastor = useFeatureAccess('/priests')
  const vicariate = useFeatureAccess('/vicariates')
  const institute = useFeatureAccess('/institutes')
  const announcement = useFeatureAccess(ANNOUNCEMENT_PATHS.list)
  const bishopMessage = useFeatureAccess('/bishop-message')
  const candidates: (DashboardAction & { allowed: boolean })[] = [
    { key: 'parish', label: 'Add Parish', icon: Church, to: '/add-parish', allowed: parish.canWrite },
    { key: 'pastor', label: 'Add Pastor', icon: UserPlus, to: '/add-priest', allowed: pastor.canWrite },
    { key: 'vicariate', label: 'Add Vicariate', icon: Map, to: '/add-vicariate', allowed: vicariate.canWrite },
    { key: 'institute', label: 'Add Institute', icon: Landmark, to: '/add-institute', allowed: institute.canWrite },
    { key: 'announcement', label: 'Create Announcement', icon: Megaphone, to: ANNOUNCEMENT_PATHS.add, allowed: announcement.canWrite },
  ]
  return {
    all: candidates.filter((action) => action.allowed).map(({ key, label, icon, to }) => ({ key, label, icon, to })),
    canAddVicariate: vicariate.canWrite,
    canAddInstitute: institute.canWrite,
    canWriteAnnouncement: announcement.canWrite,
    canWriteBishopMessage: bishopMessage.canWrite,
  }
}

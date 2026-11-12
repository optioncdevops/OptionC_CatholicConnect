import type { RouteObject } from 'react-router-dom'

const component = async () => ({ Component: (await import('./pages/ComingSoonPage')).default })

/**
 * The menu entries of the Parish portal whose screens are not migrated yet (Doc/Migration/ParishPortal/MAPPING.md, phases 3 to 13; the
 * paths are the `RoutePath` values seeded by Source/Database/2.Script/054_Parish_ModuleFeature.sql): each shows "Coming Soon" with its
 * menu title, so no menu link leads to "Not Found". Remove a path here when its module is built.
 */
export const PENDING_PATHS = [
  'registrations', 'families', 'members', 'religious-men', 'religious-women', 'staff', 'archived-members', 'baptism', 'eucharist',
  'confirmation', 'matrimony', 'anointing-sick', 'funerals', 'connect-cards', 'alerts', 'newsletters', 'announcements',
  'pastor-message', 'blogs', 'forums', 'budget', 'buildings-rooms', 'assets', 'facility-requests', 'maintenance',
  'seminarians', 'institutes', 'institutions', 'councils', 'associations', 'communities',
  'ministry-groups', 'base-communities', 'programs', 'activities', 'mass-schedule', 'liturgy-calendar', 'worship-services',
  'worship-templates', 'worship-settings', 'teams-roles', 'song-library', 'mass-requests', 'daily-readings',
  'surveys', 'audit-report', 'survey-form', 'custom-reports', 'mailing-labels', 'birthday-report', 'family-statistics',
  'member-statistics', 'mass-request-report', 'member-directory', 'member-notes-report', 'tags', 'baptism-report', 'eucharist-report',
  'confirmation-report', 'matrimony-report', 'funeral-report', 'parish-member-report', 'parish-ministry-report',
] as const

export const placeholderRoutes: RouteObject[] = PENDING_PATHS.map((path) => ({ path, lazy: component }))

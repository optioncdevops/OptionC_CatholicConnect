import type { RouteObject } from 'react-router-dom'

const serviceForm = async () => ({ Component: (await import('../pages/WorshipServiceFormPage')).default })
const teamForm = async () => ({ Component: (await import('../pages/WorshipTeamFormPage')).default })

/**
 * The worship planner (menu features 92 Worship Services, 93 Templates, 89 Settings, 60 Teams And Roles): the services (`/worship-services`), the service form
 * with its Teams, Schedules and Rehearsals tabs (`/add-worship-service`, `/edit-worship-service`, `/clone-worship-service`), the templates
 * (`/worship-templates`), the default times (`/worship-settings`), the parish teams and the worship roles (`/teams-roles`) and the team form
 * (`/add-worship-team`, `/edit-worship-team`); ids travel in `location.state`.
 */
export const worshipPlannerRoutes: RouteObject[] = [
  { path: 'worship-services', lazy: async () => ({ Component: (await import('../pages/WorshipServiceListPage')).default }) },
  { path: 'add-worship-service', lazy: serviceForm },
  { path: 'edit-worship-service', lazy: serviceForm },
  { path: 'clone-worship-service', lazy: serviceForm },
  { path: 'worship-templates', lazy: async () => ({ Component: (await import('../pages/WorshipTemplateListPage')).default }) },
  { path: 'worship-settings', lazy: async () => ({ Component: (await import('../pages/WorshipSettingsPage')).default }) },
  { path: 'teams-roles', lazy: async () => ({ Component: (await import('../pages/TeamsRolesPage')).default }) },
  { path: 'add-worship-team', lazy: teamForm },
  { path: 'edit-worship-team', lazy: teamForm },
]
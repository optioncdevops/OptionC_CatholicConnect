import { createBrowserRouter, type RouteObject } from 'react-router-dom'
import { AppLayout } from '@app/components/layout/AppLayout'
import { NotFoundPage } from '@app/components/layout/NotFoundPage'
import { RequireAuth } from '@app/components/layout/RequireAuth'
import { RouteErrorPage } from '@app/components/layout/RouteErrorPage'
import { PageSpinner } from '@app/components/ui'
import { loginRoute } from '@modules/authentication/routes'
import { RequireRead } from './RequireRead'
import { AI_CUSTOMER_REPORT_PATHS, aiCustomerReportRoutes } from '@modules/ai-customer-report'
import { AI_CUSTOMER_PATHS, aiCustomerRoutes } from '@modules/ai-customers'
import { AI_FEEDBACK_PATHS, aiFeedbackRoutes } from '@modules/ai-feedback'
import { AI_FAQ_PATHS, aiFaqRoutes } from '@modules/ai-faq'
import { AI_KEY_PATHS, aiKeyRoutes } from '@modules/ai-keys'
import { AI_KNOWLEDGE_PATHS, aiKnowledgeRoutes } from '@modules/ai-knowledge'
import { AI_PROVIDER_PATHS, aiProviderRoutes } from '@modules/ai-providers'
import { AI_RULE_PATHS, aiRuleRoutes } from '@modules/ai-rules'
import { AI_SECURITY_PATHS, aiSecurityRoutes } from '@modules/ai-security'
import { AI_SETTING_PATHS, aiSettingRoutes } from '@modules/ai-settings'
import { AI_USAGE_PATHS, aiUsageRoutes } from '@modules/ai-usage'
import { cfrSyncRoutes } from '@modules/settings/cfr-sync'
import { CONGREGATION_REQUEST_PATHS, congregationRequestRoutes } from '@modules/administration/congregation-requests'
import { CONGREGATION_PATHS, congregationRoutes } from '@modules/administration/congregations'
import { dashboardRoutes } from '@modules/dashboard/routes'
import { dataAcquisitionRoutes } from '@modules/settings/data-acquisition'
import { DIOCESE_PATHS, dioceseRoutes } from '@modules/administration/dioceses'
import { INSTITUTION_PATHS, institutionRoutes } from '@modules/administration/institutions'
import { LITURGY_PATHS, liturgyCalendarRoutes } from '@modules/settings/liturgy-calendar'
import { ORGANIZATION_PATHS, organizationAccessRightRoutes, organizationRoutes } from '@modules/administration/organizations'
import { PARISH_PATHS, parishRoutes } from '@modules/administration/parishes'
import { SEMINARY_PATHS, seminaryRoutes } from '@modules/administration/seminaries'
import { passwordResetRoutes } from '@modules/password-reset'
import { profileRoutes } from '@modules/profile'
import { ROLE_PATHS, roleRoutes } from '@modules/administration/roles'
import { USER_RIGHTS_PATH, userRightRoutes } from '@modules/settings/user-rights'
import { USER_PATHS, userRoutes } from '@modules/administration/users'

/** Wraps a feature's routes in the read guard of its menu page (a role without a right to the page is sent to the dashboard). */
const guarded = (routePath: string, routes: RouteObject[]): RouteObject => ({ element: <RequireRead routePath={routePath} />, children: routes })

/** The router only assembles: each module owns its routes (`modules/{feature}/routes/index.tsx`, exported by the feature barrel) and lazy-loads its pages. */
const appRoutes: RouteObject[] = [
  { ...loginRoute, HydrateFallback: PageSpinner },
  ...passwordResetRoutes.map((route) => ({ ...route, HydrateFallback: PageSpinner })),
  {
    element: <RequireAuth />,
    HydrateFallback: PageSpinner,
    children: [
      {
        path: '/',
        element: <AppLayout />,
        children: [
          ...dashboardRoutes,
          ...cfrSyncRoutes.map((route) => guarded(`/${route.path ?? ''}`, [route])),
          guarded(AI_CUSTOMER_PATHS.list, aiCustomerRoutes),
          guarded(AI_USAGE_PATHS.list, aiUsageRoutes),
          guarded(AI_KEY_PATHS.list, aiKeyRoutes),
          guarded(AI_PROVIDER_PATHS.list, aiProviderRoutes),
          guarded(AI_KNOWLEDGE_PATHS.list, aiKnowledgeRoutes),
          guarded(AI_RULE_PATHS.list, aiRuleRoutes),
          guarded(AI_FAQ_PATHS.list, aiFaqRoutes),
          guarded(AI_SETTING_PATHS.list, aiSettingRoutes),
          guarded(AI_SECURITY_PATHS.list, aiSecurityRoutes),
          guarded(AI_CUSTOMER_REPORT_PATHS.list, aiCustomerReportRoutes),
          guarded(AI_FEEDBACK_PATHS.list, aiFeedbackRoutes),
          guarded(CONGREGATION_PATHS.list, congregationRoutes),
          guarded(CONGREGATION_REQUEST_PATHS.list, congregationRequestRoutes),
          guarded('/data-acquisition', dataAcquisitionRoutes),
          guarded(DIOCESE_PATHS.list, dioceseRoutes),
          guarded(INSTITUTION_PATHS.list, institutionRoutes),
          guarded(LITURGY_PATHS.list, liturgyCalendarRoutes),
          guarded(ORGANIZATION_PATHS.list, organizationRoutes),
          guarded(ORGANIZATION_PATHS.accessRights, organizationAccessRightRoutes),
          guarded(PARISH_PATHS.list, parishRoutes),
          guarded(SEMINARY_PATHS.list, seminaryRoutes),
          guarded(ROLE_PATHS.list, roleRoutes),
          guarded(USER_RIGHTS_PATH, userRightRoutes),
          guarded(USER_PATHS.list, userRoutes),
          ...profileRoutes,
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },
]

/** Every route sits under one parent whose error page is shown when a page or its file cannot be loaded. */
export const router = createBrowserRouter([{ errorElement: <RouteErrorPage />, HydrateFallback: PageSpinner, children: appRoutes }])

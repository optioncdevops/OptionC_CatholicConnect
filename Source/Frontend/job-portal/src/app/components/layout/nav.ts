import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import type { NavActiveFor } from './navActive'
import { LayoutDashboard } from '@app/components/icons/fontAwesome'

export interface NavItem {
  label: string
  to: string
  icon: AppIconComponent
  /** Section title shown above the first item of the section in the sidebar. */
  section?: string
}

/**
 * The fallback sidebar of the Job Portal app (Dashboard only), shown while the session holds no menu. The Job Portal API sends no menu with the session, so the
 * `sign-in` module keeps the menu of the account's portal role in the session (`menuForRole`: every role the Dashboard and Notices, a poster also Hiring > My
 * Jobs, Applicants, Talent Search, Sent Invitations, Reports, Form Templates and Employer Profile, a seeker the Seeker pages) and the layout shows that one.
 */
export const NAV_ITEMS: NavItem[] = [
  { label: 'Dashboard', to: '/', icon: LayoutDashboard, section: 'Overview' },
]

/**
 * Pages that keep a menu link highlighted although they have no entry of their own (an add / edit page, a detail page reached from a tab): the key is
 * the route of the menu link, the value the routes of those pages (a page under a listed route counts too). Add / edit pages named after their
 * feature (`/edit-speaker` for `/speakers`) are found by name and need no entry here.
 */
export const NAV_ACTIVE_FOR: NavActiveFor = {
  '/my-jobs': ['/add-job', '/edit-job', '/job-details'],
  '/form-templates': ['/add-form-template', '/edit-form-template'],
  '/jobs': ['/job', '/employer-details', '/apply-job'],
  '/applications': ['/application-details'],
  '/applicants': ['/applicant-details'],
  '/talent-search': ['/talent-profile'],
  '/job-alerts': ['/add-job-alert', '/edit-job-alert', '/job-alert-jobs'],
}

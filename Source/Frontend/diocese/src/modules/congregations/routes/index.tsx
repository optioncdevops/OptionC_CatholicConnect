import type { RouteObject } from 'react-router-dom'
import { CONGREGATION_KINDS, CONGREGATION_RECORD_FORMS, congregationRecordPath, type CongregationRecordForm } from '../utils/congregationUtils'

const list = async () => ({ Component: (await import('../pages/CongregationListPage')).default })
const form = async () => ({ Component: (await import('../pages/CongregationFormPage')).default })
const request = async () => ({ Component: (await import('../pages/CongregationRequestFormPage')).default })
const detail = async () => ({ Component: (await import('../pages/CongregationDetailPage')).default })
const member = async () => ({ Component: (await import('../pages/CongregationMemberPage')).default })

/** The page of each record form (owner instruction 2026-11-26: every add and edit is a page, never a dialog). */
const RECORD_PAGES: Readonly<Record<CongregationRecordForm, RouteObject['lazy']>> = {
  house: async () => ({ Component: (await import('../pages/CongregationHouseFormPage')).default }),
  member: async () => ({ Component: (await import('../pages/CongregationMemberFormPage')).default }),
  assignment: async () => ({ Component: (await import('../pages/CongregationAssignmentFormPage')).default }),
  absence: async () => ({ Component: (await import('../pages/CongregationAbsenceFormPage')).default }),
  work: async () => ({ Component: (await import('../pages/CongregationWorkFormPage')).default }),
  parish: async () => ({ Component: (await import('../pages/CongregationParishFormPage')).default }),
  document: async () => ({ Component: (await import('../pages/CongregationDocumentFormPage')).default }),
}

/**
 * The Religious Men Congregations (menu 71) and Religious Women Congregations (menu 72) screens of the group Religious Congregations (70): per type the list (tabs Congregations,
 * Approvals and My Requests), the add and edit form of a presence, Request New Congregation, the Congregation Details page (the presence id in `location.state`), the Member
 * Details page (the member id in `location.state`) and the add / edit page of each record of those two pages (`/add-religious-men-congregation-house` ..., the presence id, the
 * member id and the record id in `location.state`). The two menus share the pages; the route says which type it is.
 */
export const congregationRoutes: RouteObject[] = CONGREGATION_KINDS.flatMap((kind) => [
  { path: kind.path.slice(1), lazy: list },
  { path: kind.addPath.slice(1), lazy: form },
  { path: kind.editPath.slice(1), lazy: form },
  { path: kind.requestPath.slice(1), lazy: request },
  { path: kind.detailPath.slice(1), lazy: detail },
  { path: kind.memberPath.slice(1), lazy: member },
  ...CONGREGATION_RECORD_FORMS.flatMap(({ form: record, modes }) => modes.map((mode) => ({ path: congregationRecordPath(kind, record, mode).slice(1), lazy: RECORD_PAGES[record] }))),
])

import type { RouteObject } from 'react-router-dom'

const list = async () => ({ Component: (await import('../pages/MemberListPage')).default })
const form = async () => ({ Component: (await import('../pages/MemberFormPage')).default })
const details = async () => ({ Component: (await import('../pages/MemberDetailsPage')).default })
const assignmentForm = async () => ({ Component: (await import('../pages/AssignmentFormPage')).default })
const absenceForm = async () => ({ Component: (await import('../pages/AbsenceFormPage')).default })
const formationStageForm = async () => ({ Component: (await import('../pages/FormationStageFormPage')).default })

/**
 * The member screens of the portal: Members (list, Add Member, Edit Member, Member Details with the member id in `location.state`), Formation, Assignments and
 * Away & Abroad, and the form pages of a member's records (assignment, absence, formation stage) with `{ memberId, id, tab }` in `location.state`. One module,
 * because Member Details shows the same Formation, Assignments and Away & Abroad lists (a module never imports another).
 */
export const memberRoutes: RouteObject[] = [
  { path: 'members', lazy: list },
  { path: 'add-member', lazy: form },
  { path: 'edit-member', lazy: form },
  { path: 'member-details', lazy: details },
  { path: 'formation', lazy: async () => ({ Component: (await import('../pages/FormationListPage')).default }) },
  { path: 'assignments', lazy: async () => ({ Component: (await import('../pages/AssignmentListPage')).default }) },
  { path: 'away-and-abroad', lazy: async () => ({ Component: (await import('../pages/AbsenceListPage')).default }) },
  { path: 'add-assignment', lazy: assignmentForm },
  { path: 'edit-assignment', lazy: assignmentForm },
  { path: 'add-absence', lazy: absenceForm },
  { path: 'edit-absence', lazy: absenceForm },
  { path: 'add-formation-stage', lazy: formationStageForm },
  { path: 'edit-formation-stage', lazy: formationStageForm },
]

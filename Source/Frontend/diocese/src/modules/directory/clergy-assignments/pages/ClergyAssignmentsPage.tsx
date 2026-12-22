import { errorMessage } from '@app/api/unwrapEnvelope'
import { Alert, PageSpinner } from '@app/components/ui'
import { useClergyAssignmentOverview } from '../hooks/useClergyAssignments'
import { ClergyAssignmentsWorkspace } from './partials/ClergyAssignmentsWorkspace'

const PAGE_TITLE = 'Clergy Assignments And Records'

/**
 * Clergy Assignments And Records (menu "Clergy Assignments", Directory): where every priest of the diocese serves, in seven tabs: Parish (with the transfer), Cluster,
 * Institutions, Outside For Study, Outside Clergy, Diocese Office and the Clergy Records history. PROTOTYPE: the lists come from sample data (`clergyAssignmentService`).
 */
export default function ClergyAssignmentsPage() {
  //#region Hooks
  const overview = useClergyAssignmentOverview()
  //#endregion

  //#region Render
  if (overview.isLoading) return <PageSpinner />
  if (overview.error || !overview.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(overview.error)}</Alert>
  return <ClergyAssignmentsWorkspace pageTitle={PAGE_TITLE} overview={overview.data} />
  //#endregion
}

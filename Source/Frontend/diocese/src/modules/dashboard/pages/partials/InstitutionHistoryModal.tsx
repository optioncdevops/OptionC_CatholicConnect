import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Alert, Modal } from '@app/components/ui'
import { useHealthInstitutionHistory } from '../../hooks/useHealthDashboard'
import { toInstitutionEntry } from '../../utils/healthDashboardUtils'
import { HistoryTimelineView } from './HistoryTimelineView'

const PAGE_SIZE = 5

export interface InstitutionHistoryModalProps {
  institution: { id: number; name: string } | undefined
  pageTitle: string
  onClose: () => void
}

/** The history of one institution: its opening, the principals or directors who led it and its building projects, newest first, with the picture and details of the chosen step. */
export function InstitutionHistoryModal({ institution, pageTitle, onClose }: InstitutionHistoryModalProps) {
  //#region States
  const [pageIndex, setPageIndex] = useState(0)
  //#endregion

  //#region Hooks
  const history = useHealthInstitutionHistory(institution?.id, pageIndex + 1, PAGE_SIZE)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgInstitutionHistory" open={institution !== undefined} onClose={() => { setPageIndex(0); onClose() }} title={`Institution History - ${institution?.name ?? ''}`} size="xl">
      {history.isError ? <Alert tone="danger" title={pageTitle}>{errorMessage(history.error)}</Alert> : null}
      <HistoryTimelineView id="tlInstitution" title="Leadership And Milestones" ariaLabel="Institution History" countLabel={`${String(history.data?.totalCount ?? 0)} Records`} entries={(history.data?.items ?? []).map(toInstitutionEntry)} totalCount={history.data?.totalCount ?? 0} pageIndex={pageIndex} pageSize={PAGE_SIZE} loading={history.isLoading || history.isFetching} onPageChange={setPageIndex} emptyText="No history is recorded for this institution." />
    </Modal>
  )
  //#endregion
}

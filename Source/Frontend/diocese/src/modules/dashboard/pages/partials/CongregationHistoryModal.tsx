import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Alert, Modal } from '@app/components/ui'
import { useHealthCongregationHistory } from '../../hooks/useHealthDashboard'
import { toCongregationEntry } from '../../utils/healthDashboardUtils'
import { HistoryTimelineView } from './HistoryTimelineView'

const PAGE_SIZE = 5

export interface CongregationHistoryModalProps {
  congregation: { id: number; name: string } | undefined
  pageTitle: string
  onClose: () => void
}

/** The history of one congregation in the diocese: its provincial superiors and the communities it opened in parishes, newest first, with the picture and details of the chosen step. */
export function CongregationHistoryModal({ congregation, pageTitle, onClose }: CongregationHistoryModalProps) {
  //#region States
  const [pageIndex, setPageIndex] = useState(0)
  //#endregion

  //#region Hooks
  const history = useHealthCongregationHistory(congregation?.id, pageIndex + 1, PAGE_SIZE)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgCongregationHistory" open={congregation !== undefined} onClose={() => { setPageIndex(0); onClose() }} title={`Congregation History - ${congregation?.name ?? ''}`} size="xl">
      {history.isError ? <Alert tone="danger" title={pageTitle}>{errorMessage(history.error)}</Alert> : null}
      <HistoryTimelineView id="tlCongregation" title="Leadership And Presence" ariaLabel="Congregation History" countLabel={`${String(history.data?.totalCount ?? 0)} Records`} entries={(history.data?.items ?? []).map(toCongregationEntry)} totalCount={history.data?.totalCount ?? 0} pageIndex={pageIndex} pageSize={PAGE_SIZE} loading={history.isLoading || history.isFetching} onPageChange={setPageIndex} emptyText="No history is recorded for this congregation." />
    </Modal>
  )
  //#endregion
}

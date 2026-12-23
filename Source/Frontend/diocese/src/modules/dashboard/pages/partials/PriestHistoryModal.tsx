import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Alert, Modal } from '@app/components/ui'
import { useHealthPastorHistory } from '../../hooks/useHealthDashboard'
import type { HealthPeriod } from '../../types/HealthDashboard.types'
import { toPastorEntry } from '../../utils/healthDashboardUtils'
import { HistoryTimelineView } from './HistoryTimelineView'

const PAGE_SIZE = 5

export interface PriestHistoryModalProps {
  parish: { id: number; name: string } | undefined
  period: HealthPeriod
  pageTitle: string
  onClose: () => void
}

/** The parish priest history of one parish: its parish priests on a timeline, newest first, with the picture and details of the chosen one. */
export function PriestHistoryModal({ parish, period, pageTitle, onClose }: PriestHistoryModalProps) {
  //#region States
  const [pageIndex, setPageIndex] = useState(0)
  //#endregion

  //#region Hooks
  const history = useHealthPastorHistory({ ...period, parishId: parish?.id, pageNumber: pageIndex + 1, pageSize: PAGE_SIZE }, parish !== undefined)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgPriestHistory" open={parish !== undefined} onClose={() => { setPageIndex(0); onClose() }} title={`Parish Priest History - ${parish?.name ?? ''}`} size="xl">
      {history.isError ? <Alert tone="danger" title={pageTitle}>{errorMessage(history.error)}</Alert> : null}
      <HistoryTimelineView id="tlParishPriests" title="Parish Priests" ariaLabel="Parish Priest History" countLabel={`${String(history.data?.totalCount ?? 0)} Parish Priests`} entries={(history.data?.items ?? []).map(toPastorEntry)} totalCount={history.data?.totalCount ?? 0} pageIndex={pageIndex} pageSize={PAGE_SIZE} loading={history.isLoading || history.isFetching} onPageChange={setPageIndex} emptyText="No parish priest is recorded for this parish in this period." />
    </Modal>
  )
  //#endregion
}

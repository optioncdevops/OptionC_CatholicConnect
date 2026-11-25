import { RefreshCw, RotateCcw } from '@app/components/icons/fontAwesome'
import { Row } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import type { CfrSyncKindConfig } from '../../utils/cfrSyncUtils'

interface CfrSyncActionBarProps {
  config: CfrSyncKindConfig
  /** True when CFR is configured: a run is only allowed then. */
  configured: boolean
  /** True while a run or a retry is in progress: both buttons are disabled. */
  running: boolean
  /** How many records failed or were skipped in their latest push: what Retry Failed sends again. */
  failedCount: number
  onSyncAll: () => void
  onRetryFailed: () => void
}

/**
 * The two buttons of the page (shown only to a Read/Write role): Sync All (the label names the page) and Retry Failed (the records that failed or were skipped, with their number). There is
 * no limit on how often either is used: everything can be sent again at any time.
 */
export function CfrSyncActionBar({ config, configured, running, failedCount, onSyncAll, onRetryFailed }: CfrSyncActionBarProps) {
  //#region Render
  const blocked = running || !configured
  return (
    <Row gap={3} wrap>
      <Button id="btnCfrSyncAll" startIcon={<Icon as={RefreshCw} />} disabled={blocked} onClick={onSyncAll}>{config.syncAllLabel}</Button>
      <Button id="btnCfrSyncRetryFailed" variant="outline" startIcon={<Icon as={RotateCcw} />} disabled={blocked || failedCount === 0} onClick={onRetryFailed}>{`Retry Failed (${intToText(failedCount)})`}</Button>
    </Row>
  )
  //#endregion
}

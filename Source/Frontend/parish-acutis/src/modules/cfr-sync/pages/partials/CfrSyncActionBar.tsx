import { RefreshCw, RotateCcw } from '@app/components/icons/fontAwesome'
import { CommonSwitch } from '@app/components/formControls'
import { Row } from '@app/components/layout'
import { Button, Icon, PrimaryCard } from '@app/components/ui'
import type { CfrSyncKindConfig } from '../../utils/cfrSyncUtils'

interface CfrSyncActionBarProps {
  config: CfrSyncKindConfig
  /** True when CFR is configured: a real run is then allowed; a preview is always allowed. */
  configured: boolean
  /** True while a run or a retry is in progress: every control is disabled. */
  running: boolean
  includeUsers: boolean
  dryRun: boolean
  onIncludeUsersChange: (value: boolean) => void
  onDryRunChange: (value: boolean) => void
  onSyncAll: () => void
  onRetryFailed: () => void
}

/**
 * The actions of the page (shown only to a Read/Write role): Sync All (the label names the page: Sync All Dioceses or Sync All Parishes), Retry Failed (the rows that failed or were skipped), the Include Users switch (the users of the page go
 * with their organizations) and the Preview Only switch (a dry run: nothing is sent). A real run is disabled while CFR is not configured; a preview is not.
 */
export function CfrSyncActionBar({ config, configured, running, includeUsers, dryRun, onIncludeUsersChange, onDryRunChange, onSyncAll, onRetryFailed }: CfrSyncActionBarProps) {
  //#region Render
  const blocked = running || (!configured && !dryRun)
  return (
    <PrimaryCard id="sectionCfrSyncActions" title="Run A Sync">
      <Row gap={6} wrap>
        <Button id="btnCfrSyncAll" startIcon={<Icon as={RefreshCw} />} disabled={blocked} onClick={onSyncAll}>{config.syncAllLabel}</Button>
        <Button id="btnCfrSyncRetryFailed" variant="outline" startIcon={<Icon as={RotateCcw} />} disabled={blocked} onClick={onRetryFailed}>Retry Failed</Button>
        <CommonSwitch name="chkCfrSyncIncludeUsers" label={config.includeUsersLabel} checked={includeUsers} disabled={running} onCheckedChange={onIncludeUsersChange} />
        <CommonSwitch name="chkCfrSyncPreviewOnly" label="Preview Only (Nothing Is Sent)" checked={dryRun} disabled={running} onCheckedChange={onDryRunChange} />
      </Row>
    </PrimaryCard>
  )
  //#endregion
}

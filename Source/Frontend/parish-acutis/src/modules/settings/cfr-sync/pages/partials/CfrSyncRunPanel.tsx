import { Ban } from '@app/components/icons/fontAwesome'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, Icon, ProgressBar } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import type { CfrSyncProgress } from '../../types/CfrSync.types'
import { cfrSyncProgressLabel, cfrSyncProgressMax } from '../../utils/cfrSyncUtils'

interface CfrSyncRunPanelProps {
  /** The progress of the current run; `undefined` before the first run (nothing is shown). */
  progress: CfrSyncProgress | undefined
  isRunning: boolean
  stopRequested: boolean
  /** Stops the run after the batch in flight. */
  onStop: () => void
}

/** The run while it goes on: the progress bar, the counts so far and a Stop that ends it after the current batch. Nothing is shown when no run is going on; the result of a run is the table below (the status of every row) and the toast. */
export function CfrSyncRunPanel({ progress, isRunning, stopRequested, onStop }: CfrSyncRunPanelProps) {
  //#region Render
  if (!progress || !isRunning) return null
  return (
    <Stack gap={2}>
      <ProgressBar value={progress.processed} max={cfrSyncProgressMax(progress)} label={cfrSyncProgressLabel(progress)} tone="primary" />
      <Row gap={4} wrap>
        <Text id="txtCfrSyncRunCounts" size="sm" tone="muted">{`Succeeded ${intToText(progress.succeeded)} · Failed ${intToText(progress.failed)} · Skipped ${intToText(progress.skipped)} · Remaining ${intToText(progress.remaining)}`}</Text>
        <Show when={isRunning}>
          <Button id="btnStopCfrSync" variant="outline" size="sm" startIcon={<Icon as={Ban} />} disabled={stopRequested} onClick={onStop}>
            {stopRequested ? 'Stopping After Current Batch' : 'Stop After Current Batch'}
          </Button>
        </Show>
      </Row>
    </Stack>
  )
  //#endregion
}

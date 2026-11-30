import { Row } from '@app/components/layout'
import { Button } from '@app/components/ui'
import type { CfrSyncStatusKey } from '../../types/CfrSync.types'
import type { CfrSyncStatusChip } from '../../utils/cfrSyncUtils'

interface CfrSyncStatusChipsProps {
  chips: readonly CfrSyncStatusChip[]
  value: CfrSyncStatusKey
  onChange: (key: CfrSyncStatusKey) => void
}

/** The one filter of the page: a row of buttons, one per status with its count and "All Statuses" last; the chosen one is filled. It filters the table on the server. */
export function CfrSyncStatusChips({ chips, value, onChange }: CfrSyncStatusChipsProps) {
  //#region Render
  return (
    <Row id="filterCfrSyncStatus" gap={2} wrap>
      {chips.map((chip) => (
        <Button key={chip.key} id={`btnCfrSyncStatus${chip.key}`} size="sm" variant={value === chip.key ? 'primary' : 'outline'} aria-pressed={value === chip.key} onClick={() => { onChange(chip.key) }}>
          {chip.label}
        </Button>
      ))}
    </Row>
  )
  //#endregion
}

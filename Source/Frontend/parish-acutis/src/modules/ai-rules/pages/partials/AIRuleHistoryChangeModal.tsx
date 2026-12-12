import { X } from '@app/components/icons/fontAwesome'
import { Fact, Grid, Stack } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import type { AIRuleHistoryRow } from '../../types/AIRule.types'

export interface AIRuleHistoryChangeModalProps {
  row: AIRuleHistoryRow
  onClose: () => void
}

/** "Rule Change": the whole before and after text of one history event, read-only. */
export function AIRuleHistoryChangeModal({ row, onClose }: AIRuleHistoryChangeModalProps) {
  //#region Render
  return (
    <Modal
      id="dlgAIRuleChange"
      open
      onClose={onClose}
      title="Rule Change"
      description={row.eventType}
      size="lg"
      footer={<Button startIcon={<Icon as={X} />} id="btnCloseAIRuleChange" variant="outline" onClick={onClose}>Close</Button>}
    >
      <Stack gap={4}>
        <Grid cols={2}>
          <Fact id="txtRuleChangeEvent" label="Event" value={row.eventType} />
          <Fact id="txtRuleChangeWhen" label="Changed" value={formatUtcDateTime(row.changedAt)} />
        </Grid>
        <Fact id="txtRuleChangeBefore" label="Before" value={row.beforeJson} multiline />
        <Fact id="txtRuleChangeAfter" label="After" value={row.afterJson} multiline />
      </Stack>
    </Modal>
  )
  //#endregion
}

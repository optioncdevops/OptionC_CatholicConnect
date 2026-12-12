import { X } from '@app/components/icons/fontAwesome'
import { Fact, Grid } from '@app/components/layout'
import { Badge, Button, Icon, Modal } from '@app/components/ui'
import { formatInteger } from '@app/utilities/numberFormat'
import type { AIKeyTestResult } from '../../types/AIKey.types'
import { AI_KEY_STATUS_TONES, aiKeyStatusLabel } from '../../utils/aiKeyUtils'

export interface AIKeyTestModalProps {
  /** The label of the key that was tested. */
  keyLabel: string
  result: AIKeyTestResult
  onClose: () => void
}

/** "Connection Test": the read-only outcome of a connection test (the status the key has now, the model and the token counts of the test call). The API's message is shown in the toast. */
export function AIKeyTestModal({ keyLabel, result, onClose }: AIKeyTestModalProps) {
  //#region Render
  return (
    <Modal
      id="dlgAIKeyTest"
      open
      onClose={onClose}
      title="Connection Test"
      description={keyLabel}
      footer={<Button startIcon={<Icon as={X} />} id="btnCloseAIKeyTest" variant="outline" onClick={onClose}>Close</Button>}
    >
      <Grid cols={2}>
        <Fact id="txtKeyTestStatus" label="Status" value={<Badge tone={AI_KEY_STATUS_TONES[result.status]} dot>{aiKeyStatusLabel(result.status)}</Badge>} />
        <Fact id="txtKeyTestModel" label="Model" value={result.modelCode} />
        <Fact id="txtKeyTestInputTokens" label="Input Tokens" value={formatInteger(result.inputTokens)} />
        <Fact id="txtKeyTestOutputTokens" label="Output Tokens" value={formatInteger(result.outputTokens)} />
      </Grid>
    </Modal>
  )
  //#endregion
}

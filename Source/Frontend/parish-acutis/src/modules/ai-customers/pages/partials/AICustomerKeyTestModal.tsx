import { useState } from 'react'
import { Activity, X } from '@app/components/icons/fontAwesome'
import { errorMessage, type ApiResult } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Fact, Grid, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal } from '@app/components/ui'
import { formatInteger } from '@app/utilities/numberFormat'
import { useTestAICustomerKey } from '../../hooks/useAICustomers'
import type { AICustomerKeyTestResult } from '../../types/AICustomer.types'
import { aiCustomerKeyStatusView, aiCustomerResultTone } from '../../utils/aiCustomerUtils'

export interface AICustomerKeyTestModalProps {
  /** The own key to test. */
  keyId: number
  /** The label shown under the title. */
  keyLabel: string
  pageTitle: string
  onClose: () => void
}

/**
 * "Test Connection": sends a minimal request to the provider with one own key. The API's message is shown in the dialog and in a toast (a refused key is a warning, a busy provider an error); the
 * outcome (the status the key has now, the model and the token counts of the test call) is read-only. The key table behind the dialog refetches because the test sets the key's status.
 */
export function AICustomerKeyTestModal({ keyId, keyLabel, pageTitle, onClose }: AICustomerKeyTestModalProps) {
  //#region Hooks
  const test = useTestAICustomerKey()
  //#endregion

  //#region States
  const [outcome, setOutcome] = useState<ApiResult<AICustomerKeyTestResult> | null>(null)
  const [failure, setFailure] = useState<string>()
  //#endregion

  //#region Handlers
  const handleTest = async () => {
    setFailure(undefined)
    try {
      const result = await test.mutateAsync({ id: keyId })
      notify.result(pageTitle, result)
      setOutcome(result)
    } catch (e) {
      setOutcome(null)
      setFailure(errorMessage(e))
      notify.failure(pageTitle, e)
    }
  }
  //#endregion

  //#region Render
  const status = outcome ? aiCustomerKeyStatusView(outcome.data.status) : null
  return (
    <Modal
      id="dlgAICustomerKeyTest"
      open
      onClose={onClose}
      title="Test Connection"
      description={keyLabel}
      footer={
        <>
          <Button startIcon={<Icon as={Activity} />} id="btnRunAICustomerKeyTest" variant="primary" loading={test.isPending} onClick={() => { void handleTest() }}>Test Connection</Button>
          <Button startIcon={<Icon as={X} />} id="btnCloseAICustomerKeyTest" variant="outline" onClick={onClose} disabled={test.isPending}>Close</Button>
        </>
      }
    >
      <Stack gap={4}>
        <Text id="txtKeyTestNote" size="sm" tone="muted">Sends a minimal request to the provider with this key and shows the answer.</Text>
        <Show when={failure}>
          <Alert tone="danger" title={pageTitle}>{failure}</Alert>
        </Show>
        <Show when={outcome}>
          <Alert tone={aiCustomerResultTone(outcome?.statusCode ?? 0)} title={pageTitle}>{outcome?.statusMessage}</Alert>
          <Grid cols={2}>
            <Fact id="txtKeyTestStatus" label="Status" value={status ? <Badge tone={status.tone} dot>{status.label}</Badge> : undefined} />
            <Fact id="txtKeyTestModel" label="Model" value={outcome?.data.modelCode} />
            <Fact id="txtKeyTestInputTokens" label="Input Tokens" value={formatInteger(outcome?.data.inputTokens)} />
            <Fact id="txtKeyTestOutputTokens" label="Output Tokens" value={formatInteger(outcome?.data.outputTokens)} />
          </Grid>
        </Show>
      </Stack>
    </Modal>
  )
  //#endregion
}

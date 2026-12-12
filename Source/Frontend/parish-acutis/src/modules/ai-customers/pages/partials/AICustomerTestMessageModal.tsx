import { useState } from 'react'
import { Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormTextarea } from '@app/components/formControls'
import { Fact, Grid, Stack } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { formatInteger } from '@app/utilities/numberFormat'
import { useSendAICustomerTestMessage } from '../../hooks/useAICustomers'
import type { AICustomerTestMessageFormValues, AICustomerTestMessageResult } from '../../types/AICustomer.types'
import { aiCustomerKeySourceLabel, emptyTestMessage, toTestMessageInput } from '../../utils/aiCustomerUtils'
import { AI_CUSTOMER_TEST_MESSAGE_LIMITS, aiCustomerTestMessageSchema } from '../../validators/AICustomer.validator'

interface TestMessageFormProps {
  accountId: number
  pageTitle: string
  onClose: () => void
  onSent: (result: AICustomerTestMessageResult) => void
}

/** The optional message of the dialog. A refused call (the customer cannot be used, the provider refused or is busy) shows the API's message in the form. */
function TestMessageForm({ accountId, pageTitle, onClose, onSent }: TestMessageFormProps) {
  //#region Hooks
  const send = useSendAICustomerTestMessage()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<AICustomerTestMessageFormValues>({
    resolver: zodResolver(aiCustomerTestMessageSchema),
    defaultValues: emptyTestMessage(),
  })
  //#endregion

  //#region Handlers
  const handleValid = async (values: AICustomerTestMessageFormValues) => {
    setFormError(undefined)
    try {
      const result = await send.mutateAsync(toTestMessageInput(accountId, values))
      notify.result(pageTitle, result)
      onSent(result.data)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<AICustomerTestMessageFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formAICustomerTestMessage" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextarea
        id="txtaTestMessage"
        control={control}
        name="message"
        label="Message"
        rows={4}
        placeholder="Enter message"
        hint="Leave empty to send the default greeting."
        maxLength={AI_CUSTOMER_TEST_MESSAGE_LIMITS.messageMaxLength}
        showCount
      />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Send} />} id="btnSendTestMessage" type="submit" variant="primary" loading={isSubmitting}>Send</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelTestMessage" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** The read-only outcome: the reply (plain text, never HTML) and the figures of the call. */
function TestMessageResult({ result, onClose }: { result: AICustomerTestMessageResult; onClose: () => void }) {
  //#region Render
  return (
    <Stack gap={4}>
      <Fact id="txtTestReply" label="Reply" value={result.reply} multiline />
      <Grid cols={3}>
        <Fact id="txtTestModel" label="Model" value={result.modelCode} />
        <Fact id="txtTestKeySource" label="Key Source" value={aiCustomerKeySourceLabel(result.keySource)} />
        <Fact id="txtTestLatency" label="Latency (ms)" value={formatInteger(result.latencyMs)} />
        <Fact id="txtTestInputTokens" label="Input Tokens" value={formatInteger(result.inputTokens)} />
        <Fact id="txtTestOutputTokens" label="Output Tokens" value={formatInteger(result.outputTokens)} />
        <Fact id="txtTestWeightedTokens" label="Weighted Tokens" value={formatInteger(result.weightedTokens)} />
        <Fact id="txtTestCacheReadTokens" label="Cache Read Tokens" value={formatInteger(result.cacheReadTokens)} />
        <Fact id="txtTestCacheWriteTokens" label="Cache Write Tokens" value={formatInteger(result.cacheWriteTokens)} />
        <Fact id="txtTestRequestId" label="Request Id" value={String(result.requestId)} />
      </Grid>
      <FormActions variant="inline">
        <Button startIcon={<Icon as={X} />} id="btnCloseTestMessage" variant="outline" onClick={onClose}>Close</Button>
      </FormActions>
    </Stack>
  )
  //#endregion
}

export interface AICustomerTestMessageModalProps {
  /** The AI customer whose key and model are used. */
  accountId: number
  /** The customer name shown under the title. */
  customerName: string
  pageTitle: string
  onClose: () => void
}

/** "Send Test Message": sends one short message through the key and model of the customer, then shows the reply and the token figures read-only. */
export function AICustomerTestMessageModal({ accountId, customerName, pageTitle, onClose }: AICustomerTestMessageModalProps) {
  //#region States
  const [result, setResult] = useState<AICustomerTestMessageResult | null>(null)
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgAICustomerTestMessage"
      open
      onClose={onClose}
      title="Send Test Message"
      description="The test is recorded as usage of this customer."
      size="lg"
    >
      <Stack gap={4}>
        <Fact id="txtTestCustomer" label="Customer" value={customerName} />
        {result === null ? (
          <>
            <TestMessageForm accountId={accountId} pageTitle={pageTitle} onClose={onClose} onSent={setResult} />
          </>
        ) : (
          <TestMessageResult result={result} onClose={onClose} />
        )}
      </Stack>
    </Modal>
  )
  //#endregion
}

import { useState } from 'react'
import { Save, Trash2, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormNativeSelect, FormRequiredNote, FormTextField, FileUpload } from '@app/components/form'
import { Fact, Show } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUnsavedChangesGuard } from '@modules/event-context'
import { useCreateExpense, useDeleteExpenseAttachment, useUpdateExpense, useUploadExpenseAttachment } from '../../hooks/useBudgets'
import type { Expense, ExpenseFormValues } from '../../types/Budget.types'
import { EXPENSE_STATUS_OPTIONS, amountText, emptyExpense, toExpenseFormValues, toExpenseInput } from '../../utils/budgetUtils'
import { BUDGET_CODES, BUDGET_FIELD_LIMITS, BUDGET_FILE_LIMITS, BUDGET_MESSAGES, availableBalance, expenseSchema, isOverBalance, validateExpenseAttachment } from '../../validators/Budget.validator'

export interface ExpenseModalProps {
  eventId: number
  budgetId: number
  /** What is left of the fund allotted of the budget before this dialog changes anything; an edited expense may use its own amount again. */
  balanceAmount: number
  /** The expense to edit; `null` for an add. */
  expense: Expense | null
  /** The currency of the event, shown as the hint of the amount. */
  currencyCode: string
  /** False for a Read Only role, a Completed event or a switched-off module: every field is read only and there is no Save. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
  onClose: () => void
}

/**
 * The expense dialog, one for an add and an edit: Payment For, Amount, Payment Status, the Payment Date of a paid expense and one optional attachment
 * (PDF, PNG or JPEG, at most 2 MB). The attachment is sent after the expense is saved and replaces the stored one; an edit can also remove it. The
 * API checks every rule again (a payment date in the future, an expense above the balance of the budget).
 */
export function ExpenseModal({ eventId, budgetId, balanceAmount, expense, currencyCode, canChange, pageTitle, onClose }: ExpenseModalProps) {
  //#region Hooks
  const create = useCreateExpense()
  const update = useUpdateExpense()
  const upload = useUploadExpenseAttachment()
  const removeAttachment = useDeleteExpenseAttachment()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [files, setFiles] = useState<File[]>([])
  const [askRemove, setAskRemove] = useState(false)
  //#endregion

  //#region Form
  const { control, handleSubmit, setError, formState: { isSubmitting, isDirty } } = useForm<ExpenseFormValues>({
    resolver: zodResolver(expenseSchema),
    defaultValues: expense ? toExpenseFormValues(expense) : emptyExpense(),
  })
  const status = useWatch({ control, name: 'status' })
  const guard = useUnsavedChangesGuard(isDirty || files.length > 0, onClose)
  //#endregion

  //#region Functions
  const available = availableBalance(balanceAmount, expense?.amount)
  //#endregion

  //#region Handlers
  const onValid = async (values: ExpenseFormValues) => {
    setFormError(undefined)
    if (values.amount !== undefined && isOverBalance(values.amount, available)) {
      setError('amount', { message: BUDGET_MESSAGES.expenseOverBalance })
      return
    }
    const file = values.status === BUDGET_CODES.expensePaid ? files[0] : undefined
    const problem = file ? validateExpenseAttachment(file) : undefined
    if (problem) {
      notify.warning(pageTitle, problem)
      return
    }
    try {
      const input = toExpenseInput(values)
      let expenseId: number
      if (expense) {
        notify.result(pageTitle, await update.mutateAsync({ eventId, id: expense.id, input }))
        expenseId = expense.id
      } else {
        const created = await create.mutateAsync({ eventId, budgetId, input })
        notify.result(pageTitle, created)
        expenseId = created.data
      }
      if (file) {
        try {
          notify.result(pageTitle, await upload.mutateAsync({ eventId, id: expenseId, file }))
        } catch (e) {
          notify.failure(pageTitle, e)
        }
      }
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<ExpenseFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const confirmRemoveAttachment = () => {
    if (!expense) return
    removeAttachment.mutate({ eventId, id: expense.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setAskRemove(false); onClose() },
      onError: (e) => { notify.failure(pageTitle, e); setAskRemove(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgExpense" open onClose={onClose} title={expense ? (canChange ? 'Edit Expense' : 'View Expense') : 'Add Expense'} size="lg">
      <Form id="formExpense" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <FormRequiredNote id="txtExpenseRequiredNote" placement="inline" />
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtExpenseName" name="name" label="Payment For" required autoFocus placeholder="Enter payment for" maxLength={BUDGET_FIELD_LIMITS.expenseName} disabled={!canChange} />
          <FormTextField
            control={control}
            id="txtExpenseAmount"
            name="amount"
            label="Amount"
            type="number"
            required
            placeholder="Enter amount"
            hint={`${currencyCode === '' ? '' : `In ${currencyCode}. `}Balance available: ${amountText(available, currencyCode)}.`}
            min={BUDGET_FIELD_LIMITS.expenseAmountMin}
            max={BUDGET_FIELD_LIMITS.amountMax}
            step={BUDGET_FIELD_LIMITS.amountStep}
            disabled={!canChange}
          />
          <FormNativeSelect control={control} id="ddlExpenseStatus" name="status" label="Payment Status" required options={[...EXPENSE_STATUS_OPTIONS]} disabled={!canChange} />
          <Show when={status === BUDGET_CODES.expensePaid}>
            <FormTextField control={control} id="dtpExpensePaymentDate" name="paymentDate" label="Payment Date" type="date" required placeholder="Select payment date" disabled={!canChange} />
          </Show>
        </FormGrid>

        <Show when={expense?.hasAttachment}>
          <Fact id="txtExpenseAttachmentName" label="Current Attachment" value={expense?.attachmentName} />
        </Show>
        <Show when={canChange && status === BUDGET_CODES.expensePaid}>
          <FileUpload
            id="fileExpenseAttachment"
            label={expense?.hasAttachment ? 'Replace Attachment' : 'Attachment'}
            hint="A PDF, PNG or JPEG file of at most 2 MB, sent after the expense is saved. Only a paid expense can have an attachment."
            value={files}
            onChange={setFiles}
            extensions={BUDGET_FILE_LIMITS.extensions}
            maxSizeMb={BUDGET_FILE_LIMITS.maxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
        </Show>

        <FormActions variant="inline">
          <Show when={canChange}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveExpense" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Show when={canChange && expense?.hasAttachment}>
            <Button startIcon={<Icon as={Trash2} />} id="btnRemoveExpenseAttachment" variant="danger" onClick={() => { setAskRemove(true) }} disabled={isSubmitting}>Remove Attachment</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelExpense" variant="outline" onClick={guard.requestLeave} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      <ConfirmDialog id="dlgDiscardExpense" {...guard.dialogProps} />
      <ConfirmDialog
        id="dlgRemoveExpenseAttachment"
        open={askRemove}
        title="Remove Attachment"
        message={`The Attachment ${expense?.attachmentName ?? ''} Will Be Removed. This Cannot Be Undone.`}
        confirmLabel="Remove"
        tone="danger"
        loading={removeAttachment.isPending}
        onConfirm={confirmRemoveAttachment}
        onCancel={() => { setAskRemove(false) }}
      />
    </Modal>
  )
  //#endregion
}

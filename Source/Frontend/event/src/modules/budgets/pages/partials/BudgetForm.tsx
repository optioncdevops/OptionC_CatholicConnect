import { useMemo, useState } from 'react'
import { Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormNativeSelect, FormRequiredNote, FormSection, FormSpan, FormTextField, FormTextarea } from '@app/components/form'
import { Fact, Grid, Show } from '@app/components/layout'
import { Button, ConfirmDialog, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUnsavedChangesGuard } from '@modules/event-context'
import { useCreateBudget, useUpdateBudget } from '../../hooks/useBudgets'
import type { BudgetDetail, BudgetFormState, BudgetFormValues, BudgetLookup } from '../../types/Budget.types'
import { amountText, budgetListPath, budgetStatusLabel, emptyBudget, toCategoryOptions, toFormValues, toInput } from '../../utils/budgetUtils'
import { BUDGET_FIELD_LIMITS, budgetSchema } from '../../validators/Budget.validator'

export interface BudgetFormProps {
  eventId: number
  /** The budget to edit; `null` for an add. */
  budget: BudgetDetail | null
  /** The categories of the parish for the Category select. */
  categories: BudgetLookup[]
  /** The currency of the event, shown with the amounts. */
  currencyCode: string
  /** False for a Read Only role, a Completed event or a switched-off module: every field is read only and there is no Save. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/**
 * The budget form, one for an add and an edit: name, category, estimated cost, fund allotted and notes; an edit also shows the totals the API
 * computed (expenses, paid, balance, status). A saved add opens the edit of the new budget (its expenses come next); a saved edit returns to the list.
 * The API checks every rule again (a name already used in the event, a category of the parish, a fund allotted not below the expenses).
 */
export function BudgetForm({ eventId, budget, categories, currencyCode, canChange, pageTitle }: BudgetFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const create = useCreateBudget()
  const update = useUpdateBudget()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<BudgetFormValues>({
    resolver: zodResolver(budgetSchema),
    defaultValues: budget ? toFormValues(budget) : emptyBudget(),
  })
  //#endregion

  //#region Functions
  const categoryOptions = useMemo(() => toCategoryOptions(categories), [categories])
  const goToList = () => { void navigate(budgetListPath(eventId)) }
  const guard = useUnsavedChangesGuard(isDirty, goToList)
  //#endregion

  //#region Handlers
  const onValid = async (values: BudgetFormValues) => {
    setFormError(undefined)
    try {
      if (budget) {
        notify.result(pageTitle, await update.mutateAsync({ eventId, id: budget.id, input: toInput(values) }))
        goToList()
        return
      }
      const result = await create.mutateAsync({ eventId, input: toInput(values) })
      notify.result(pageTitle, result)
      const next: BudgetFormState = { eventId, id: result.data }
      void navigate('/edit-budget', { state: next, replace: true })
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<BudgetFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formBudget" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtBudgetRequiredNote" />
      <FormSection id="sectionBudget" title="Budget">
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtBudgetName" name="name" label="Budget Name" required autoFocus placeholder="Enter budget name" maxLength={BUDGET_FIELD_LIMITS.name} disabled={!canChange} />
          <FormNativeSelect control={control} id="ddlBudgetCategory" name="categoryId" label="Category" required placeholder="Select category" options={categoryOptions} hint="The kind of cost, like Venue or Food And Drink. Change the list under Setup, Budget Categories." disabled={!canChange} />
          <FormTextField
            control={control}
            id="txtBudgetEstimated"
            name="estimatedAmount"
            label="Estimated Cost"
            type="number"
            required
            placeholder="Enter estimated cost"
            hint={currencyCode === '' ? undefined : `In ${currencyCode}.`}
            min={BUDGET_FIELD_LIMITS.amountMin}
            max={BUDGET_FIELD_LIMITS.amountMax}
            step={BUDGET_FIELD_LIMITS.amountStep}
            disabled={!canChange}
          />
          <FormTextField
            control={control}
            id="txtBudgetAllotted"
            name="fundAllotted"
            label="Fund Allotted"
            type="number"
            required
            placeholder="Enter fund allotted"
            hint="Cannot be less than the expenses of this budget."
            min={BUDGET_FIELD_LIMITS.amountMin}
            max={BUDGET_FIELD_LIMITS.amountMax}
            step={BUDGET_FIELD_LIMITS.amountStep}
            disabled={!canChange}
          />
          <FormSpan>
            <FormTextarea control={control} id="txtaBudgetNotes" name="notes" label="Notes" placeholder="Enter notes" maxLength={BUDGET_FIELD_LIMITS.notes} showCount disabled={!canChange} />
          </FormSpan>
        </FormGrid>
      </FormSection>

      <Show when={budget}>
        <FormSection id="sectionBudgetTotals" title="Totals" description="Worked out by the system from the expenses of this budget.">
          <Grid cols={4}>
            <Fact id="txtBudgetExpenseTotal" label="Expenses" value={amountText(budget?.expenseTotal ?? 0, currencyCode)} />
            <Fact id="txtBudgetPaidTotal" label="Paid" value={amountText(budget?.paidTotal ?? 0, currencyCode)} />
            <Fact id="txtBudgetBalance" label="Balance" value={amountText(budget?.balanceAmount ?? 0, currencyCode)} />
            <Fact id="txtBudgetStatus" label="Status" value={budget ? budgetStatusLabel(budget) : undefined} />
          </Grid>
        </FormSection>
      </Show>

      <FormActions variant={budget ? 'inline' : 'bar'}>
        <Show when={canChange}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveBudget" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelBudget" variant="outline" onClick={guard.requestLeave} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
      <ConfirmDialog id="dlgDiscardBudget" {...guard.dialogProps} />
    </Form>
  )
  //#endregion
}

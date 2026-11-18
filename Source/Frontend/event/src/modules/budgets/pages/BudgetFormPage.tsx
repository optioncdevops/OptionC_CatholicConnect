import { Navigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { BudgetLockNotice } from '../components/BudgetLockNotice'
import { useBudgetForm } from '../hooks/useBudgets'
import { budgetListPath, toBudgetFormState } from '../utils/budgetUtils'
import { BudgetForm } from './partials/BudgetForm'
import { ExpensesCard } from './partials/ExpensesCard'
import { EventBand, useRouteIdentity } from '@modules/event-context'

const PAGE_TITLE = 'Budget Details'

/**
 * Add (`/add-budget`) and edit (`/edit-budget`) a budget of one event; the event and the budget id travel in the router state (rule F-22), a page
 * opened without them returns to the list. An edit also shows the Expenses card (the expense table, the expense dialog and the attachments); a saved
 * add opens the edit of the new budget so its expenses can be added. The form is read only (no Save, no expense change) for a Read Only role, a
 * Completed event or an event whose Budget module is off: the list opens it as View then.
 */
export default function BudgetFormPage() {
  //#region Hooks
  const access = useFeatureAccess('/budgets')
  const formState = toBudgetFormState(useRouteIdentity())
  const eventId = formState?.eventId ?? 0
  const form = useBudgetForm(eventId, formState?.id ?? 0)
  //#endregion

  //#region Render
  if (!formState) return <Navigate to="/budgets" replace />
  if (form.isLoading) return <PageSpinner />
  if (form.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(form.error)}</Alert>
  if (!form.data) return <PageSpinner />

  const data = form.data
  const canChange = access.canWrite && !data.isCompleted && data.isModuleEnabled
  if (formState.id === undefined && !canChange) return <Navigate to={budgetListPath(eventId)} replace />
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <EventBand id="txtBudgetEventName" eventId={eventId} name={data.eventName} />
      <BudgetLockNotice pageTitle={PAGE_TITLE} isCompleted={data.isCompleted} isModuleEnabled={data.isModuleEnabled} />
      <BudgetForm key={data.budget?.id ?? 0} eventId={eventId} budget={data.budget} categories={data.categories} currencyCode={data.currencyCode} canChange={canChange} pageTitle={PAGE_TITLE} />
      <Show when={data.budget}>
        <ExpensesCard eventId={eventId} budgetId={data.budget?.id ?? 0} balanceAmount={data.budget?.balanceAmount ?? 0} currencyCode={data.currencyCode} canChange={canChange} pageTitle={PAGE_TITLE} />
      </Show>
    </Stack>
  )
  //#endregion
}

import { ChartColumn } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { FilterAction, FilterBar } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import type { ReportRangeFormValues } from '../../types/Report.types'
import { reportRangeSchema } from '../../validators/Report.validator'

export interface RangeFilterFormProps {
  /** Id of the form (`formBirthdayReport`). */
  id: string
  pageTitle: string
  /** The filters shown first (the applied ones). */
  defaultValues: ReportRangeFormValues
  /** True while the report reads. */
  loading: boolean
  onApply: (values: ReportRangeFormValues) => void
}

/**
 * The Date From / Date To filters of a range report (Birthday Report, Member Statistics, Member Notes) with Show Report: both days are required and the last
 * may not be before the first (the API validator is authoritative); an invalid submit shows the inline errors and one toast and reads nothing.
 */
export function RangeFilterForm({ id, pageTitle, defaultValues, loading, onApply }: RangeFilterFormProps) {
  //#region Form
  const { control, handleSubmit } = useForm<ReportRangeFormValues>({ resolver: zodResolver(reportRangeSchema), defaultValues })
  //#endregion

  //#region Handlers
  const onInvalid = (errors: FieldErrors<ReportRangeFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id={id} onSubmit={(e) => { void handleSubmit(onApply, onInvalid)(e) }}>
      <FormRequiredNote id="txtRequiredNote" />
      <FilterBar>
        <FormTextField control={control} id="dtpFromDate" name="fromDate" label="Date From" type="date" required autoFocus placeholder="Select date from" />
        <FormTextField control={control} id="dtpToDate" name="toDate" label="Date To" type="date" required placeholder="Select date to" />
        <FilterAction flush>
          <Button startIcon={<Icon as={ChartColumn} />} id="btnShowReport" type="submit" variant="primary" loading={loading}>Show Report</Button>
        </FilterAction>
      </FilterBar>
    </Form>
  )
  //#endregion
}

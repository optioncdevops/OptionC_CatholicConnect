import { ChartColumn, Filter } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormSelect, FormTextField } from '@app/components/formControls'
import { Grid } from '@app/components/layout'
import { Button, Icon, SecondaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import type { ClusterDashboardFilterValues, ClusterDashboardParish } from '../../types/ClusterDashboard.types'
import { toParishFilterOptions } from '../../utils/clusterDashboardUtils'
import { clusterDashboardFilterSchema } from '../../validators/ClusterDashboard.validator'
import { ClusterCardTitle } from './ClusterCardTitle'

export interface ClusterFilterFormProps {
  pageTitle: string
  /** The filters shown first (the applied ones). */
  defaultValues: ClusterDashboardFilterValues
  /** The parishes of the cluster. */
  parishes: readonly ClusterDashboardParish[]
  /** True while the dashboard reads. */
  loading: boolean
  onApply: (values: ClusterDashboardFilterValues) => void
}

/**
 * The filter of the Cluster Dashboard and its reports: one parish of the cluster or all (empty), and the period of the sacrament and request counts (both days
 * required, in order, at most ten years; the API validator is authoritative). Show sits in the card's header and the three fields share the row evenly (one under the
 * other on a phone), so no field changes its size with its value. An invalid submit shows the inline errors and one toast and reads nothing.
 */
export function ClusterFilterForm({ pageTitle, defaultValues, parishes, loading, onApply }: ClusterFilterFormProps) {
  //#region Form
  const { control, handleSubmit } = useForm<ClusterDashboardFilterValues>({ resolver: zodResolver(clusterDashboardFilterSchema), defaultValues })
  //#endregion

  //#region Handlers
  const onInvalid = (errors: FieldErrors<ClusterDashboardFilterValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formClusterDashboard" onSubmit={(e) => { void handleSubmit(onApply, onInvalid)(e) }}>
      <SecondaryCard
        id="cardClusterFilter"
        title={<ClusterCardTitle icon={Filter} title="Show Figures For" />}
        description="One parish or the whole cluster, and the period of the sacraments and requests"
        actions={<Button id="btnShowClusterDashboard" type="submit" variant="primary" startIcon={<Icon as={ChartColumn} />} loading={loading}>Show</Button>}
      >
        <Grid cols={3}>
          <FormSelect control={control} id="ddlClusterParish" name="parishId" label="Parish" placeholder="All parishes" options={toParishFilterOptions(parishes)} searchable={false} />
          <FormTextField control={control} id="dtpClusterFromDate" name="fromDate" label="Date From" type="date" required placeholder="Select date from" />
          <FormTextField control={control} id="dtpClusterToDate" name="toDate" label="Date To" type="date" required placeholder="Select date to" />
        </Grid>
      </SecondaryCard>
    </Form>
  )
  //#endregion
}

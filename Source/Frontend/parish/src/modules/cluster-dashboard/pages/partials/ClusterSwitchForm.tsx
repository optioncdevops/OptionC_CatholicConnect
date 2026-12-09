import { ArrowRightLeft } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormSelect } from '@app/components/formControls'
import { Button, Icon, SecondaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import type { ClusterDashboardParish, ClusterSwitchFormValues } from '../../types/ClusterDashboard.types'
import { switchParishId, toSwitchOptions } from '../../utils/clusterDashboardUtils'
import { clusterSwitchSchema } from '../../validators/ClusterDashboard.validator'
import { ClusterCardTitle } from './ClusterCardTitle'

export interface ClusterSwitchFormProps {
  pageTitle: string
  /** The parishes of the cluster. */
  parishes: readonly ClusterDashboardParish[]
  /** True while the switch runs. */
  loading: boolean
  onSwitch: (parishId: number) => void
}

/**
 * The parish switch of the cluster, a card beside the filter: Switch Parish in the card's header and the list of the parishes of the cluster under it, as wide as the
 * card (a long name ends in an ellipsis, so the field never changes its size). It opens the chosen parish's workspace (the API issues a new session for it; the user
 * keeps the rights of the own parish). The parish the user works in now is the line under the page title.
 */
export function ClusterSwitchForm({ pageTitle, parishes, loading, onSwitch }: ClusterSwitchFormProps) {
  //#region Form
  const { control, handleSubmit } = useForm<ClusterSwitchFormValues>({ resolver: zodResolver(clusterSwitchSchema), defaultValues: { parishId: '' } })
  //#endregion

  //#region Handlers
  const onValid = (values: ClusterSwitchFormValues) => {
    const parishId = switchParishId(values)
    if (parishId !== undefined) onSwitch(parishId)
  }
  const onInvalid = (errors: FieldErrors<ClusterSwitchFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formClusterSwitch" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }}>
      <SecondaryCard
        id="cardClusterSwitch"
        title={<ClusterCardTitle icon={ArrowRightLeft} title="Switch Parish" />}
        description="Work in another parish of the cluster"
        actions={<Button id="btnSwitchParish" type="submit" variant="primary" startIcon={<Icon as={ArrowRightLeft} />} loading={loading}>Switch Parish</Button>}
      >
        <FormSelect control={control} id="ddlSwitchParish" name="parishId" label="Switch To Parish" placeholder="Select parish" options={toSwitchOptions(parishes)} clearable={false} searchable={false} />
      </SecondaryCard>
    </Form>
  )
  //#endregion
}

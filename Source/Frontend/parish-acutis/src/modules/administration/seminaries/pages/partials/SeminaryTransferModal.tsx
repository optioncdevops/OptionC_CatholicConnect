import { useCallback, useMemo, useState } from 'react'
import { ArrowRightLeft, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRadioGroup, FormRequiredNote, FormSelect, FormTextField, FormTextarea } from '@app/components/formControls'
import { Fact, Grid, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, Modal, Skeleton } from '@app/components/ui'
import { useClearStaleValue } from '@app/hooks/useClearStaleValue'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSeminary, useSeminaryOptions, useTransferSeminary } from '../../hooks/useSeminaries'
import type { Seminary, SeminaryOptions, SeminaryTransferFormValues } from '../../types/Seminary.types'
import { emptyTransfer, transferOwnerTypeOptionsFor, isStaleProvince, provincesOfCongregation, seminaryOwnerTypeLabel, toCurrentOwner, toSelectOptions, toTransferInput } from '../../utils/seminaryUtils'
import { SEMINARY_FIELD_LIMITS, SEMINARY_OWNER_CONGREGATION, SEMINARY_OWNER_DIOCESE, seminaryTransferSchema } from '../../validators/Seminary.validator'

/** The Transfer Ownership dialog of the seminary list: loads the seminary (its current owner) and the owner lists, then shows the form. */
export default function SeminaryTransferModal({ seminaryId, seminaryName, pageTitle, onClose }: { seminaryId: number; seminaryName: string; pageTitle: string; onClose: () => void }) {
  //#region Hooks
  const seminary = useSeminary(seminaryId)
  const options = useSeminaryOptions()
  //#endregion

  //#region Render
  const loadError = seminary.error ?? options.error
  return (
    <Modal id="dlgTransferSeminary" open onClose={onClose} title="Transfer Ownership" description={seminaryName} size="lg">
      <Show when={loadError}>
        <Stack gap={4}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(loadError)}</Alert>
          <FormActions variant="inline">
            <Button startIcon={<Icon as={X} />} id="btnCancelTransfer" variant="outline" onClick={onClose}>Cancel</Button>
          </FormActions>
        </Stack>
      </Show>
      <Show when={!loadError && (seminary.isLoading || options.isLoading)}>
        <Stack gap={3}>
          <Skeleton height="md" />
          <Skeleton height="md" />
          <Skeleton height="md" />
        </Stack>
      </Show>
      {!loadError && seminary.data && options.data ? <SeminaryTransferForm seminary={seminary.data} options={options.data} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}

/** The form of the dialog: the current owner, the new owner, the reason and the effective date. */
function SeminaryTransferForm({ seminary, options, pageTitle, onClose }: { seminary: Seminary; options: SeminaryOptions; pageTitle: string; onClose: () => void }) {
  //#region Hooks
  const transfer = useTransferSeminary()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => seminaryTransferSchema(toCurrentOwner(seminary)), [seminary])
  const { control, handleSubmit, setValue, formState: { isDirty, isSubmitting } } = useForm<SeminaryTransferFormValues>({ resolver: zodResolver(schema), defaultValues: emptyTransfer(seminary.seminaryType) })
  const [ownerType, ownerCongregationId, ownerProvinceId] = useWatch({ control, name: ['ownerType', 'ownerCongregationId', 'ownerProvinceId'] })
  //#endregion

  //#region Functions
  const ownerTypeOptions = useMemo(() => transferOwnerTypeOptionsFor(seminary.seminaryType), [seminary.seminaryType])
  const dioceseOptions = useMemo(() => toSelectOptions(options.dioceses), [options.dioceses])
  const congregationOptions = useMemo(() => toSelectOptions(options.congregations), [options.congregations])
  const provinceOptions = useMemo(() => provincesOfCongregation(options.provinces, ownerCongregationId), [options.provinces, ownerCongregationId])
  const clearProvince = useCallback(() => { setValue('ownerProvinceId', '') }, [setValue])
  //#endregion

  //#region Effects
  useClearStaleValue(isStaleProvince(options.provinces, ownerCongregationId, ownerProvinceId), ownerProvinceId !== '', clearProvince)
  //#endregion

  //#region Handlers
  const handleValid = async (values: SeminaryTransferFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await transfer.mutateAsync(toTransferInput(seminary.id, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<SeminaryTransferFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Form id="formTransferSeminary" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
      <Grid cols={3}>
        <Fact id="txtCurrentOwnerType" label="Current Owner Type" value={seminaryOwnerTypeLabel(seminary.ownerType)} />
        <Fact id="txtCurrentOwner" label="Current Owner" value={seminary.ownerName} />
        <Fact id="txtCurrentProvince" label="Current Province" value={seminary.ownerProvinceName} />
      </Grid>
      <FormRequiredNote id="txtTransferRequiredNote" />
      <FormRadioGroup id="rdoNewOwnerType" control={control} name="ownerType" legend="New Owner Type" required inline options={ownerTypeOptions} />
      <FormGrid cols={2}>
        <Show when={ownerType === SEMINARY_OWNER_DIOCESE}>
          <FormSelect id="ddlNewOwnerDiocese" control={control} name="ownerDioceseId" label="Diocese" required placeholder="Select diocese" options={dioceseOptions} />
        </Show>
        <Show when={ownerType === SEMINARY_OWNER_CONGREGATION}>
          <FormSelect id="ddlNewOwnerCongregation" control={control} name="ownerCongregationId" label="Congregation" required placeholder="Select congregation" options={congregationOptions} />
          <FormSelect id="ddlNewOwnerProvince" control={control} name="ownerProvinceId" label="Province" placeholder="Select province" options={provinceOptions} disabled={ownerCongregationId === ''} />
        </Show>
        <FormTextField id="dtpEffectiveDate" control={control} name="effectiveDate" label="Effective Date" required type="date" placeholder="Select effective date" />
      </FormGrid>
      <FormTextarea id="txtaTransferReason" control={control} name="reason" label="Reason" required placeholder="Enter the reason for the transfer" maxLength={SEMINARY_FIELD_LIMITS.transferReason} showCount />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={ArrowRightLeft} />} id="btnSaveTransfer" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelTransfer" variant="outline" onClick={onClose}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

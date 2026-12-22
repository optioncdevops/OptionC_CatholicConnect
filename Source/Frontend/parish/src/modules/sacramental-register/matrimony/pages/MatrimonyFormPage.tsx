import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useCreateMatrimony, useMatrimony, useMatrimonyOptions, useUpdateMatrimony } from '../hooks/useMatrimonies'
import type { MatrimonyFormValues, MatrimonyMember } from '../types/Matrimony.types'
import { emptyMatrimony, matrimonyIdFromState, matrimonyStoredMember, toMatrimonyFormValues, toMatrimonyInput, toMatrimonyUpdateInput } from '../utils/matrimonyUtils'
import { MATRIMONY_FIELD_LIMITS, matrimonySchema } from '../validators/Matrimony.validator'
import { SpouseFields } from './partials/SpouseFields'

const PAGE_TITLE = 'Matrimony Details'

/**
 * Add (`/add-matrimony`) and edit (`/edit-matrimony`, the id in `location.state`) a matrimony entry of the signed-in user's parish. The groom and the bride are
 * each a member of the parish chosen in its select (searched on the server; choosing one fills the names, the date of birth and the parents of the member's
 * baptism) or a non-member typed in (decision P30; the legacy linked one spouse only). A linked spouse needs a baptism, an entry or a date on the member profile
 * (P31): the form shows the rule as soon as the member is chosen, the API enforces it. The Matrimony Id is typed only when the parish types its codes; otherwise
 * the server gives it, and it never changes. The place and the minister start as the parish name and the pastor. Cancel and a saved form return to the list.
 */
export default function MatrimonyFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess('/matrimony')
  const isEdit = location.pathname === '/edit-matrimony'
  const id = isEdit ? matrimonyIdFromState(location.state) : undefined
  const existing = useMatrimony(id)
  const options = useMatrimonyOptions()
  const create = useCreateMatrimony()
  const update = useUpdateMatrimony()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  /** The member whose data was last copied into each side. */
  const [appliedGroom, setAppliedGroom] = useState<MatrimonyMember>()
  const [appliedBride, setAppliedBride] = useState<MatrimonyMember>()
  //#endregion

  //#region Form
  const codeRequired = !isEdit && options.data?.isAutomaticCode === false
  const unbaptised = useMemo(() => [appliedGroom, appliedBride].filter((member) => member?.baptismDate === null).map((member) => idToText(member?.id ?? null)), [appliedGroom, appliedBride])
  const schema = useMemo(() => matrimonySchema(codeRequired, unbaptised), [codeRequired, unbaptised])
  const stored = useMemo(() => (isEdit ? (existing.data ? toMatrimonyFormValues(existing.data) : undefined) : (options.data ? emptyMatrimony(options.data) : undefined)), [isEdit, existing.data, options.data])
  const { control, handleSubmit, setValue, getValues, formState: { isSubmitting, isDirty } } = useForm<MatrimonyFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyMatrimony(),
    values: stored,
  })
  const marriageDate = useWatch({ control, name: 'marriageDate' })
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const goToList = () => { void navigate('/matrimony') }
  //#endregion

  //#region Handlers
  const handleValid = async (values: MatrimonyFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, id === undefined ? await create.mutateAsync(toMatrimonyInput(values)) : await update.mutateAsync(toMatrimonyUpdateInput(id, values)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<MatrimonyFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to="/matrimony" replace />
  if ((isEdit && existing.isLoading) || options.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>
  if (options.error || !options.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>

  const codeShown = isEdit || !options.data.isAutomaticCode
  const maxBirthDate = marriageDate || today

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formMatrimony" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <SpouseFields side="groom" control={control} setValue={setValue} getValues={getValues} canWrite={access.canWrite} stored={existing.data ? matrimonyStoredMember(existing.data, 'groom') : undefined} applied={appliedGroom} onApplied={setAppliedGroom} maxBirthDate={maxBirthDate} />
        <SpouseFields side="bride" control={control} setValue={setValue} getValues={getValues} canWrite={access.canWrite} stored={existing.data ? matrimonyStoredMember(existing.data, 'bride') : undefined} applied={appliedBride} onApplied={setAppliedBride} maxBirthDate={maxBirthDate} />

        <FormSection id="sectionMarriage" title="Marriage">
          <FormGrid cols={4} compact>
            <Show when={codeShown}>
              <FormTextField control={control} id="txtMatrimonyCode" name="code" label="Matrimony Code" required={codeRequired} disabled={isEdit} placeholder="Enter matrimony code" maxLength={MATRIMONY_FIELD_LIMITS.code} />
            </Show>
            <FormTextField control={control} id="dtpMarriageDate" name="marriageDate" label="Date Of Marriage" type="date" required placeholder="Select date of marriage" max={today} />
            <FormTextField control={control} id="txtFirstWitnessName" name="firstWitnessName" label="Witness 1" required placeholder="Enter witness 1" maxLength={MATRIMONY_FIELD_LIMITS.personName} />
            <FormTextField control={control} id="txtSecondWitnessName" name="secondWitnessName" label="Witness 2" required placeholder="Enter witness 2" maxLength={MATRIMONY_FIELD_LIMITS.personName} />
            <FormTextField control={control} id="txtPlace" name="place" label="Place Of Marriage" required placeholder="Enter place of marriage" maxLength={MATRIMONY_FIELD_LIMITS.personName} />
            <FormTextField control={control} id="txtMinisterName" name="ministerName" label="Minister" required placeholder="Enter minister" maxLength={MATRIMONY_FIELD_LIMITS.personName} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionRegister" title="Register">
          <FormGrid cols={4} compact>
            <FormTextField control={control} id="txtBookNumber" name="bookNumber" label="Book Number" placeholder="Enter book number" maxLength={MATRIMONY_FIELD_LIMITS.book} />
            <FormTextField control={control} id="txtBookPage" name="bookPage" label="Page Number" placeholder="Enter page number" maxLength={MATRIMONY_FIELD_LIMITS.book} />
            <FormTextField control={control} id="txtEntryNumber" name="entryNumber" label="Entry Number" placeholder="Enter entry number" maxLength={MATRIMONY_FIELD_LIMITS.book} />
          </FormGrid>
          <FormGrid cols={4} compact>
            <FormSpan span={2}>
              <FormTextarea control={control} id="txtaNotations" name="notations" label="Notations" placeholder="Enter notations" rows={3} maxLength={MATRIMONY_FIELD_LIMITS.notations} />
            </FormSpan>
            <FormSpan span={2}>
              <FormTextarea control={control} id="txtaRemarks" name="remarks" label="Remarks" placeholder="Enter remarks" rows={3} maxLength={MATRIMONY_FIELD_LIMITS.remarks} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveMatrimony" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelMatrimony" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

import { useEffect, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Send, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Button, Icon } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { usePortalRole } from '@app/hooks/usePortalRole'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useParishOptions, useParishPresences, useProposeParish } from '../hooks/useParishes'
import type { ParishProposalFormValues } from '../types/Parish.types'
import { EMPTY_PROPOSAL, PARISH_PATHS, linkKindOptions, toParishOptions, toPresenceOptions, toProposalInput } from '../utils/parishUtils'
import { PARISH_FIELD_LIMITS, parishProposalSchema } from '../validators/Parish.validator'

const PAGE_TITLE = 'Propose Parish'

/**
 * Propose Parish (`/propose-parish`): the diocese, the parish (searched on the server among the parishes of that diocese), the link (Serves In; Entrusted for a
 * men's congregation only), Started On and notes. The proposal is Pending until the diocese approves it (RC19). Cancel and a sent proposal return to the list.
 */
export default function ParishProposalFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PORTAL_PATHS.parishes)
  const role = usePortalRole()
  const presences = useParishPresences()
  const propose = useProposeParish()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [parishSearch, setParishSearch] = useState('')
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, formState: { isSubmitting, isDirty } } = useForm<ParishProposalFormValues>({ resolver: zodResolver(parishProposalSchema), defaultValues: EMPTY_PROPOSAL })
  const presenceId = useWatch({ control, name: 'presenceId' })
  //#endregion

  //#region Functions
  const debouncedSearch = useDebounce(parishSearch, appConfig.searchDebounceMs)
  const parishes = useParishOptions(toPositiveInt(presenceId) ?? 0, debouncedSearch)
  const goToList = () => { void navigate(PARISH_PATHS.list) }
  //#endregion

  //#region Effects
  // A parish belongs to one diocese: a change of diocese clears the chosen parish and its search.
  useEffect(() => {
    setValue('parishId', '')
    setParishSearch('')
  }, [presenceId, setValue])
  //#endregion

  //#region Handlers
  const handleValid = async (values: ParishProposalFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await propose.mutateAsync(toProposalInput(values)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ParishProposalFormValues>) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formProposeParish" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionProposeParish" title="Parish">
          <Text id="txtProposeParishNote" tone="muted" size="sm">The proposal is sent to the diocese and stays Pending until the diocese approves it.</Text>
          <FormGrid cols={2}>
            <FormSelect id="ddlProposeParishDiocese" control={control} name="presenceId" label="Diocese" required placeholder="Select diocese" options={toPresenceOptions(presences.data ?? [])} loading={presences.isFetching} />
            <FormSelect id="ddlProposeParish" control={control} name="parishId" label="Parish" required placeholder="Select parish" options={toParishOptions(parishes.data ?? [])} onSearch={setParishSearch} loading={parishes.isFetching} disabled={presenceId === ''} />
            <FormSelect id="ddlProposeParishLink" control={control} name="linkKind" label="Link" required placeholder="Select link" searchable={false} options={linkKindOptions(role.congregationType)} />
            <FormTextField id="dtpProposeParishStartedOn" control={control} name="startedOn" label="Started On" type="date" required autoFocus placeholder="Select started on" />
          </FormGrid>
          <FormTextarea id="txtaProposeParishNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={PARISH_FIELD_LIMITS.notes} />
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Send} />} id="btnSaveProposeParish" type="submit" variant="primary" loading={isSubmitting}>Propose</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelProposeParish" variant="outline" onClick={goToList}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
